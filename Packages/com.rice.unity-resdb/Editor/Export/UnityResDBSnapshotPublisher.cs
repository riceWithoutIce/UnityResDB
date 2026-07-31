using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace RiceWithoutIce.UnityResDB.Editor
{
    internal enum UnityResDBSnapshotPublicationPhase
    {
        Initializing,
        ValidatingSnapshotAssets,
        ValidatingSnapshotEdges,
        PreparingFiles,
        WritingAssets,
        ValidatingAssets,
        WritingEdges,
        ValidatingEdges,
        WritingManifest,
        ValidatingManifest,
        ReadyToCommit,
        Complete,
        Failed
    }

    internal enum UnityResDBPublicationFaultPoint
    {
        BeforeAssetsCommit,
        BeforeEdgesCommit,
        BeforeManifestCommit,
        BeforeReadyStateCommit,
        BeforeBulkQueueAcknowledge,
        BeforeBulkReadyStateCommit
    }

    internal interface IUnityResDBSnapshotPublisher : IDisposable
    {
        UnityResDBSnapshotPublicationPhase Phase { get; }

        long ProcessedUnitCount { get; }

        string Generation { get; }

        string ManifestSha256 { get; }

        string LastError { get; }

        bool IsReadyToCommit { get; }

        bool IsComplete { get; }

        bool IsFailed { get; }

        void Step(TimeSpan budget, int maxOperations);

        void Commit();

        void Flush();

        void Abort();
    }

    internal sealed class UnityResDBSnapshotPublisher : IUnityResDBSnapshotPublisher
    {
        private const string AssetsFileName = "assets.jsonl";
        private const string EdgesFileName = "edges.jsonl";
        private const string ManifestFileName = "manifest.json";
        private const int StreamBufferSize = 65536;

        private readonly Action<UnityResDBPublicationFaultPoint> faultInjector;
        private readonly bool bulkRecovery;
        private readonly UnityResDBChangeQueueStore queueStore;
        private readonly Func<string, UnityResDBSettings> settingsLoader;
        private readonly Func<DateTime> utcNow;
        private readonly string resDbRoot;
        private readonly UnityResDBSettings settings;
        private readonly UnityResDBSnapshot snapshot;
        private readonly UnityResDBProducerStateStore stateStore;

        private string assetsPath;
        private UnityResDBPayloadDescriptor assetsDescriptor;
        private UnityResDBProducerState baselineState;
        private DateTime createdUtc;
        private string edgesPath;
        private UnityResDBPayloadDescriptor edgesDescriptor;
        private UnityResDBSnapshotManifest existingManifest;
        private string generationDirectory;
        private string manifestPath;
        private FileStream payloadStream;
        private string payloadTempPath;
        private HashSet<string> snapshotGuids;
        private HashSet<string> snapshotPaths;
        private string previousAssetGuid;
        private UnityResDBDependencyEdge previousSnapshotEdge;
        private int recordIndex;
        private int snapshotValidationIndex;
        private IPayloadValidationSession validationSession;

        public UnityResDBSnapshotPublisher(
            UnityResDBSettings settings,
            UnityResDBSnapshot snapshot,
            string generation,
            string resDbRootOverride = null,
            Func<DateTime> utcNow = null,
            Action<UnityResDBPublicationFaultPoint> faultInjector = null,
            bool bulkRecovery = false,
            Func<string, UnityResDBSettings> settingsLoader = null)
        {
            this.settings = settings ?? throw new ArgumentNullException(nameof(settings));
            this.snapshot = snapshot ?? throw new ArgumentNullException(nameof(snapshot));
            Generation = UnityResDBProtocol.RequireUuidV4(generation, "generation");
            this.utcNow = utcNow ?? (() => DateTime.UtcNow);
            this.faultInjector = faultInjector;
            this.bulkRecovery = bulkRecovery;
            this.settingsLoader = settingsLoader ?? UnityResDBSettings.Load;

            var defaultRoot = UnityResDBAtomicFile.GetDefaultResDbRoot(settings.ProjectRoot);
            resDbRoot = Path.GetFullPath(resDbRootOverride ?? defaultRoot).TrimEnd(
                Path.DirectorySeparatorChar,
                Path.AltDirectorySeparatorChar);
            UnityResDBAtomicFile.RequireUnderOrEqual(defaultRoot, resDbRoot, "ResDB root");
            UnityResDBAtomicFile.RequireNoReparsePointsBelow(
                resDbRoot,
                defaultRoot,
                "ResDB root");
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

        public string GenerationDirectory => generationDirectory;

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
                throw new InvalidOperationException("Snapshot publication is not ready to commit.");
            }

            try
            {
                var current = settingsLoader(settings.ProjectRoot);
                if (!string.Equals(current.ProjectId, settings.ProjectId, StringComparison.Ordinal) ||
                    !string.Equals(current.InstanceId, settings.InstanceId, StringComparison.Ordinal) ||
                    !string.Equals(current.SettingsHash, settings.SettingsHash, StringComparison.Ordinal) ||
                    !UnityResDBJson.Serialize(current.CreateCoverageObject())
                        .SequenceEqual(UnityResDBJson.Serialize(settings.CreateCoverageObject())))
                {
                    throw new InvalidDataException(
                        "Tracked UnityResDB settings changed before snapshot publication commit.");
                }

                if (bulkRecovery)
                {
                    var replacementActive = UnityResDBProducerActive.ForSnapshot(
                        Generation,
                        settings.SettingsHash,
                        ManifestSha256);
                    Inject(UnityResDBPublicationFaultPoint.BeforeBulkQueueAcknowledge);
                    queueStore.AcknowledgeBulk(baselineState, replacementActive);
                    Inject(UnityResDBPublicationFaultPoint.BeforeBulkReadyStateCommit);
                    baselineState = stateStore.WriteBulkReady(
                        baselineState,
                        replacementActive);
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
            payloadStream?.Flush(flushToDisk: true);
        }

        public void Abort()
        {
            DisposeTransientIo(deleteTemporaryFile: true);
        }

        public void Dispose()
        {
            DisposeTransientIo(deleteTemporaryFile: true);
        }

        private void ProcessOneUnit()
        {
            switch (Phase)
            {
                case UnityResDBSnapshotPublicationPhase.Initializing:
                    Initialize();
                    return;
                case UnityResDBSnapshotPublicationPhase.ValidatingSnapshotAssets:
                    ValidateOneSnapshotAssetOrAdvance();
                    return;
                case UnityResDBSnapshotPublicationPhase.ValidatingSnapshotEdges:
                    ValidateOneSnapshotEdgeOrAdvance();
                    return;
                case UnityResDBSnapshotPublicationPhase.PreparingFiles:
                    PrepareFiles();
                    return;
                case UnityResDBSnapshotPublicationPhase.WritingAssets:
                    WriteOneAssetOrCommit();
                    return;
                case UnityResDBSnapshotPublicationPhase.ValidatingAssets:
                    ValidateOneAssetOrAdvance();
                    return;
                case UnityResDBSnapshotPublicationPhase.WritingEdges:
                    WriteOneEdgeOrCommit();
                    return;
                case UnityResDBSnapshotPublicationPhase.ValidatingEdges:
                    ValidateOneEdgeOrAdvance();
                    return;
                case UnityResDBSnapshotPublicationPhase.WritingManifest:
                    WriteManifest();
                    return;
                case UnityResDBSnapshotPublicationPhase.ValidatingManifest:
                    ValidateManifest();
                    return;
                default:
                    throw new InvalidOperationException("Snapshot publication phase cannot advance: " + Phase + ".");
            }
        }

        private void Initialize()
        {
            baselineState = stateStore.LoadOrCreate();
            var alreadyActive = baselineState.Active != null && string.Equals(
                baselineState.Active.Generation,
                Generation,
                StringComparison.Ordinal);
            if (!alreadyActive)
            {
                baselineState = stateStore.WriteBuilding(baselineState, Generation);
            }

            ValidateSnapshotIdentity();
            snapshotGuids = new HashSet<string>(StringComparer.Ordinal);
            snapshotPaths = new HashSet<string>(StringComparer.Ordinal);
            snapshotValidationIndex = 0;
            Phase = UnityResDBSnapshotPublicationPhase.ValidatingSnapshotAssets;
        }

        private void ValidateOneSnapshotAssetOrAdvance()
        {
            if (snapshotValidationIndex >= snapshot.Assets.Count)
            {
                snapshotValidationIndex = 0;
                Phase = UnityResDBSnapshotPublicationPhase.ValidatingSnapshotEdges;
                return;
            }

            var asset = snapshot.Assets[snapshotValidationIndex++];
            if (asset == null || !UnityResDBSettings.IsUnityGuid(asset.Guid) ||
                (previousAssetGuid != null &&
                    string.CompareOrdinal(previousAssetGuid, asset.Guid) >= 0))
            {
                throw new InvalidDataException("Snapshot contains an invalid or unordered asset GUID.");
            }

            UnityResDBProtocol.RequireAssetPath(asset.Path, "snapshot asset path");
            UnityResDBProtocol.RequireTypeId(asset.MainType, "snapshot asset main_type");
            UnityResDBProtocol.RequireTypeId(asset.ImporterType, "snapshot asset importer_type");
            if (!string.Equals(
                    asset.Path,
                    asset.Path.Normalize(NormalizationForm.FormC),
                    StringComparison.Ordinal) ||
                asset.Name == null || !string.Equals(
                    asset.Name,
                    asset.Name.Normalize(NormalizationForm.FormC),
                    StringComparison.Ordinal) ||
                !string.Equals(
                    asset.MainType,
                    asset.MainType.Normalize(NormalizationForm.FormC),
                    StringComparison.Ordinal) ||
                !string.Equals(
                    asset.ImporterType,
                    asset.ImporterType.Normalize(NormalizationForm.FormC),
                    StringComparison.Ordinal) ||
                !snapshotGuids.Add(asset.Guid) || !snapshotPaths.Add(asset.Path) ||
                !settings.Includes(asset.Path, asset.MainType, asset.ImporterType) ||
                !string.Equals(
                    asset.NormalizedPath,
                    asset.Path.ToLowerInvariant().Normalize(NormalizationForm.FormC),
                    StringComparison.Ordinal) ||
                !string.Equals(
                    asset.Extension,
                    Path.GetExtension(asset.Path).ToLowerInvariant(),
                    StringComparison.Ordinal) ||
                !string.Equals(
                    asset.Extension,
                    asset.Extension.Normalize(NormalizationForm.FormC),
                    StringComparison.Ordinal))
            {
                throw new InvalidDataException("Snapshot contains an invalid or unordered asset record.");
            }

            string previousLabel = null;
            foreach (var label in asset.Labels)
            {
                if (string.IsNullOrEmpty(label) ||
                    !string.Equals(
                        label,
                        label.Normalize(NormalizationForm.FormC),
                        StringComparison.Ordinal) ||
                    (previousLabel != null && string.CompareOrdinal(previousLabel, label) >= 0))
                {
                    throw new InvalidDataException(
                        "Snapshot asset labels are not canonical and strictly ordered.");
                }

                previousLabel = label;
            }

            previousAssetGuid = asset.Guid;
        }

        private void ValidateOneSnapshotEdgeOrAdvance()
        {
            if (snapshotValidationIndex >= snapshot.DependencyEdges.Count)
            {
                snapshotGuids = null;
                snapshotPaths = null;
                previousAssetGuid = null;
                previousSnapshotEdge = null;
                Phase = UnityResDBSnapshotPublicationPhase.PreparingFiles;
                return;
            }

            var edge = snapshot.DependencyEdges[snapshotValidationIndex++];
            if (edge == null || !snapshotGuids.Contains(edge.SourceGuid) ||
                !snapshotGuids.Contains(edge.TargetGuid) ||
                string.Equals(edge.SourceGuid, edge.TargetGuid, StringComparison.Ordinal) ||
                !string.Equals(edge.RelationKind, "asset_database_direct", StringComparison.Ordinal) ||
                (previousSnapshotEdge != null && CompareEdges(previousSnapshotEdge, edge) >= 0))
            {
                throw new InvalidDataException("Snapshot contains an invalid or unordered dependency edge.");
            }

            previousSnapshotEdge = edge;
        }

        private void PrepareFiles()
        {
            var snapshotsRoot = Path.Combine(resDbRoot, "export", "snapshots");
            generationDirectory = Path.Combine(snapshotsRoot, Generation);
            assetsPath = Path.Combine(generationDirectory, AssetsFileName);
            edgesPath = Path.Combine(generationDirectory, EdgesFileName);
            manifestPath = Path.Combine(generationDirectory, ManifestFileName);
            UnityResDBAtomicFile.RequireUnder(resDbRoot, generationDirectory, "snapshot generation");
            UnityResDBAtomicFile.RequireNoReparsePointsBelow(
                snapshotsRoot,
                resDbRoot,
                "snapshot export root");

            var alreadyActive = baselineState.Active != null && string.Equals(
                baselineState.Active.Generation,
                Generation,
                StringComparison.Ordinal);
            if (!Directory.Exists(generationDirectory))
            {
                if (alreadyActive)
                {
                    throw new InvalidDataException(
                        "Producer state references a missing snapshot generation directory.");
                }

                Directory.CreateDirectory(generationDirectory);
            }

            UnityResDBAtomicFile.RequireNoReparsePointsBelow(
                generationDirectory,
                resDbRoot,
                "snapshot generation");

            if (File.Exists(manifestPath))
            {
                UnityResDBAtomicFile.RequireNoReparsePointsBelow(
                    manifestPath,
                    resDbRoot,
                    "snapshot manifest");
                existingManifest = ParseManifest(File.ReadAllBytes(manifestPath));
                createdUtc = existingManifest.CreatedUtcValue;
            }
            else
            {
                if (alreadyActive)
                {
                    throw new InvalidDataException(
                        "Producer state references a snapshot generation without a manifest.");
                }

                createdUtc = utcNow();
            }

            StartAssets();
        }

        private void StartAssets()
        {
            if (File.Exists(assetsPath))
            {
                validationSession = new PayloadValidationSession<UnityResDBAssetRecord>(
                    resDbRoot,
                    assetsPath,
                    AssetsFileName,
                    snapshot.Assets,
                    record => record.ToJsonObject());
                Phase = UnityResDBSnapshotPublicationPhase.ValidatingAssets;
                return;
            }

            if (existingManifest != null)
            {
                throw new InvalidDataException("Snapshot manifest references a missing assets payload.");
            }

            BeginPayloadWriter(assetsPath);
            recordIndex = 0;
            Phase = UnityResDBSnapshotPublicationPhase.WritingAssets;
        }

        private void WriteOneAssetOrCommit()
        {
            if (recordIndex < snapshot.Assets.Count)
            {
                WriteRecord(snapshot.Assets[recordIndex++].ToJsonObject());
                return;
            }

            CommitPayload(assetsPath, UnityResDBPublicationFaultPoint.BeforeAssetsCommit);
            validationSession = new PayloadValidationSession<UnityResDBAssetRecord>(
                resDbRoot,
                assetsPath,
                AssetsFileName,
                snapshot.Assets,
                record => record.ToJsonObject());
            Phase = UnityResDBSnapshotPublicationPhase.ValidatingAssets;
        }

        private void ValidateOneAssetOrAdvance()
        {
            if (!validationSession.Step())
            {
                return;
            }

            assetsDescriptor = validationSession.Descriptor;
            validationSession.Dispose();
            validationSession = null;
            if (existingManifest != null && !assetsDescriptor.Equals(existingManifest.Assets))
            {
                throw new InvalidDataException("Snapshot assets descriptor does not match payload bytes.");
            }

            StartEdges();
        }

        private void StartEdges()
        {
            if (File.Exists(edgesPath))
            {
                validationSession = new PayloadValidationSession<UnityResDBDependencyEdge>(
                    resDbRoot,
                    edgesPath,
                    EdgesFileName,
                    snapshot.DependencyEdges,
                    record => record.ToJsonObject());
                Phase = UnityResDBSnapshotPublicationPhase.ValidatingEdges;
                return;
            }

            if (existingManifest != null)
            {
                throw new InvalidDataException("Snapshot manifest references a missing edges payload.");
            }

            BeginPayloadWriter(edgesPath);
            recordIndex = 0;
            Phase = UnityResDBSnapshotPublicationPhase.WritingEdges;
        }

        private void WriteOneEdgeOrCommit()
        {
            if (recordIndex < snapshot.DependencyEdges.Count)
            {
                WriteRecord(snapshot.DependencyEdges[recordIndex++].ToJsonObject());
                return;
            }

            CommitPayload(edgesPath, UnityResDBPublicationFaultPoint.BeforeEdgesCommit);
            validationSession = new PayloadValidationSession<UnityResDBDependencyEdge>(
                resDbRoot,
                edgesPath,
                EdgesFileName,
                snapshot.DependencyEdges,
                record => record.ToJsonObject());
            Phase = UnityResDBSnapshotPublicationPhase.ValidatingEdges;
        }

        private void ValidateOneEdgeOrAdvance()
        {
            if (!validationSession.Step())
            {
                return;
            }

            edgesDescriptor = validationSession.Descriptor;
            validationSession.Dispose();
            validationSession = null;
            if (existingManifest != null &&
                !edgesDescriptor.Equals(existingManifest.DependencyEdges))
            {
                throw new InvalidDataException("Snapshot edges descriptor does not match payload bytes.");
            }

            Phase = existingManifest == null
                ? UnityResDBSnapshotPublicationPhase.WritingManifest
                : UnityResDBSnapshotPublicationPhase.ValidatingManifest;
        }

        private void WriteManifest()
        {
            var bytes = CreateManifestBytes();
            ParseManifest(bytes);
            Inject(UnityResDBPublicationFaultPoint.BeforeManifestCommit);
            UnityResDBAtomicFile.WriteNew(resDbRoot, manifestPath, bytes);
            Phase = UnityResDBSnapshotPublicationPhase.ValidatingManifest;
        }

        private void ValidateManifest()
        {
            var bytes = File.ReadAllBytes(manifestPath);
            var parsed = ParseManifest(bytes);
            if (!parsed.Assets.Equals(assetsDescriptor) ||
                !parsed.DependencyEdges.Equals(edgesDescriptor))
            {
                throw new InvalidDataException("Snapshot manifest payload descriptors changed on disk.");
            }

            ManifestSha256 = UnityResDBJson.Sha256Hex(bytes);
            if (baselineState.Active != null && string.Equals(
                baselineState.Active.Generation,
                Generation,
                StringComparison.Ordinal))
            {
                ValidateCommittedState(baselineState);
                Phase = UnityResDBSnapshotPublicationPhase.Complete;
                return;
            }

            Phase = UnityResDBSnapshotPublicationPhase.ReadyToCommit;
        }

        private byte[] CreateManifestBytes()
        {
            return UnityResDBSnapshotManifest.Create(
                settings,
                Generation,
                createdUtc,
                assetsDescriptor,
                edgesDescriptor).ToCanonicalBytes();
        }

        private UnityResDBSnapshotManifest ParseManifest(byte[] bytes)
        {
            var manifest = UnityResDBSnapshotManifest.ParseCanonical(bytes);
            manifest.ValidateFor(settings);
            if (!string.Equals(manifest.Generation, Generation, StringComparison.Ordinal))
            {
                throw new InvalidDataException(
                    "Snapshot manifest generation does not match the publication generation.");
            }

            return manifest;
        }

        private void ValidateSnapshotIdentity()
        {
            if (snapshot.Settings == null ||
                !string.Equals(snapshot.Settings.ProjectId, settings.ProjectId, StringComparison.Ordinal) ||
                !string.Equals(snapshot.Settings.InstanceId, settings.InstanceId, StringComparison.Ordinal) ||
                !string.Equals(snapshot.Settings.SettingsHash, settings.SettingsHash, StringComparison.Ordinal))
            {
                throw new InvalidDataException("Snapshot settings identity does not match publisher settings.");
            }
        }

        private void ValidateCommittedState(UnityResDBProducerState state)
        {
            if (state == null || state.Active == null ||
                !string.Equals(state.Phase, "ready", StringComparison.Ordinal) ||
                !string.Equals(state.Active.Generation, Generation, StringComparison.Ordinal) ||
                !string.Equals(state.Active.SettingsHash, settings.SettingsHash, StringComparison.Ordinal) ||
                state.Active.ProducedSequence != 0 ||
                !string.Equals(state.Active.SnapshotManifestSha256, ManifestSha256, StringComparison.Ordinal) ||
                !string.Equals(state.Active.HeadManifestSha256, ManifestSha256, StringComparison.Ordinal))
            {
                throw new InvalidDataException("Producer state does not commit the validated snapshot manifest.");
            }
        }

        private void BeginPayloadWriter(string finalPath)
        {
            UnityResDBAtomicFile.RequireUnder(resDbRoot, finalPath, "snapshot payload");
            if (File.Exists(finalPath))
            {
                throw new IOException("Immutable snapshot payload already exists: " + finalPath);
            }

            payloadTempPath = Path.Combine(
                Path.GetDirectoryName(finalPath),
                UnityResDBAtomicFile.CreateTemporaryFileName());
            UnityResDBAtomicFile.RequireUnder(resDbRoot, payloadTempPath, "snapshot payload temporary file");
            payloadStream = new FileStream(
                payloadTempPath,
                FileMode.CreateNew,
                FileAccess.Write,
                FileShare.None,
                StreamBufferSize,
                FileOptions.WriteThrough);
        }

        private void WriteRecord(IDictionary<string, object> record)
        {
            var bytes = UnityResDBJson.Serialize(record, appendLf: true);
            payloadStream.Write(bytes, 0, bytes.Length);
        }

        private void CommitPayload(string finalPath, UnityResDBPublicationFaultPoint faultPoint)
        {
            payloadStream.Flush(flushToDisk: true);
            payloadStream.Dispose();
            payloadStream = null;
            Inject(faultPoint);
            if (File.Exists(finalPath))
            {
                throw new IOException("Immutable snapshot payload appeared during publication: " + finalPath);
            }

            File.Move(payloadTempPath, finalPath);
            payloadTempPath = null;
        }

        private void Fail(Exception exception)
        {
            LastError = exception.ToString();
            Phase = UnityResDBSnapshotPublicationPhase.Failed;
            try
            {
                DisposeTransientIo(deleteTemporaryFile: true);
            }
            catch (Exception cleanupException)
            {
                LastError += Environment.NewLine +
                    "Snapshot publication cleanup also failed." + Environment.NewLine +
                    cleanupException;
            }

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
                LastError += Environment.NewLine + "Producer failure state could not be written." +
                    Environment.NewLine + stateException;
            }
        }

        private void DisposeTransientIo(bool deleteTemporaryFile)
        {
            Exception cleanupException = null;
            var ownedValidationSession = validationSession;
            validationSession = null;
            try
            {
                ownedValidationSession?.Dispose();
            }
            catch (Exception exception)
            {
                cleanupException = exception;
            }

            var ownedPayloadStream = payloadStream;
            payloadStream = null;
            try
            {
                ownedPayloadStream?.Dispose();
            }
            catch (Exception exception)
            {
                cleanupException = cleanupException == null
                    ? exception
                    : new AggregateException(cleanupException, exception);
            }

            if (deleteTemporaryFile && payloadTempPath != null && File.Exists(payloadTempPath))
            {
                try
                {
                    File.Delete(payloadTempPath);
                }
                catch (IOException)
                {
                }
                catch (UnauthorizedAccessException)
                {
                }
            }

            payloadTempPath = null;
            if (cleanupException != null)
            {
                throw new IOException("Snapshot publication I/O cleanup failed.", cleanupException);
            }
        }

        private void Inject(UnityResDBPublicationFaultPoint point)
        {
            faultInjector?.Invoke(point);
        }

        private static int CompareEdges(UnityResDBDependencyEdge left, UnityResDBDependencyEdge right)
        {
            var source = string.CompareOrdinal(left.SourceGuid, right.SourceGuid);
            if (source != 0)
            {
                return source;
            }

            var target = string.CompareOrdinal(left.TargetGuid, right.TargetGuid);
            return target != 0
                ? target
                : string.CompareOrdinal(left.RelationKind, right.RelationKind);
        }

        private interface IPayloadValidationSession : IDisposable
        {
            UnityResDBPayloadDescriptor Descriptor { get; }

            bool Step();
        }

        private sealed class PayloadValidationSession<T> : IPayloadValidationSession
        {
            private readonly BufferedStream stream;
            private readonly IReadOnlyList<T> records;
            private readonly Func<T, IDictionary<string, object>> toJson;
            private readonly SHA256 sha256 = SHA256.Create();
            private readonly string fileName;

            private long byteCount;
            private int index;

            public PayloadValidationSession(
                string resDbRoot,
                string path,
                string fileName,
                IReadOnlyList<T> records,
                Func<T, IDictionary<string, object>> toJson)
            {
                UnityResDBAtomicFile.RequireUnder(resDbRoot, path, "snapshot payload validation");
                UnityResDBAtomicFile.RequireNoReparsePointsBelow(
                    path,
                    resDbRoot,
                    "snapshot payload validation");
                this.fileName = fileName;
                this.records = records;
                this.toJson = toJson;
                stream = new BufferedStream(
                    new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read),
                    StreamBufferSize);
            }

            public UnityResDBPayloadDescriptor Descriptor { get; private set; }

            public bool Step()
            {
                if (index < records.Count)
                {
                    var expected = UnityResDBJson.Serialize(toJson(records[index]), appendLf: true);
                    if (!ReadExpectedRecord(expected))
                    {
                        throw new InvalidDataException(
                            fileName + " record " + index + " is not the expected canonical JSONL record.");
                    }

                    sha256.TransformBlock(expected, 0, expected.Length, null, 0);
                    byteCount = checked(byteCount + expected.LongLength);
                    index++;
                    return false;
                }

                if (stream.ReadByte() != -1)
                {
                    throw new InvalidDataException(fileName + " contains extra bytes or records.");
                }

                sha256.TransformFinalBlock(Array.Empty<byte>(), 0, 0);
                Descriptor = new UnityResDBPayloadDescriptor(
                    fileName,
                    records.Count,
                    byteCount,
                    ToLowerHex(sha256.Hash));
                return true;
            }

            public void Dispose()
            {
                stream.Dispose();
                sha256.Dispose();
            }

            private bool ReadExpectedRecord(byte[] expected)
            {
                for (var offset = 0; offset < expected.Length; offset++)
                {
                    var actual = stream.ReadByte();
                    if (actual < 0)
                    {
                        throw new InvalidDataException(
                            fileName + " JSONL record is truncated or missing its final LF.");
                    }

                    if (actual != expected[offset])
                    {
                        return false;
                    }
                }

                return true;
            }

            private static string ToLowerHex(byte[] bytes)
            {
                var builder = new StringBuilder(bytes.Length * 2);
                foreach (var value in bytes)
                {
                    builder.Append(value.ToString("x2", CultureInfo.InvariantCulture));
                }

                return builder.ToString();
            }
        }
    }
}
