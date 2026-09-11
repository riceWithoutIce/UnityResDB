using System.Buffers.Binary;
using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Aggregator = Rice.UnityResDB.FactAggregator;
using StableReader = Rice.UnityResDB.StableReader;
using YamlProvider = Rice.UnityResDB.UnityYamlProvider;

namespace Rice.UnityResDB.ProjectService;

internal static class IndexWorkerV4RoutingCodes
{
    public const string ModeOff = "parallel_mode_off";
    public const string ModeManualOnly = "parallel_mode_manual_only";
    public const string ParallelCompleted = "parallel_completed";
    public const string RouteDrift = "index_worker_v4_route_drift";
    public const string AggregatorCommitFailed = "parallel_aggregator_commit_failed";
    public const string ReceiptWriteFailed = "index_worker_v4_receipt_write_failed";
}

internal sealed record IndexWorkerV4PinnedSettings(
    string SettingsSource,
    string Mode,
    string SettingsConfigurationHash,
    long SettingsProfileEpoch,
    string EffectiveProfileConfigurationHash,
    YamlProvider.DocumentRangeV4ActiveProfile ActiveProfile)
{
    public static IndexWorkerV4PinnedSettings FromHandoff(
        IndexWorkerAttemptSettingsHandoff handoff)
    {
        ArgumentNullException.ThrowIfNull(handoff);
        handoff.Validate();
        var validated = YamlProvider.DocumentRangeV4ProfileCodec.Validate(
            handoff.EffectiveProfile);
        var settings = new IndexWorkerV4PinnedSettings(
            handoff.SettingsSource,
            handoff.Mode,
            handoff.SettingsConfigurationHash,
            handoff.SettingsProfileEpoch,
            handoff.EffectiveProfileConfigurationHash,
            new YamlProvider.DocumentRangeV4ActiveProfile(
                validated.Profile,
                validated.ConfigurationHash,
                handoff.SettingsProfileEpoch,
                validated.CanonicalJson));
        settings.Validate();
        return settings;
    }

    public void Validate()
    {
        if (SettingsSource is not (
                IndexWorkerAttemptSettingsHandoff.ReviewedDefaultSource or
                IndexWorkerAttemptSettingsHandoff.ProjectOverrideSource) ||
            Mode is not (
                IndexWorkerAttemptSettingsHandoff.AutomaticMode or
                IndexWorkerAttemptSettingsHandoff.OffMode or
                IndexWorkerAttemptSettingsHandoff.ManualOnlyMode) ||
            SettingsProfileEpoch < 0 ||
            !IndexWorkerProtocol.IsLowerHex(SettingsConfigurationHash, 64) ||
            !IndexWorkerProtocol.IsLowerHex(EffectiveProfileConfigurationHash, 64) ||
            ActiveProfile == null ||
            ActiveProfile.ProfileEpoch != SettingsProfileEpoch ||
            !string.Equals(
                ActiveProfile.ConfigurationHash,
                EffectiveProfileConfigurationHash,
                StringComparison.Ordinal))
        {
            throw new IndexWorkerContractException(
                "index_worker_attempt_settings_invalid",
                "Pinned v4 runtime settings do not match their immutable provenance.");
        }

        var validated = YamlProvider.DocumentRangeV4ProfileCodec.Validate(
            ActiveProfile.Profile);
        if (!string.Equals(
                validated.ConfigurationHash,
                EffectiveProfileConfigurationHash,
                StringComparison.Ordinal) ||
            !string.Equals(
                validated.CanonicalJson,
                ActiveProfile.CanonicalJson,
                StringComparison.Ordinal))
        {
            throw new IndexWorkerContractException(
                "index_worker_attempt_settings_invalid",
                "Pinned v4 runtime profile bytes do not match their effective hash.");
        }
    }
}

internal sealed record IndexWorkerV4AdmissionHandoff(
    StableReader.FileSignature SourceIdentity,
    StableReader.FileSignature MetaIdentity,
    ReadOnlyMemory<byte> Prefix,
    YamlProvider.DocumentRangeV4AdmissionReceipt Receipt,
    YamlProvider.DocumentRangeV4AdmissionTicket Ticket);

internal sealed record IndexWorkerV4ExecutionRequest(
    string JobId,
    string LogicalPath,
    string PhysicalPath,
    string SourceGuid,
    string SourceSha256,
    string MetaSha256,
    StableReader.FileSignature LockedSourceIdentity,
    StableReader.FileSignature LockedMetaIdentity,
    string OutputProjectRoot,
    string SessionId,
    string EngineBinaryHash,
    IndexWorkerV4PinnedSettings Settings,
    YamlProvider.IDocumentRangeV4CapacityResourceProbe? ResourceProbe = null,
    YamlProvider.DocumentRangeV4CapacityFaultInjection? CapacityFault = null,
    IndexWorkerV4AdmissionHandoff? AdmissionHandoff = null,
    ReadOnlyMemory<byte> AdmissionPrefix = default);

internal sealed record IndexWorkerV4RouteResult(
    bool OrdinaryRouteSelected,
    bool ParallelAttemptAdmitted,
    bool Success,
    bool Cancelled,
    string ReasonCode,
    string? FailureCode,
    string? FailureMessage,
    long ElapsedMilliseconds,
    long V4LogicalSourceReadBytes,
    YamlProvider.DocumentRangeV4AdmissionReceipt? Admission,
    YamlProvider.DocumentRangeV4PlanningReceipt? Planning,
    YamlProvider.DocumentRangeV4IntegrityReductionResult? Execution,
    IndexWorkerV4AdmissionHandoff? AdmissionHandoff = null)
{
    public int ParserFallbackCount => 0;
}

internal sealed class IndexWorkerDocumentRangeV4Executor
{
    private readonly SemaphoreSlim sessionGate;

    public IndexWorkerDocumentRangeV4Executor(SemaphoreSlim sessionGate)
    {
        this.sessionGate = sessionGate ?? throw new ArgumentNullException(nameof(sessionGate));
    }

    public IndexWorkerV4RouteResult SelectRoute(
        string logicalPath,
        StableReader.FileSignature sourceIdentity,
        StableReader.FileSignature metaIdentity,
        IndexWorkerV4PinnedSettings settings,
        ReadOnlyMemory<byte> prefix)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(logicalPath);
        ArgumentNullException.ThrowIfNull(sourceIdentity);
        ArgumentNullException.ThrowIfNull(metaIdentity);
        ArgumentNullException.ThrowIfNull(settings);
        settings.Validate();
        if (settings.Mode == IndexWorkerAttemptSettingsHandoff.OffMode)
        {
            return Ordinary(IndexWorkerV4RoutingCodes.ModeOff);
        }
        if (settings.Mode == IndexWorkerAttemptSettingsHandoff.ManualOnlyMode)
        {
            return Ordinary(IndexWorkerV4RoutingCodes.ModeManualOnly);
        }

        var identityAdmission = new YamlProvider.DocumentRangeV4SourceMetaIdentityAdmission(
            sourceIdentity.Strength == StableReader.FileIdentityStrength.Strong &&
                !sourceIdentity.DeletePending,
            metaIdentity.Strength == StableReader.FileIdentityStrength.Strong &&
                !metaIdentity.DeletePending,
            sourceIdentity.Strength == StableReader.FileIdentityStrength.Strong &&
                metaIdentity.Strength == StableReader.FileIdentityStrength.Strong &&
                !sourceIdentity.DeletePending && !metaIdentity.DeletePending,
            sourceIdentity.Length);
        var admission = YamlProvider.DocumentRangeV4AdmissionFilter.Evaluate(
            logicalPath,
            settings.ActiveProfile,
            identityAdmission,
            prefix);
        var handoff = admission.Ticket == null
            ? null
            : new IndexWorkerV4AdmissionHandoff(
                sourceIdentity,
                metaIdentity,
                prefix.ToArray(),
                admission.Receipt,
                admission.Ticket);
        return new IndexWorkerV4RouteResult(
            OrdinaryRouteSelected: !admission.Receipt.ParallelAttemptAdmitted,
            admission.Receipt.ParallelAttemptAdmitted,
            Success: false,
            Cancelled: false,
            admission.Receipt.ReasonCode,
            FailureCode: null,
            FailureMessage: null,
            ElapsedMilliseconds: 0,
            V4LogicalSourceReadBytes: admission.Receipt.PrefixBytesExamined,
            admission.Receipt,
            Planning: null,
            Execution: null,
            handoff);
    }

    public async Task<IndexWorkerV4RouteResult> ExecuteAsync(
        IndexWorkerV4ExecutionRequest request,
        CancellationToken cancellationToken)
    {
        ValidateRequest(request);
        if (request.Settings.Mode == IndexWorkerAttemptSettingsHandoff.OffMode)
        {
            return Ordinary(IndexWorkerV4RoutingCodes.ModeOff);
        }
        if (request.Settings.Mode == IndexWorkerAttemptSettingsHandoff.ManualOnlyMode)
        {
            return Ordinary(IndexWorkerV4RoutingCodes.ModeManualOnly);
        }

        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        deadline.CancelAfter(checked((int)request.Settings.ActiveProfile.Profile
            .DeadlineMilliseconds));
        var stopwatch = Stopwatch.StartNew();
        using var sourceHandle = File.OpenHandle(
            request.PhysicalPath,
            FileMode.Open,
            FileAccess.Read,
            FileShare.ReadWrite | FileShare.Delete,
            FileOptions.RandomAccess);
        var handleIdentity = TryCaptureHandle(sourceHandle);
        var sourcePathIdentity = TryCapturePath(request.PhysicalPath);
        var metaPathIdentity = TryCapturePath(request.PhysicalPath + ".meta");
        var handoff = request.AdmissionHandoff;
        var sourceIdentitySucceeded = handleIdentity != null &&
            sourcePathIdentity != null &&
            handleIdentity.Strength == StableReader.FileIdentityStrength.Strong &&
            handleIdentity.EquivalentTo(sourcePathIdentity) &&
            handleIdentity.EquivalentTo(request.LockedSourceIdentity) &&
            (handoff == null ||
                handleIdentity.EquivalentTo(handoff.SourceIdentity)) &&
            !handleIdentity.DeletePending;
        var metaIdentitySucceeded = metaPathIdentity != null &&
            metaPathIdentity.Strength == StableReader.FileIdentityStrength.Strong &&
            metaPathIdentity.EquivalentTo(request.LockedMetaIdentity) &&
            (handoff == null ||
                metaPathIdentity.EquivalentTo(handoff.MetaIdentity)) &&
            !metaPathIdentity.DeletePending;
        var identityAdmission = new YamlProvider.DocumentRangeV4SourceMetaIdentityAdmission(
            sourceIdentitySucceeded,
            metaIdentitySucceeded,
            sourceIdentitySucceeded && metaIdentitySucceeded,
            request.LockedSourceIdentity.Length);
        YamlProvider.DocumentRangeV4AdmissionResult admission;
        if (handoff != null)
        {
            if (!sourceIdentitySucceeded || !metaIdentitySucceeded)
            {
                return Failed(
                    stopwatch,
                    handoff.Receipt,
                    planning: null,
                    execution: null,
                    IndexWorkerV4RoutingCodes.RouteDrift,
                    "The source or meta identity changed after v4 admission.",
                    cancelled: false,
                    handoff.Receipt.PrefixBytesExamined);
            }

            admission = new YamlProvider.DocumentRangeV4AdmissionResult(
                handoff.Receipt,
                handoff.Ticket);
        }
        else
        {
            admission = YamlProvider.DocumentRangeV4AdmissionFilter.Evaluate(
                request.LogicalPath,
                request.Settings.ActiveProfile,
                identityAdmission,
                ReadOnlyMemory<byte>.Empty);
            if (admission.Receipt.ReasonCode ==
                    YamlProvider.DocumentRangeV4AdmissionReasons.ClassificationRejected &&
                admission.Receipt.PrefixClassificationReasonCode ==
                    YamlProvider.DocumentRangeV4PrefixReasons.Empty)
            {
                admission = YamlProvider.DocumentRangeV4AdmissionFilter.Evaluate(
                    request.LogicalPath,
                    request.Settings.ActiveProfile,
                    identityAdmission,
                    request.AdmissionPrefix.IsEmpty
                        ? ReadPrefix(sourceHandle, request.LockedSourceIdentity.Length)
                        : request.AdmissionPrefix);
            }
        }

        if (!admission.Receipt.ParallelAttemptAdmitted || admission.Ticket == null)
        {
            stopwatch.Stop();
            return new IndexWorkerV4RouteResult(
                OrdinaryRouteSelected: true,
                ParallelAttemptAdmitted: false,
                Success: false,
                Cancelled: false,
                admission.Receipt.ReasonCode,
                FailureCode: null,
                FailureMessage: null,
                stopwatch.ElapsedMilliseconds,
                V4LogicalSourceReadBytes: admission.Receipt.PrefixBytesExamined,
                admission.Receipt,
                Planning: null,
                Execution: null);
        }

        var gateAcquired = false;
        YamlProvider.DocumentRangeV4PlanningReceipt? planningReceipt = null;
        YamlProvider.DocumentRangeV4IntegrityReductionResult? execution = null;
        try
        {
            await sessionGate.WaitAsync(deadline.Token).ConfigureAwait(false);
            gateAcquired = true;
            var planning = YamlProvider.DocumentRangeV4AutomaticPlanner.TryCreate(
                sourceHandle,
                new YamlProvider.DocumentRangeV4PlanningRequest(
                    request.Settings.ActiveProfile,
                    admission.Ticket,
                    new YamlProvider.DocumentRangeV4PlanningIdentity(
                        request.SourceSha256,
                        request.MetaSha256,
                        ComputeIdentityPairHash(request.SourceSha256, request.MetaSha256)),
                    request.EngineBinaryHash),
                deadline.Token);
            planningReceipt = planning.Receipt;
            if (!planning.Receipt.Success || planning.Plan == null)
            {
                var timedOut = deadline.IsCancellationRequested &&
                    !cancellationToken.IsCancellationRequested;
                return Failed(
                    stopwatch,
                    admission.Receipt,
                    planning.Receipt,
                    execution: null,
                    timedOut ? YamlProvider.DocumentRangeV4CapacityCodes.FileTimeout :
                        planning.Receipt.ErrorCode ??
                            YamlProvider.DocumentRangeV4PlanningCodes.PlanFailed,
                    timedOut
                        ? "The automatic document-range attempt exceeded its pinned deadline."
                        : planning.Receipt.ErrorMessage ??
                            "Automatic document-range planning failed.",
                    cancelled: deadline.IsCancellationRequested,
                    planning.Receipt.LogicalProbeBytes);
            }

            execution = new YamlProvider.DocumentRangeV4IntegrityReductionSession().Execute(
                new YamlProvider.DocumentRangeV4IntegrityReductionRequest(
                    planning.Plan,
                    request.Settings.ActiveProfile,
                    request.PhysicalPath,
                    request.PhysicalPath + ".meta",
                    request.LockedSourceIdentity,
                    request.LockedMetaIdentity,
                    request.OutputProjectRoot,
                    request.SessionId,
                    request.LogicalPath,
                    request.SourceGuid,
                    ResourceProbe: request.ResourceProbe,
                    CapacityFault: request.CapacityFault,
                    ExpectedSourceSha256: request.SourceSha256),
                deadline.Token);
            if (!execution.Receipt.Success)
            {
                var timedOut = deadline.IsCancellationRequested &&
                    !cancellationToken.IsCancellationRequested;
                return Failed(
                    stopwatch,
                    admission.Receipt,
                    planning.Receipt,
                    execution,
                    timedOut ? YamlProvider.DocumentRangeV4CapacityCodes.FileTimeout :
                        execution.Receipt.ErrorCode ??
                            YamlProvider.DocumentRangeV4IntegrityReductionCodes.Rejected,
                    timedOut
                        ? "The automatic document-range attempt exceeded its pinned deadline."
                        : execution.Receipt.ErrorMessage ??
                            "Document-range integrity/reduction failed.",
                    cancelled: deadline.IsCancellationRequested,
                    execution.Receipt.ReadAccounting.TotalLogicalSourceReadBytes);
            }

            stopwatch.Stop();
            return new IndexWorkerV4RouteResult(
                OrdinaryRouteSelected: false,
                ParallelAttemptAdmitted: true,
                Success: true,
                Cancelled: false,
                IndexWorkerV4RoutingCodes.ParallelCompleted,
                FailureCode: null,
                FailureMessage: null,
                stopwatch.ElapsedMilliseconds,
                execution.Receipt.ReadAccounting.TotalLogicalSourceReadBytes,
                admission.Receipt,
                planning.Receipt,
                execution);
        }
        catch (OperationCanceledException)
        {
            var timedOut = deadline.IsCancellationRequested &&
                !cancellationToken.IsCancellationRequested;
            return Failed(
                stopwatch,
                admission.Receipt,
                planningReceipt,
                execution,
                timedOut ? YamlProvider.DocumentRangeV4CapacityCodes.FileTimeout :
                    YamlProvider.DocumentRangeV4CapacityCodes.Cancelled,
                timedOut
                    ? "The automatic document-range attempt exceeded its pinned deadline."
                    : "The automatic document-range attempt was cancelled.",
                cancelled: true,
                execution?.Receipt.ReadAccounting.TotalLogicalSourceReadBytes ??
                    planningReceipt?.LogicalProbeBytes ?? 0);
        }
        finally
        {
            if (gateAcquired)
            {
                sessionGate.Release();
            }
        }
    }

    private static IndexWorkerV4RouteResult Ordinary(string reasonCode)
    {
        return new IndexWorkerV4RouteResult(
            OrdinaryRouteSelected: true,
            ParallelAttemptAdmitted: false,
            Success: false,
            Cancelled: false,
            reasonCode,
            FailureCode: null,
            FailureMessage: null,
            ElapsedMilliseconds: 0,
            V4LogicalSourceReadBytes: 0,
            Admission: null,
            Planning: null,
            Execution: null);
    }

    private static IndexWorkerV4RouteResult Failed(
        Stopwatch stopwatch,
        YamlProvider.DocumentRangeV4AdmissionReceipt admission,
        YamlProvider.DocumentRangeV4PlanningReceipt? planning,
        YamlProvider.DocumentRangeV4IntegrityReductionResult? execution,
        string failureCode,
        string failureMessage,
        bool cancelled,
        long logicalSourceReadBytes)
    {
        stopwatch.Stop();
        return new IndexWorkerV4RouteResult(
            OrdinaryRouteSelected: false,
            ParallelAttemptAdmitted: true,
            Success: false,
            cancelled,
            failureCode,
            failureCode,
            failureMessage,
            stopwatch.ElapsedMilliseconds,
            logicalSourceReadBytes,
            admission,
            planning,
            execution);
    }

    private static ReadOnlyMemory<byte> ReadPrefix(
        Microsoft.Win32.SafeHandles.SafeFileHandle sourceHandle,
        long sourceLength)
    {
        var length = checked((int)Math.Min(
            sourceLength,
            YamlProvider.DocumentRangeV4UnityYamlPrefixClassifier.MaximumPrefixProbeBytes));
        if (length == 0)
        {
            return ReadOnlyMemory<byte>.Empty;
        }

        var bytes = new byte[length];
        var filled = 0;
        while (filled < bytes.Length)
        {
            var read = RandomAccess.Read(sourceHandle, bytes.AsSpan(filled), filled);
            if (read == 0)
            {
                break;
            }
            filled += read;
        }
        return filled == bytes.Length ? bytes : bytes.AsMemory(0, filled).ToArray();
    }

    private static StableReader.FileSignature? TryCaptureHandle(
        Microsoft.Win32.SafeHandles.SafeFileHandle handle)
    {
        try
        {
            return StableReader.WindowsFileIdentity.CaptureHandle(handle);
        }
        catch (Exception exception) when (
            exception is IOException or UnauthorizedAccessException or
                System.ComponentModel.Win32Exception or
                StableReader.WeakIdentityUnavailableException)
        {
            return null;
        }
    }

    private static StableReader.FileSignature? TryCapturePath(string path)
    {
        try
        {
            return StableReader.WindowsFileIdentity.CapturePath(path);
        }
        catch (Exception exception) when (
            exception is IOException or UnauthorizedAccessException or
                System.ComponentModel.Win32Exception or
                StableReader.WeakIdentityUnavailableException)
        {
            return null;
        }
    }

    internal static string ComputeIdentityPairHash(string sourceSha256, string metaSha256)
    {
        var value = "resdb-source-meta-pair-v1\n" + sourceSha256 + "\n" + metaSha256;
        return Convert.ToHexString(SHA256.HashData(Encoding.ASCII.GetBytes(value)))
            .ToLowerInvariant();
    }

    private static void ValidateRequest(IndexWorkerV4ExecutionRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(request.Settings);
        ArgumentNullException.ThrowIfNull(request.LockedSourceIdentity);
        ArgumentNullException.ThrowIfNull(request.LockedMetaIdentity);
        request.Settings.Validate();
        if (!IndexWorkerProtocol.IsJobId(request.JobId) ||
            string.IsNullOrWhiteSpace(request.LogicalPath) ||
            Path.IsPathFullyQualified(request.LogicalPath) ||
            !Path.IsPathFullyQualified(request.PhysicalPath) ||
            string.IsNullOrWhiteSpace(request.OutputProjectRoot) ||
            string.IsNullOrWhiteSpace(request.SessionId) ||
            !IndexWorkerProtocol.IsLowerHex(request.SourceGuid, 32) ||
            !IndexWorkerProtocol.IsLowerHex(request.SourceSha256, 64) ||
            !IndexWorkerProtocol.IsLowerHex(request.MetaSha256, 64) ||
            !IndexWorkerProtocol.IsLowerHex(request.EngineBinaryHash, 64))
        {
            throw new IndexWorkerContractException(
                "index_worker_v4_request_invalid",
                "The automatic document-range execution request is invalid.");
        }

        var handoff = request.AdmissionHandoff;
        if (handoff != null &&
            (handoff.SourceIdentity.Strength != StableReader.FileIdentityStrength.Strong ||
             handoff.MetaIdentity.Strength != StableReader.FileIdentityStrength.Strong ||
             handoff.SourceIdentity.DeletePending || handoff.MetaIdentity.DeletePending ||
             !handoff.Receipt.ParallelAttemptAdmitted ||
             handoff.Receipt.OrdinaryRouteSelected ||
             !string.Equals(
                 handoff.Ticket.ConfigurationHash,
                 request.Settings.ActiveProfile.ConfigurationHash,
                 StringComparison.Ordinal) ||
             handoff.Ticket.ProfileEpoch != request.Settings.ActiveProfile.ProfileEpoch ||
             handoff.Ticket.StableSourceLength != handoff.SourceIdentity.Length ||
             handoff.Prefix.Length < handoff.Receipt.PrefixBytesExamined ||
             handoff.Prefix.Length >
                 YamlProvider.DocumentRangeV4UnityYamlPrefixClassifier.MaximumPrefixProbeBytes))
        {
            throw new IndexWorkerContractException(
                "index_worker_v4_request_invalid",
                "The source-bound v4 admission handoff is invalid.");
        }
    }
}

internal sealed record IndexWorkerV4AggregatorAttemptReceipt(
    string State,
    int BatchCount,
    int FactCount,
    long SerializedFactBytes,
    long ElapsedMilliseconds,
    long SourceBytesRead,
    int DiagnosticCount);

internal static class IndexWorkerV4ProviderAttemptEmitter
{
    private const string ProviderName = "unity_yaml_v1";

    public static IndexWorkerV4AggregatorAttemptReceipt Complete(
        string attemptId,
        string logicalPath,
        string sourceGuid,
        IReadOnlyList<YamlProvider.NormalizedReferenceFact> facts,
        YamlProvider.FactBatchLimits limits,
        Aggregator.ProviderAttemptEvidence evidence,
        Action<YamlProvider.ProviderFileMessage, Aggregator.ProviderAttemptEvidence?> accept)
    {
        ArgumentNullException.ThrowIfNull(facts);
        var terminal = Emit(
            attemptId,
            logicalPath,
            sourceGuid,
            limits,
            evidence,
            accept,
            attempt =>
            {
                foreach (var fact in facts)
                {
                    attempt.WriteFact(fact);
                }
                attempt.Complete();
            });
        if (terminal is not YamlProvider.FileCompleted completed)
        {
            throw new IndexWorkerContractException(
                IndexWorkerV4RoutingCodes.AggregatorCommitFailed,
                "The reduced v4 Provider attempt did not complete atomically.");
        }
        return new IndexWorkerV4AggregatorAttemptReceipt(
            "completed",
            completed.BatchCount,
            completed.FactCount,
            completed.SerializedFactBytes,
            evidence.ElapsedMilliseconds,
            evidence.SourceBytesRead,
            evidence.DiagnosticCount);
    }

    public static IndexWorkerV4AggregatorAttemptReceipt Fail(
        string attemptId,
        string logicalPath,
        string sourceGuid,
        string failureCode,
        string failureMessage,
        bool cancelled,
        YamlProvider.FactBatchLimits limits,
        Aggregator.ProviderAttemptEvidence evidence,
        Action<YamlProvider.ProviderFileMessage, Aggregator.ProviderAttemptEvidence?> accept)
    {
        var terminal = Emit(
            attemptId,
            logicalPath,
            sourceGuid,
            limits,
            evidence,
            accept,
            attempt => attempt.Fail(failureCode, failureMessage, cancelled));
        if (terminal is not YamlProvider.FileFailed failed)
        {
            throw new IndexWorkerContractException(
                IndexWorkerV4RoutingCodes.AggregatorCommitFailed,
                "The failed v4 Provider attempt did not emit one terminal failure.");
        }
        return new IndexWorkerV4AggregatorAttemptReceipt(
            cancelled ? "cancelled" : "failed",
            failed.ProvisionalBatchCount,
            failed.ProvisionalFactCount,
            SerializedFactBytes: 0,
            evidence.ElapsedMilliseconds,
            evidence.SourceBytesRead,
            evidence.DiagnosticCount);
    }

    private static YamlProvider.ProviderFileMessage Emit(
        string attemptId,
        string logicalPath,
        string sourceGuid,
        YamlProvider.FactBatchLimits limits,
        Aggregator.ProviderAttemptEvidence evidence,
        Action<YamlProvider.ProviderFileMessage, Aggregator.ProviderAttemptEvidence?> accept,
        Action<YamlProvider.ProviderFileAttempt> execute)
    {
        ArgumentNullException.ThrowIfNull(limits);
        ArgumentNullException.ThrowIfNull(evidence);
        ArgumentNullException.ThrowIfNull(accept);
        ArgumentNullException.ThrowIfNull(execute);
        YamlProvider.ProviderFileMessage? terminal = null;
        void EmitOne(YamlProvider.ProviderFileMessage message)
        {
            var terminalEvidence = message is YamlProvider.FileCompleted or
                YamlProvider.FileFailed
                ? evidence
                : null;
            accept(message, terminalEvidence);
            if (terminalEvidence != null)
            {
                terminal = message;
            }
        }

        var attempt = new YamlProvider.ProviderFileAttempt(
            attemptId,
            logicalPath,
            sourceGuid,
            ProviderName,
            limits,
            EmitOne);
        execute(attempt);
        return terminal ?? throw new IndexWorkerContractException(
            IndexWorkerV4RoutingCodes.AggregatorCommitFailed,
            "The v4 Provider attempt emitted no terminal message.");
    }
}

internal sealed record IndexWorkerV4AttemptReceipt(
    string Schema,
    string JobId,
    string LogicalPath,
    string SourceGuid,
    string SettingsSource,
    string Mode,
    string SettingsConfigurationHash,
    long SettingsProfileEpoch,
    string EffectiveProfileConfigurationHash,
    string SourceIdentitySha256,
    string MetaIdentitySha256,
    string PairIdentitySha256,
    long IdentityReadBytes,
    string TerminalDecision,
    string? FailureCode,
    string? FailureMessage,
    int ParserFallbackCount,
    YamlProvider.DocumentRangeV4AdmissionReceipt Admission,
    YamlProvider.DocumentRangeV4PlanningReceipt? Planning,
    YamlProvider.DocumentRangeV4IntegrityReductionReceipt? Execution,
    IndexWorkerV4AggregatorAttemptReceipt Aggregator)
{
    public const string ExpectedSchema = "resdb-index-worker-v4-attempt-receipt-v1";
}

internal sealed record IndexWorkerV4DecisionCount(string ReasonCode, long Count);

internal sealed record IndexWorkerV4AttemptSummary(
    string Schema,
    bool SettingsPinned,
    string? SettingsConfigurationHash,
    long? SettingsProfileEpoch,
    string? EffectiveProfileConfigurationHash,
    long RoutingDecisionCount,
    long OrdinaryRouteCount,
    long ParallelAdmittedCount,
    long ParallelCompletedCount,
    long ParallelFailedCount,
    long ParserFallbackCount,
    int DetailedReceiptCount,
    long DetailedReceiptBytes,
    int ReceiptWriteFailureCount,
    string DecisionSetSha256,
    string DetailedReceiptSetSha256,
    string? ReceiptDirectoryName,
    IReadOnlyList<IndexWorkerV4DecisionCount> DecisionCounts,
    bool Complete)
{
    public const string ExpectedSchema = "resdb-index-worker-v4-attempt-summary-v1";

    public static IndexWorkerV4AttemptSummary Unpinned()
    {
        return new IndexWorkerV4AttemptSummary(
            ExpectedSchema,
            SettingsPinned: false,
            SettingsConfigurationHash: null,
            SettingsProfileEpoch: null,
            EffectiveProfileConfigurationHash: null,
            RoutingDecisionCount: 0,
            OrdinaryRouteCount: 0,
            ParallelAdmittedCount: 0,
            ParallelCompletedCount: 0,
            ParallelFailedCount: 0,
            ParserFallbackCount: 0,
            DetailedReceiptCount: 0,
            DetailedReceiptBytes: 0,
            ReceiptWriteFailureCount: 0,
            IndexWorkerV4MultisetDigest.Empty("v4-routing-decisions-v1"),
            IndexWorkerV4MultisetDigest.Empty("v4-detailed-receipts-v1"),
            ReceiptDirectoryName: null,
            Array.Empty<IndexWorkerV4DecisionCount>(),
            Complete: true);
    }

    public void Validate()
    {
        ArgumentNullException.ThrowIfNull(DecisionCounts);
        var countsValid = RoutingDecisionCount >= 0 && OrdinaryRouteCount >= 0 &&
            ParallelAdmittedCount >= 0 && ParallelCompletedCount >= 0 &&
            ParallelFailedCount >= 0 && ParserFallbackCount == 0 &&
            DetailedReceiptCount >= 0 && DetailedReceiptBytes >= 0 &&
            ReceiptWriteFailureCount >= 0 &&
            OrdinaryRouteCount + ParallelAdmittedCount == RoutingDecisionCount &&
            ParallelCompletedCount + ParallelFailedCount == DetailedReceiptCount &&
            DecisionCounts.Count <= 32 &&
            DecisionCounts.All(value => !string.IsNullOrWhiteSpace(value.ReasonCode) &&
                value.Count > 0) &&
            DecisionCounts.Select(value => value.ReasonCode)
                .SequenceEqual(
                    DecisionCounts.Select(value => value.ReasonCode)
                        .Distinct(StringComparer.Ordinal)
                        .Order(StringComparer.Ordinal),
                    StringComparer.Ordinal) &&
            DecisionCounts.Sum(value => value.Count) == RoutingDecisionCount &&
            IndexWorkerProtocol.IsLowerHex(DecisionSetSha256, 64) &&
            IndexWorkerProtocol.IsLowerHex(DetailedReceiptSetSha256, 64);
        if (!countsValid || Schema != ExpectedSchema)
        {
            throw Invalid("The v4 attempt summary count or digest shape is invalid.");
        }

        if (!SettingsPinned)
        {
            if (SettingsConfigurationHash != null || SettingsProfileEpoch != null ||
                EffectiveProfileConfigurationHash != null || RoutingDecisionCount != 0 ||
                DetailedReceiptCount != 0 || ReceiptDirectoryName != null || !Complete)
            {
                throw Invalid("An unpinned v4 summary cannot contain attempt state.");
            }
            return;
        }

        if (!IndexWorkerProtocol.IsLowerHex(SettingsConfigurationHash, 64) ||
            SettingsProfileEpoch is < 0 or null ||
            !IndexWorkerProtocol.IsLowerHex(EffectiveProfileConfigurationHash, 64) ||
            (DetailedReceiptCount == 0) != (ReceiptDirectoryName == null) ||
            (ReceiptDirectoryName != null && !IsReceiptDirectoryName(
                ReceiptDirectoryName)) ||
            (Complete && (ReceiptWriteFailureCount != 0 ||
                ParallelAdmittedCount != DetailedReceiptCount)))
        {
            throw Invalid("The pinned v4 attempt summary is inconsistent.");
        }
    }

    public void ValidateAgainst(IndexWorkerAttemptSettingsHandoff handoff)
    {
        ArgumentNullException.ThrowIfNull(handoff);
        Validate();
        if (!SettingsPinned ||
            !string.Equals(
                SettingsConfigurationHash,
                handoff.SettingsConfigurationHash,
                StringComparison.Ordinal) ||
            SettingsProfileEpoch != handoff.SettingsProfileEpoch ||
            !string.Equals(
                EffectiveProfileConfigurationHash,
                handoff.EffectiveProfileConfigurationHash,
                StringComparison.Ordinal))
        {
            throw Invalid("The Worker result v4 summary does not match its request handoff.");
        }
    }

    private static ProjectServiceContractException Invalid(string message)
    {
        return new ProjectServiceContractException(
            "index_worker_v4_summary_invalid",
            message);
    }

    private static bool IsReceiptDirectoryName(string value)
    {
        const string suffix = ".v4-attempts";
        return value.EndsWith(suffix, StringComparison.Ordinal) &&
            value.Length > suffix.Length &&
            IndexWorkerProtocol.IsJobId(value[..^suffix.Length]);
    }
}

internal sealed class IndexWorkerV4ReceiptStore
{
    public const int MaximumAttemptReceiptBytes = 256 * 1024;

    private const string MarkerName = ".resdb-index-worker-v4-receipts-v1";
    private const string MarkerContent = "resdb-index-worker-v4-receipts-v1\n";
    private const int MaximumRecoveryEntries = 4096;

    private static readonly JsonSerializerOptions JsonOptions = CreateJsonOptions();

    private readonly object sync = new();
    private readonly ProjectServicePaths projectPaths;
    private readonly IndexWorkerPaths paths;
    private readonly string jobId;
    private readonly IndexWorkerV4PinnedSettings settings;
    private readonly IndexWorkerV4MultisetDigest decisionDigest =
        new("v4-routing-decisions-v1");
    private readonly IndexWorkerV4MultisetDigest receiptDigest =
        new("v4-detailed-receipts-v1");
    private readonly Dictionary<string, long> decisionCounts = new(StringComparer.Ordinal);
    private long routingDecisionCount;
    private long ordinaryRouteCount;
    private long parallelAdmittedCount;
    private long parallelCompletedCount;
    private long parallelFailedCount;
    private int detailedReceiptCount;
    private long detailedReceiptBytes;
    private int receiptWriteFailureCount;
    private bool receiptRootCreated;

    public IndexWorkerV4ReceiptStore(
        ProjectServicePaths projectPaths,
        IndexWorkerPaths paths,
        IndexWorkerV4PinnedSettings settings)
    {
        this.projectPaths = projectPaths ?? throw new ArgumentNullException(nameof(projectPaths));
        this.paths = paths ?? throw new ArgumentNullException(nameof(paths));
        this.settings = settings ?? throw new ArgumentNullException(nameof(settings));
        settings.Validate();
        jobId = Path.GetFileName(paths.RequestPath)[..^".request.json".Length];
        projectPaths.AssertOwned(paths.V4AttemptReceiptRoot);
    }

    public IndexWorkerV4PinnedSettings Settings => settings;

    public void PrepareForRun()
    {
        if (!Directory.Exists(paths.V4AttemptReceiptRoot))
        {
            return;
        }

        projectPaths.AssertOwned(paths.V4AttemptReceiptRoot);
        var marker = Path.Combine(paths.V4AttemptReceiptRoot, MarkerName);
        projectPaths.AssertOwned(marker);
        if (!File.Exists(marker) || !string.Equals(
                File.ReadAllText(marker, Encoding.ASCII),
                MarkerContent,
                StringComparison.Ordinal))
        {
            throw new IndexWorkerContractException(
                "index_worker_v4_receipt_not_owned",
                "Index Worker refused to replace an unmarked v4 receipt directory.");
        }

        var entries = 0;
        foreach (var entry in Directory.EnumerateFileSystemEntries(
            paths.V4AttemptReceiptRoot,
            "*",
            SearchOption.AllDirectories))
        {
            projectPaths.AssertOwned(entry);
            if ((File.GetAttributes(entry) & FileAttributes.ReparsePoint) != 0 ||
                ++entries > MaximumRecoveryEntries)
            {
                throw new IndexWorkerContractException(
                    "index_worker_v4_receipt_recovery_invalid",
                    "The previous v4 receipt directory is unsafe or exceeds recovery bounds.");
            }
        }
        Directory.Delete(paths.V4AttemptReceiptRoot, recursive: true);
    }

    public void RecordDecision(
        string logicalPath,
        string sourceGuid,
        IndexWorkerV4RouteResult result)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(logicalPath);
        ArgumentException.ThrowIfNullOrWhiteSpace(sourceGuid);
        ArgumentNullException.ThrowIfNull(result);
        var providerKind = result.Admission?.ProviderKind ??
            YamlProvider.DocumentRangeV4ProviderCapabilityRegistry.Resolve(
                YamlProvider.UnityYamlExtensionRegistry.Select(logicalPath)).ProviderKind;
        var decision = result.Admission?.Decision ??
            YamlProvider.DocumentRangeV4AdmissionFilter.OrdinaryDecision;
        var entry = new IndexWorkerV4DecisionDigestEntry(
            logicalPath,
            sourceGuid,
            settings.Mode,
            settings.SettingsConfigurationHash,
            settings.SettingsProfileEpoch,
            settings.EffectiveProfileConfigurationHash,
            providerKind,
            decision,
            result.ReasonCode,
            result.OrdinaryRouteSelected,
            result.ParallelAttemptAdmitted,
            result.ParserFallbackCount);
        var bytes = Serialize(entry, includeLf: false);
        lock (sync)
        {
            decisionDigest.Add(bytes);
            routingDecisionCount++;
            if (result.OrdinaryRouteSelected)
            {
                ordinaryRouteCount++;
            }
            if (result.ParallelAttemptAdmitted)
            {
                parallelAdmittedCount++;
            }
            decisionCounts[result.ReasonCode] =
                decisionCounts.GetValueOrDefault(result.ReasonCode) + 1;
        }
    }

    public void RecordAttempt(IndexWorkerV4AttemptReceipt receipt)
    {
        ArgumentNullException.ThrowIfNull(receipt);
        ValidateReceipt(receipt);
        var bytes = Serialize(receipt, includeLf: true);
        if (bytes.Length > MaximumAttemptReceiptBytes)
        {
            lock (sync)
            {
                receiptWriteFailureCount++;
            }
            throw ReceiptFailure("A v4 attempt receipt exceeds its hard byte limit.");
        }

        var fileName = HashToken(receipt.LogicalPath + "\0" + receipt.SourceGuid) +
            ".receipt.json";
        var path = Path.Combine(paths.V4AttemptReceiptRoot, fileName);
        var temporaryPath = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        projectPaths.AssertOwned(path);
        projectPaths.AssertOwned(temporaryPath);
        try
        {
            EnsureReceiptRoot();
            using (var stream = new FileStream(
                temporaryPath,
                FileMode.CreateNew,
                FileAccess.Write,
                FileShare.None))
            {
                stream.Write(bytes);
                stream.Flush(flushToDisk: true);
            }
            File.Move(temporaryPath, path);
        }
        catch (Exception exception) when (
            exception is IOException or UnauthorizedAccessException or
                ProjectServiceContractException)
        {
            lock (sync)
            {
                receiptWriteFailureCount++;
            }
            throw ReceiptFailure("A bounded v4 attempt receipt could not be persisted.", exception);
        }
        finally
        {
            if (File.Exists(temporaryPath))
            {
                File.Delete(temporaryPath);
            }
        }

        lock (sync)
        {
            receiptDigest.Add(bytes);
            detailedReceiptCount++;
            detailedReceiptBytes = checked(detailedReceiptBytes + bytes.LongLength);
            if (receipt.Aggregator.State == "completed")
            {
                parallelCompletedCount++;
            }
            else
            {
                parallelFailedCount++;
            }
        }
    }

    public IndexWorkerV4AttemptSummary Snapshot()
    {
        lock (sync)
        {
            var complete = receiptWriteFailureCount == 0 &&
                parallelAdmittedCount == detailedReceiptCount;
            var summary = new IndexWorkerV4AttemptSummary(
                IndexWorkerV4AttemptSummary.ExpectedSchema,
                SettingsPinned: true,
                settings.SettingsConfigurationHash,
                settings.SettingsProfileEpoch,
                settings.EffectiveProfileConfigurationHash,
                routingDecisionCount,
                ordinaryRouteCount,
                parallelAdmittedCount,
                parallelCompletedCount,
                parallelFailedCount,
                ParserFallbackCount: 0,
                detailedReceiptCount,
                detailedReceiptBytes,
                receiptWriteFailureCount,
                decisionDigest.Snapshot(),
                receiptDigest.Snapshot(),
                detailedReceiptCount == 0 ? null : Path.GetFileName(paths.V4AttemptReceiptRoot),
                decisionCounts
                    .OrderBy(value => value.Key, StringComparer.Ordinal)
                    .Select(value => new IndexWorkerV4DecisionCount(value.Key, value.Value))
                    .ToArray(),
                complete);
            summary.Validate();
            return summary;
        }
    }

    public static byte[] SerializeReceipt(IndexWorkerV4AttemptReceipt receipt)
    {
        return Serialize(receipt, includeLf: true);
    }

    public static byte[] SerializeSummary(IndexWorkerV4AttemptSummary summary)
    {
        return Serialize(summary, includeLf: true);
    }

    private void EnsureReceiptRoot()
    {
        lock (sync)
        {
            if (receiptRootCreated)
            {
                return;
            }
            if (Directory.Exists(paths.V4AttemptReceiptRoot))
            {
                throw ReceiptFailure("The v4 attempt receipt directory already exists.");
            }
            Directory.CreateDirectory(paths.V4AttemptReceiptRoot);
            var marker = Path.Combine(paths.V4AttemptReceiptRoot, MarkerName);
            projectPaths.AssertOwned(marker);
            File.WriteAllText(marker, MarkerContent, Encoding.ASCII);
            receiptRootCreated = true;
        }
    }

    private void ValidateReceipt(IndexWorkerV4AttemptReceipt receipt)
    {
        if (receipt.Schema != IndexWorkerV4AttemptReceipt.ExpectedSchema ||
            receipt.JobId != jobId ||
            string.IsNullOrWhiteSpace(receipt.LogicalPath) ||
            Path.IsPathFullyQualified(receipt.LogicalPath) ||
            !IndexWorkerProtocol.IsLowerHex(receipt.SourceGuid, 32) ||
            receipt.SettingsSource != settings.SettingsSource ||
            receipt.Mode != settings.Mode ||
            receipt.SettingsConfigurationHash != settings.SettingsConfigurationHash ||
            receipt.SettingsProfileEpoch != settings.SettingsProfileEpoch ||
            receipt.EffectiveProfileConfigurationHash !=
                settings.EffectiveProfileConfigurationHash ||
            !IndexWorkerProtocol.IsLowerHex(receipt.SourceIdentitySha256, 64) ||
            !IndexWorkerProtocol.IsLowerHex(receipt.MetaIdentitySha256, 64) ||
            !IndexWorkerProtocol.IsLowerHex(receipt.PairIdentitySha256, 64) ||
            receipt.IdentityReadBytes < 0 || receipt.ParserFallbackCount != 0 ||
            !receipt.Admission.ParallelAttemptAdmitted ||
            receipt.Admission.ParserFallbackAllowed ||
            receipt.Admission.ConfigurationHash !=
                settings.EffectiveProfileConfigurationHash ||
            receipt.Admission.ProfileEpoch != settings.SettingsProfileEpoch ||
            (receipt.Planning != null &&
                (receipt.Planning.ConfigurationHash !=
                    settings.EffectiveProfileConfigurationHash ||
                 receipt.Planning.ProfileEpoch != settings.SettingsProfileEpoch)) ||
            (receipt.Execution != null &&
                receipt.Execution.ConfigurationHash !=
                    settings.EffectiveProfileConfigurationHash) ||
            receipt.Aggregator.BatchCount < 0 || receipt.Aggregator.FactCount < 0 ||
            receipt.Aggregator.SerializedFactBytes < 0 ||
            receipt.Aggregator.ElapsedMilliseconds < 0 ||
            receipt.Aggregator.SourceBytesRead < 0 ||
            receipt.Aggregator.DiagnosticCount < 0 ||
            receipt.Aggregator.State is not ("completed" or "failed" or "cancelled") ||
            (receipt.Aggregator.State == "completed") !=
                (receipt.FailureCode == null && receipt.Execution is { Success: true }))
        {
            throw ReceiptFailure("A v4 attempt receipt violates its provenance or terminal shape.");
        }
    }

    private static byte[] Serialize<T>(T value, bool includeLf)
    {
        var json = JsonSerializer.SerializeToUtf8Bytes(value, JsonOptions);
        if (!includeLf)
        {
            return json;
        }
        var result = new byte[json.Length + 1];
        json.CopyTo(result, 0);
        result[^1] = (byte)'\n';
        return result;
    }

    private static string HashToken(string value)
    {
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value)))
            .ToLowerInvariant();
    }

    private static JsonSerializerOptions CreateJsonOptions()
    {
        var options = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
            WriteIndented = false,
            DefaultIgnoreCondition = JsonIgnoreCondition.Never,
            PropertyNameCaseInsensitive = false,
            UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow
        };
        options.Converters.Add(new JsonStringEnumConverter(JsonNamingPolicy.SnakeCaseLower));
        return options;
    }

    private static IndexWorkerContractException ReceiptFailure(
        string message,
        Exception? inner = null)
    {
        return new IndexWorkerContractException(
            IndexWorkerV4RoutingCodes.ReceiptWriteFailed,
            message,
            inner);
    }

    private sealed record IndexWorkerV4DecisionDigestEntry(
        string LogicalPath,
        string SourceGuid,
        string Mode,
        string SettingsConfigurationHash,
        long SettingsProfileEpoch,
        string EffectiveProfileConfigurationHash,
        string ProviderKind,
        string Decision,
        string ReasonCode,
        bool OrdinaryRouteSelected,
        bool ParallelAttemptAdmitted,
        int ParserFallbackCount);
}

internal sealed class IndexWorkerV4MultisetDigest
{
    private readonly string domain;
    private readonly byte[] xor = new byte[32];
    private readonly byte[] sum = new byte[32];
    private long count;

    public IndexWorkerV4MultisetDigest(string domain)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(domain);
        this.domain = domain;
    }

    public void Add(ReadOnlySpan<byte> canonicalItem)
    {
        Span<byte> digest = stackalloc byte[32];
        _ = SHA256.HashData(canonicalItem, digest);
        var carry = 0;
        for (var index = digest.Length - 1; index >= 0; index--)
        {
            xor[index] ^= digest[index];
            var value = sum[index] + digest[index] + carry;
            sum[index] = (byte)value;
            carry = value >> 8;
        }
        count = checked(count + 1);
    }

    public string Snapshot()
    {
        var domainBytes = Encoding.ASCII.GetBytes(domain);
        var bytes = new byte[domainBytes.Length + 1 + sizeof(long) + xor.Length + sum.Length];
        domainBytes.CopyTo(bytes, 0);
        bytes[domainBytes.Length] = 0;
        BinaryPrimitives.WriteInt64BigEndian(
            bytes.AsSpan(domainBytes.Length + 1, sizeof(long)),
            count);
        xor.CopyTo(bytes, domainBytes.Length + 1 + sizeof(long));
        sum.CopyTo(bytes, domainBytes.Length + 1 + sizeof(long) + xor.Length);
        return Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();
    }

    public static string Empty(string domain)
    {
        return new IndexWorkerV4MultisetDigest(domain).Snapshot();
    }
}
