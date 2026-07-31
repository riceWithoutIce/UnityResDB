using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Security.Cryptography;

namespace RiceWithoutIce.UnityResDB.Editor
{
    internal sealed class UnityResDBStagedSnapshotPublisher : IUnityResDBSnapshotPublisher
    {
        private const int StreamBufferSize = 65536;

        private readonly bool bulkRecovery;
        private readonly Action<UnityResDBPublicationFaultPoint> faultInjector;
        private readonly UnityResDBChangeQueueStore queueStore;
        private readonly string resDbRoot;
        private readonly UnityResDBSettings settings;
        private readonly UnityResDBStagedSnapshot snapshot;
        private readonly UnityResDBProducerStateStore stateStore;
        private readonly Func<DateTime> utcNow;
        private readonly byte[] buffer = new byte[StreamBufferSize];

        private UnityResDBProducerState baselineState;
        private DateTime createdUtc;
        private string assetsPath;
        private string edgesPath;
        private string manifestPath;
        private UnityResDBSnapshotManifest existingManifest;
        private FileStream input;
        private FileStream output;
        private string outputTempPath;
        private string outputFinalPath;
        private UnityResDBPayloadDescriptor expectedDescriptor;
        private PayloadValidator validator;

        public UnityResDBStagedSnapshotPublisher(
            UnityResDBSettings settings,
            UnityResDBStagedSnapshot snapshot,
            string generation,
            string resDbRootOverride = null,
            Func<DateTime> utcNow = null,
            Action<UnityResDBPublicationFaultPoint> faultInjector = null,
            bool bulkRecovery = false)
        {
            this.settings = settings ?? throw new ArgumentNullException(nameof(settings));
            this.snapshot = snapshot ?? throw new ArgumentNullException(nameof(snapshot));
            Generation = UnityResDBProtocol.RequireUuidV4(generation, nameof(generation));
            if (!string.Equals(Generation, snapshot.Generation, StringComparison.Ordinal))
            {
                throw new InvalidDataException("Staged snapshot generation does not match publisher generation.");
            }

            this.utcNow = utcNow ?? (() => DateTime.UtcNow);
            this.faultInjector = faultInjector;
            this.bulkRecovery = bulkRecovery;
            var defaultRoot = UnityResDBAtomicFile.GetDefaultResDbRoot(settings.ProjectRoot);
            resDbRoot = resDbRootOverride == null
                ? defaultRoot
                : UnityResDBAtomicFile.RequireUnderOrEqual(
                    defaultRoot,
                    resDbRootOverride,
                    "ResDB test override");
            stateStore = new UnityResDBProducerStateStore(settings, resDbRoot);
            queueStore = new UnityResDBChangeQueueStore(settings, resDbRoot);
            Phase = UnityResDBSnapshotPublicationPhase.Initializing;
        }

        public UnityResDBSnapshotPublicationPhase Phase { get; private set; }

        public long ProcessedUnitCount { get; private set; }

        public string Generation { get; }

        public string ManifestSha256 { get; private set; }

        public string LastError { get; private set; }

        public bool IsReadyToCommit => Phase == UnityResDBSnapshotPublicationPhase.ReadyToCommit;

        public bool IsComplete => Phase == UnityResDBSnapshotPublicationPhase.Complete;

        public bool IsFailed => Phase == UnityResDBSnapshotPublicationPhase.Failed;

        public string GenerationDirectory { get; private set; }

        public void Step(TimeSpan budget, int maxOperations)
        {
            if (budget < TimeSpan.Zero)
            {
                throw new ArgumentOutOfRangeException(nameof(budget));
            }

            if (maxOperations <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(maxOperations));
            }

            if (IsReadyToCommit || IsComplete || IsFailed)
            {
                return;
            }

            var stopwatch = Stopwatch.StartNew();
            var operations = 0;
            try
            {
                do
                {
                    ProcessOneUnit();
                    ProcessedUnitCount++;
                    operations++;
                }
                while (!IsReadyToCommit && !IsComplete && !IsFailed &&
                    operations < maxOperations && stopwatch.Elapsed < budget);
            }
            catch (Exception exception)
            {
                Fail(exception);
            }
        }

        public void Commit()
        {
            if (!IsReadyToCommit)
            {
                throw new InvalidOperationException("Staged snapshot publication is not ready to commit.");
            }

            try
            {
                ValidateCurrentSettings();
                if (bulkRecovery)
                {
                    var replacement = UnityResDBProducerActive.ForSnapshot(
                        Generation,
                        settings.SettingsHash,
                        ManifestSha256);
                    Inject(UnityResDBPublicationFaultPoint.BeforeBulkQueueAcknowledge);
                    queueStore.AcknowledgeBulk(baselineState, replacement);
                    Inject(UnityResDBPublicationFaultPoint.BeforeBulkReadyStateCommit);
                    baselineState = stateStore.WriteBulkReady(baselineState, replacement);
                }
                else
                {
                    Inject(UnityResDBPublicationFaultPoint.BeforeReadyStateCommit);
                    baselineState = stateStore.WriteReady(
                        baselineState,
                        Generation,
                        ManifestSha256);
                }

                ValidateCommittedState(stateStore.LoadOrCreate());
                Phase = UnityResDBSnapshotPublicationPhase.Complete;
            }
            catch (Exception exception)
            {
                Fail(exception);
            }
        }

        public void Flush()
        {
            output?.Flush(flushToDisk: true);
        }

        public void Abort()
        {
            DisposeTransient(deleteTemporary: true);
        }

        public void Dispose()
        {
            DisposeTransient(deleteTemporary: true);
        }

        private void ProcessOneUnit()
        {
            switch (Phase)
            {
                case UnityResDBSnapshotPublicationPhase.Initializing:
                    Initialize();
                    return;
                case UnityResDBSnapshotPublicationPhase.PreparingFiles:
                    PrepareFiles();
                    return;
                case UnityResDBSnapshotPublicationPhase.WritingAssets:
                case UnityResDBSnapshotPublicationPhase.WritingEdges:
                    CopyOneBlock();
                    return;
                case UnityResDBSnapshotPublicationPhase.ValidatingAssets:
                    ValidateOneBlock(startEdgesWhenComplete: true);
                    return;
                case UnityResDBSnapshotPublicationPhase.ValidatingEdges:
                    ValidateOneBlock(startEdgesWhenComplete: false);
                    return;
                case UnityResDBSnapshotPublicationPhase.WritingManifest:
                    WriteManifest();
                    return;
                case UnityResDBSnapshotPublicationPhase.ValidatingManifest:
                    ValidateManifest();
                    return;
                default:
                    throw new InvalidOperationException(
                        "Staged snapshot publication phase cannot advance: " + Phase + ".");
            }
        }

        private void Initialize()
        {
            if (!string.Equals(snapshot.Settings.ProjectId, settings.ProjectId, StringComparison.Ordinal) ||
                !string.Equals(snapshot.Settings.InstanceId, settings.InstanceId, StringComparison.Ordinal) ||
                !string.Equals(snapshot.Settings.SettingsHash, settings.SettingsHash, StringComparison.Ordinal))
            {
                throw new InvalidDataException("Staged snapshot settings identity is incompatible.");
            }

            baselineState = stateStore.LoadOrCreate();
            var alreadyActive = baselineState.Active != null && string.Equals(
                baselineState.Active.Generation,
                Generation,
                StringComparison.Ordinal);
            if (!alreadyActive && (!string.Equals(
                    baselineState.Phase,
                    UnityResDBProducerPhases.Building,
                    StringComparison.Ordinal) ||
                !string.Equals(
                    baselineState.StagingGeneration,
                    Generation,
                    StringComparison.Ordinal)))
            {
                baselineState = stateStore.WriteBuilding(baselineState, Generation);
            }

            Phase = UnityResDBSnapshotPublicationPhase.PreparingFiles;
        }

        private void PrepareFiles()
        {
            GenerationDirectory = Path.Combine(
                resDbRoot,
                "export",
                "snapshots",
                Generation);
            assetsPath = Path.Combine(GenerationDirectory, UnityResDBPayloadDescriptor.AssetsFileName);
            edgesPath = Path.Combine(GenerationDirectory, UnityResDBPayloadDescriptor.EdgesFileName);
            manifestPath = Path.Combine(GenerationDirectory, "manifest.json");
            UnityResDBAtomicFile.RequireUnder(resDbRoot, GenerationDirectory, "snapshot generation");
            Directory.CreateDirectory(GenerationDirectory);
            UnityResDBAtomicFile.RequireNoReparsePointsBelow(
                GenerationDirectory,
                resDbRoot,
                "snapshot generation");

            if (File.Exists(manifestPath))
            {
                existingManifest = UnityResDBSnapshotManifest.ParseCanonical(
                    File.ReadAllBytes(manifestPath));
                existingManifest.ValidateFor(settings);
                if (!string.Equals(existingManifest.Generation, Generation, StringComparison.Ordinal))
                {
                    throw new InvalidDataException("Existing snapshot manifest generation changed.");
                }

                createdUtc = existingManifest.CreatedUtcValue;
            }
            else
            {
                createdUtc = utcNow();
            }

            StartPayload(
                snapshot.AssetsPath,
                assetsPath,
                snapshot.Assets,
                UnityResDBSnapshotPublicationPhase.WritingAssets,
                UnityResDBSnapshotPublicationPhase.ValidatingAssets);
        }

        private void StartPayload(
            string sourcePath,
            string finalPath,
            UnityResDBPayloadDescriptor descriptor,
            UnityResDBSnapshotPublicationPhase writingPhase,
            UnityResDBSnapshotPublicationPhase validatingPhase)
        {
            expectedDescriptor = descriptor;
            outputFinalPath = finalPath;
            if (File.Exists(finalPath))
            {
                validator = new PayloadValidator(finalPath, descriptor);
                Phase = validatingPhase;
                return;
            }

            input = new FileStream(
                sourcePath,
                FileMode.Open,
                FileAccess.Read,
                FileShare.Read,
                StreamBufferSize,
                FileOptions.SequentialScan);
            outputTempPath = UnityResDBStagedPayload.CreateTempPath(
                resDbRoot,
                finalPath,
                "snapshot payload");
            output = UnityResDBStagedPayload.OpenWrite(outputTempPath);
            Phase = writingPhase;
        }

        private void CopyOneBlock()
        {
            var read = input.Read(buffer, 0, buffer.Length);
            if (read > 0)
            {
                output.Write(buffer, 0, read);
                return;
            }

            input.Dispose();
            input = null;
            output.Flush(flushToDisk: true);
            output.Dispose();
            output = null;
            Inject(Phase == UnityResDBSnapshotPublicationPhase.WritingAssets
                ? UnityResDBPublicationFaultPoint.BeforeAssetsCommit
                : UnityResDBPublicationFaultPoint.BeforeEdgesCommit);
            UnityResDBAtomicFile.MoveFile(resDbRoot, outputTempPath, outputFinalPath);
            outputTempPath = null;
            validator = new PayloadValidator(outputFinalPath, expectedDescriptor);
            Phase = Phase == UnityResDBSnapshotPublicationPhase.WritingAssets
                ? UnityResDBSnapshotPublicationPhase.ValidatingAssets
                : UnityResDBSnapshotPublicationPhase.ValidatingEdges;
        }

        private void ValidateOneBlock(bool startEdgesWhenComplete)
        {
            if (!validator.Step())
            {
                return;
            }

            validator.Dispose();
            validator = null;
            if (startEdgesWhenComplete)
            {
                StartPayload(
                    snapshot.EdgesPath,
                    edgesPath,
                    snapshot.DependencyEdges,
                    UnityResDBSnapshotPublicationPhase.WritingEdges,
                    UnityResDBSnapshotPublicationPhase.ValidatingEdges);
            }
            else
            {
                Phase = existingManifest == null
                    ? UnityResDBSnapshotPublicationPhase.WritingManifest
                    : UnityResDBSnapshotPublicationPhase.ValidatingManifest;
            }
        }

        private void WriteManifest()
        {
            var bytes = UnityResDBSnapshotManifest.Create(
                settings,
                Generation,
                createdUtc,
                snapshot.Assets,
                snapshot.DependencyEdges).ToCanonicalBytes();
            UnityResDBSnapshotManifest.ParseCanonical(bytes).ValidateFor(settings);
            Inject(UnityResDBPublicationFaultPoint.BeforeManifestCommit);
            UnityResDBAtomicFile.WriteNew(resDbRoot, manifestPath, bytes);
            Phase = UnityResDBSnapshotPublicationPhase.ValidatingManifest;
        }

        private void ValidateManifest()
        {
            var bytes = File.ReadAllBytes(manifestPath);
            var manifest = UnityResDBSnapshotManifest.ParseCanonical(bytes);
            manifest.ValidateFor(settings);
            if (!string.Equals(manifest.Generation, Generation, StringComparison.Ordinal) ||
                !manifest.Assets.Equals(snapshot.Assets) ||
                !manifest.DependencyEdges.Equals(snapshot.DependencyEdges))
            {
                throw new InvalidDataException("Staged snapshot manifest does not match its payloads.");
            }

            ManifestSha256 = UnityResDBJson.Sha256Hex(bytes);
            if (baselineState.Active != null && string.Equals(
                baselineState.Active.Generation,
                Generation,
                StringComparison.Ordinal))
            {
                ValidateCommittedState(baselineState);
                Phase = UnityResDBSnapshotPublicationPhase.Complete;
            }
            else
            {
                Phase = UnityResDBSnapshotPublicationPhase.ReadyToCommit;
            }
        }

        private void ValidateCurrentSettings()
        {
            var current = UnityResDBSettings.Load(settings.ProjectRoot);
            if (!string.Equals(current.ProjectId, settings.ProjectId, StringComparison.Ordinal) ||
                !string.Equals(current.InstanceId, settings.InstanceId, StringComparison.Ordinal) ||
                !string.Equals(current.SettingsHash, settings.SettingsHash, StringComparison.Ordinal) ||
                !UnityResDBJson.Serialize(current.CreateCoverageObject())
                    .SequenceEqual(UnityResDBJson.Serialize(settings.CreateCoverageObject())))
            {
                throw new InvalidDataException(
                    "Tracked UnityResDB settings changed before staged snapshot commit.");
            }
        }

        private void ValidateCommittedState(UnityResDBProducerState state)
        {
            if (state == null || state.Active == null ||
                !string.Equals(state.Phase, UnityResDBProducerPhases.Ready, StringComparison.Ordinal) ||
                !string.Equals(state.Active.Generation, Generation, StringComparison.Ordinal) ||
                !string.Equals(state.Active.SettingsHash, settings.SettingsHash, StringComparison.Ordinal) ||
                state.Active.ProducedSequence != 0 ||
                !string.Equals(state.Active.SnapshotManifestSha256, ManifestSha256, StringComparison.Ordinal) ||
                !string.Equals(state.Active.HeadManifestSha256, ManifestSha256, StringComparison.Ordinal))
            {
                throw new InvalidDataException("Producer state did not commit the staged snapshot.");
            }
        }

        private void Fail(Exception exception)
        {
            LastError = exception.ToString();
            Phase = UnityResDBSnapshotPublicationPhase.Failed;
            DisposeTransient(deleteTemporary: true);
            if (baselineState == null)
            {
                return;
            }

            try
            {
                baselineState = stateStore.WriteFailed(baselineState, Generation, LastError);
            }
            catch (Exception stateException)
            {
                LastError += Environment.NewLine + stateException;
            }
        }

        private void DisposeTransient(bool deleteTemporary)
        {
            input?.Dispose();
            input = null;
            output?.Dispose();
            output = null;
            validator?.Dispose();
            validator = null;
            if (deleteTemporary && outputTempPath != null && File.Exists(outputTempPath))
            {
                try
                {
                    File.Delete(outputTempPath);
                }
                catch (IOException)
                {
                }
                catch (UnauthorizedAccessException)
                {
                }
            }

            outputTempPath = null;
        }

        private void Inject(UnityResDBPublicationFaultPoint point)
        {
            faultInjector?.Invoke(point);
        }

        private sealed class PayloadValidator : IDisposable
        {
            private readonly UnityResDBPayloadDescriptor expected;
            private readonly SHA256 sha256 = SHA256.Create();
            private readonly FileStream stream;
            private readonly byte[] bytes = new byte[StreamBufferSize];
            private long byteCount;
            private long recordCount;
            private int lastByte = -1;

            public PayloadValidator(string path, UnityResDBPayloadDescriptor expected)
            {
                this.expected = expected;
                stream = new FileStream(
                    path,
                    FileMode.Open,
                    FileAccess.Read,
                    FileShare.Read,
                    StreamBufferSize,
                    FileOptions.SequentialScan);
            }

            public bool Step()
            {
                var read = stream.Read(bytes, 0, bytes.Length);
                if (read > 0)
                {
                    sha256.TransformBlock(bytes, 0, read, null, 0);
                    byteCount = checked(byteCount + read);
                    for (var index = 0; index < read; index++)
                    {
                        if (bytes[index] == (byte)'\n')
                        {
                            recordCount++;
                        }
                    }

                    lastByte = bytes[read - 1];
                    return false;
                }

                sha256.TransformFinalBlock(Array.Empty<byte>(), 0, 0);
                var actual = new UnityResDBPayloadDescriptor(
                    expected.FileName,
                    recordCount,
                    byteCount,
                    ToLowerHex(sha256.Hash));
                if (!actual.Equals(expected) || byteCount > 0 && lastByte != (byte)'\n')
                {
                    throw new InvalidDataException("Published staged payload descriptor mismatch.");
                }

                return true;
            }

            public void Dispose()
            {
                stream.Dispose();
                sha256.Dispose();
            }

            private static string ToLowerHex(byte[] values)
            {
                return BitConverter.ToString(values).Replace("-", string.Empty).ToLowerInvariant();
            }
        }
    }
}
