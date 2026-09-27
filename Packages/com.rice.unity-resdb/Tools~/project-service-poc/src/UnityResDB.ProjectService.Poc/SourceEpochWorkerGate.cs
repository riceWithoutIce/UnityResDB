using System.Collections.ObjectModel;
using System.Runtime.ExceptionServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Serialization;
using Aggregator = Rice.UnityResDB.FactAggregator;

namespace Rice.UnityResDB.ProjectService;

internal sealed record SourceEpochWorkerFastHandoff(
    [property: JsonRequired] string Schema,
    [property: JsonRequired] string CommandIdentity,
    [property: JsonRequired] string ProfileIdentity,
    [property: JsonRequired] string ResultIdentity,
    [property: JsonRequired] string JobId,
    [property: JsonRequired] string WorkerLaunchId,
    [property: JsonRequired] string Generation,
    [property: JsonRequired] string ProjectId,
    [property: JsonRequired] string ProjectIdentity,
    [property: JsonRequired] string ConfigurationSha256,
    [property: JsonRequired] string ScopeSha256,
    [property: JsonRequired] IReadOnlyList<IndexWorkerSourceRoot> SourceRoots,
    [property: JsonRequired] IReadOnlyList<string> Excludes,
    [property: JsonRequired] SourceEpochPathComparison PathComparison,
    [property: JsonRequired] string ClassificationPolicyIdentity,
    [property: JsonRequired] string ExecutionProfileIdentity,
    [property: JsonRequired] string BindingIdentity,
    [property: JsonRequired] IndexWorkerAttemptSettingsHandoff AttemptSettings,
    [property: JsonRequired] ProductionExecutionProfileSnapshot ExecutionProfile,
    [property: JsonRequired] int QuietWindowMilliseconds,
    [property: JsonRequired] int RoundDeadlineMilliseconds,
    [property: JsonRequired] bool RequireCompleteCandidate,
    bool DeferLargeYaml = false,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    string? CoveragePolicyIdentity = null)
{
    public const string ExpectedSchema = "resdb-index-worker-fast-handoff-v1";
    public const string ScopedSchema = "resdb-index-worker-fast-handoff-v2";
    public const string ExpectedCommandIdentity = "fast_full_rebuild_v1";
    public const string ExpectedProfileIdentity = "fast_full_rebuild_profile_v1";
    public const string ExpectedResultIdentity = "fast_full_rebuild_result_v1";
    public const string ScopedResultIdentity = "full_rebuild_result_v1";
    public const string ScopedCoveragePolicyIdentity = "full_rebuild_coverage_v1";
    public const string CanonicalCommandIdentity = "full_rebuild_v1";
    public const string DeferredLargeYamlReason = "large_yaml_policy_disabled";
    public const string ExpectedClassificationPolicyIdentity =
        "stable-resource-class-policy-v1";

    public static SourceEpochWorkerFastHandoff Create(
        ProjectServicePaths paths,
        string jobId,
        string workerLaunchId,
        string generation,
        string projectId,
        string configurationSha256,
        IReadOnlyList<IndexWorkerSourceRoot> sourceRoots,
        IReadOnlyList<string> excludes,
        SourceEpochPathComparison pathComparison,
        IndexWorkerAttemptSettingsHandoff attemptSettings,
        ProductionExecutionProfileSnapshot executionProfile,
        int quietWindowMilliseconds,
        int roundDeadlineMilliseconds,
        bool requireCompleteCandidate = true,
        bool deferLargeYaml = false,
        string? commandIdentity = null)
    {
        ArgumentNullException.ThrowIfNull(paths);
        ArgumentNullException.ThrowIfNull(sourceRoots);
        ArgumentNullException.ThrowIfNull(excludes);
        var roots = sourceRoots.ToArray();
        var frozenExcludes = excludes.ToArray();
        var projectIdentity = ExternalControlProtocol.ComputeInstanceId(
            paths.ProjectRoot,
            projectId);
        var executionIdentity = ComputeExecutionProfileIdentity(executionProfile);
        var scopeIdentity = ComputeScopeSha256(
            projectIdentity,
            configurationSha256,
            roots,
            frozenExcludes,
            pathComparison,
            ExpectedClassificationPolicyIdentity,
            executionIdentity,
            deferLargeYaml ? ScopedCoveragePolicyIdentity : null);
        var binding = SourceEpochKernel.FreezeBindingForIntegration(
            CreateBindingInput(
                roots,
                frozenExcludes,
                pathComparison,
                executionIdentity,
                scopeIdentity));
        var handoff = new SourceEpochWorkerFastHandoff(
            deferLargeYaml ? ScopedSchema : ExpectedSchema,
            commandIdentity ?? ExpectedCommandIdentity,
            ExpectedProfileIdentity,
            deferLargeYaml ? ScopedResultIdentity : ExpectedResultIdentity,
            jobId,
            workerLaunchId,
            generation,
            projectId,
            projectIdentity,
            configurationSha256,
            scopeIdentity,
            new ReadOnlyCollection<IndexWorkerSourceRoot>(roots),
            new ReadOnlyCollection<string>(frozenExcludes),
            pathComparison,
            ExpectedClassificationPolicyIdentity,
            executionIdentity,
            binding.Identity,
            attemptSettings,
            executionProfile,
            quietWindowMilliseconds,
            roundDeadlineMilliseconds,
            requireCompleteCandidate,
            deferLargeYaml,
            deferLargeYaml ? ScopedCoveragePolicyIdentity : null);
        handoff.Validate(paths);
        return handoff;
    }

    public SourceEpochFrozenBinding Validate(ProjectServicePaths paths)
    {
        ArgumentNullException.ThrowIfNull(paths);
        var scoped = Schema == ScopedSchema && DeferLargeYaml && RequireCompleteCandidate &&
            ResultIdentity == ScopedResultIdentity &&
            CoveragePolicyIdentity == ScopedCoveragePolicyIdentity;
        var legacy = Schema == ExpectedSchema && !DeferLargeYaml &&
            ResultIdentity == ExpectedResultIdentity && CoveragePolicyIdentity == null;
        if ((!scoped && !legacy) ||
            (scoped
                ? CommandIdentity is not (ExpectedCommandIdentity or CanonicalCommandIdentity)
                : CommandIdentity != ExpectedCommandIdentity) ||
            ProfileIdentity != ExpectedProfileIdentity ||
            !IndexWorkerProtocol.IsJobId(JobId))
        {
            throw Invalid("Fast Worker handoff identity is unsupported.");
        }

        ExternalControlProtocol.RequireUuidV4(WorkerLaunchId, "fast_handoff.worker_launch_id");
        ExternalControlProtocol.RequireUuidV4(ProjectId, "fast_handoff.project_id");
        ExternalControlProtocol.RequireSha256(ProjectIdentity, "fast_handoff.project_identity");
        ExternalControlProtocol.RequireSha256(
            ConfigurationSha256,
            "fast_handoff.configuration_sha256");
        ExternalControlProtocol.RequireSha256(ScopeSha256, "fast_handoff.scope_sha256");
        ExternalControlProtocol.RequireSha256(BindingIdentity, "fast_handoff.binding_identity");
        Aggregator.GenerationControlDocument.RequireGeneration(Generation);
        if (!string.Equals(
                ProjectIdentity,
                ExternalControlProtocol.ComputeInstanceId(paths.ProjectRoot, ProjectId),
                StringComparison.Ordinal))
        {
            throw Invalid("Fast Worker handoff belongs to another project identity.");
        }

        ArgumentNullException.ThrowIfNull(SourceRoots);
        ArgumentNullException.ThrowIfNull(Excludes);
        ArgumentNullException.ThrowIfNull(AttemptSettings);
        ArgumentNullException.ThrowIfNull(ExecutionProfile);
        if (SourceRoots.Count is < 1 or > 256 || Excludes.Count > 4096 ||
            QuietWindowMilliseconds is < 1 or > 60_000 ||
            RoundDeadlineMilliseconds is < 1 or > 600_000 ||
            QuietWindowMilliseconds > RoundDeadlineMilliseconds ||
            PathComparison is not (
                SourceEpochPathComparison.Ordinal or SourceEpochPathComparison.OrdinalIgnoreCase) ||
            ClassificationPolicyIdentity != ExpectedClassificationPolicyIdentity)
        {
            throw Invalid("Fast Worker handoff limits or policy identity are invalid.");
        }

        AttemptSettings.Validate();
        ExecutionProfile.Validate();
        if (!string.Equals(AttemptSettings.ProjectId, ProjectId, StringComparison.Ordinal) ||
            !string.Equals(
                ExecutionProfileIdentity,
                ComputeExecutionProfileIdentity(ExecutionProfile),
                StringComparison.Ordinal))
        {
            throw Invalid("Fast Worker settings or execution profile identity drifted.");
        }

        string? previousRoot = null;
        var logicalRoots = new HashSet<string>(
            PathComparison == SourceEpochPathComparison.Ordinal
                ? StringComparer.Ordinal
                : StringComparer.OrdinalIgnoreCase);
        foreach (var root in SourceRoots)
        {
            ArgumentNullException.ThrowIfNull(root);
            var logical = LogicalPath.NormalizeRoot(root.LogicalRoot);
            var physical = Path.GetFullPath(root.PhysicalRoot).TrimEnd('\\', '/');
            if (!string.Equals(logical, root.LogicalRoot, StringComparison.Ordinal) ||
                !string.Equals(physical, root.PhysicalRoot, StringComparison.Ordinal) ||
                !logicalRoots.Add(logical) ||
                previousRoot != null && string.CompareOrdinal(previousRoot, logical) >= 0 ||
                !IndexWorkerProtocol.IsLowerHex(root.ResolutionToken, 64) ||
                root.SyntheticYamlReadDelayMilliseconds != 0 ||
                paths.IsProduction && root.SyntheticFixture)
            {
                throw Invalid("Fast Worker source roots are not canonical and uniquely ordered.");
            }

            previousRoot = logical;
            IndexWorkerSourceResolver.ValidatePhysicalRootForIntegration(paths, root);
        }

        string? previousExclude = null;
        foreach (var exclude in Excludes)
        {
            var normalized = LogicalPath.NormalizeRelative(exclude);
            if (!string.Equals(normalized, exclude, StringComparison.Ordinal) ||
                previousExclude != null && string.CompareOrdinal(previousExclude, exclude) >= 0)
            {
                throw Invalid("Fast Worker excludes are not canonical and uniquely ordered.");
            }

            previousExclude = exclude;
        }

        var expectedScope = ComputeScopeSha256(
            ProjectIdentity,
            ConfigurationSha256,
            SourceRoots,
            Excludes,
            PathComparison,
            ClassificationPolicyIdentity,
            ExecutionProfileIdentity,
            CoveragePolicyIdentity);
        if (!string.Equals(ScopeSha256, expectedScope, StringComparison.Ordinal))
        {
            throw Invalid("Fast Worker scope digest does not match its frozen inputs.");
        }

        SourceEpochFrozenBinding binding;
        try
        {
            binding = SourceEpochKernel.FreezeBindingForIntegration(CreateBindingInput());
        }
        catch (SourceEpochKernelException exception)
        {
            throw Invalid("Fast Worker Source Epoch binding is invalid.", exception);
        }

        if (!string.Equals(BindingIdentity, binding.Identity, StringComparison.Ordinal))
        {
            throw Invalid("Fast Worker binding digest does not match its frozen inputs.");
        }

        return binding;
    }

    public SourceEpochBindingInput CreateBindingInput()
    {
        return CreateBindingInput(
            SourceRoots,
            Excludes,
            PathComparison,
            ExecutionProfileIdentity,
            ScopeSha256);
    }

    private static SourceEpochBindingInput CreateBindingInput(
        IReadOnlyList<IndexWorkerSourceRoot> sourceRoots,
        IReadOnlyList<string> configuredExcludes,
        SourceEpochPathComparison pathComparison,
        string executionProfileIdentity,
        string scopeSha256)
    {
        var logicalRoots = sourceRoots.Select(value => value.LogicalRoot).ToArray();
        var comparison = pathComparison == SourceEpochPathComparison.Ordinal
            ? StringComparison.Ordinal
            : StringComparison.OrdinalIgnoreCase;
        // Glob rules stay in the handoff for the production matcher; the kernel
        // accepts only concrete, root-scoped prefixes in its path binding.
        var prefixExcludes = configuredExcludes
            .Where(value => value.IndexOfAny(new[] { '*', '?' }) < 0)
            .Select(LogicalPath.NormalizeRelative)
            .Where(exclude => logicalRoots.Any(root =>
                string.Equals(exclude, root, comparison) ||
                exclude.StartsWith(root + "/", comparison)))
            .ToArray();
        return new SourceEpochBindingInput(
            logicalRoots,
            prefixExcludes,
            pathComparison,
            ExpectedClassificationPolicyIdentity,
            executionProfileIdentity,
            scopeSha256);
    }

    private static string ComputeExecutionProfileIdentity(
        ProductionExecutionProfileSnapshot executionProfile)
    {
        ArgumentNullException.ThrowIfNull(executionProfile);
        executionProfile.Validate();
        return string.Join(
            ':',
            executionProfile.ProfileId,
            executionProfile.ProfileVersion.ToString(
                System.Globalization.CultureInfo.InvariantCulture),
            executionProfile.ActivationEpoch.ToString(
                System.Globalization.CultureInfo.InvariantCulture),
            executionProfile.ConfigurationSha256);
    }

    private static string ComputeScopeSha256(
        string projectIdentity,
        string configurationSha256,
        IReadOnlyList<IndexWorkerSourceRoot> sourceRoots,
        IReadOnlyList<string> excludes,
        SourceEpochPathComparison pathComparison,
        string classificationPolicyIdentity,
        string executionProfileIdentity,
        string? coveragePolicyIdentity)
    {
        var lines = new List<string>
        {
            "source-epoch-worker-scope-v1",
            projectIdentity,
            configurationSha256,
            pathComparison.ToString(),
            classificationPolicyIdentity,
            executionProfileIdentity
        };
        if (coveragePolicyIdentity != null)
        {
            lines.Add(coveragePolicyIdentity);
        }
        foreach (var root in sourceRoots)
        {
            var physical = Path.GetFullPath(root.PhysicalRoot).TrimEnd('\\', '/');
            if (OperatingSystem.IsWindows())
            {
                physical = physical.ToLowerInvariant();
            }

            lines.Add(string.Join(
                '=',
                "root",
                root.LogicalRoot,
                physical.Replace('\\', '/'),
                root.Kind,
                root.ResolutionToken,
                root.SyntheticFixture ? "synthetic" : "production"));
        }

        lines.AddRange(excludes.Select(value => "exclude=" + value));
        return HashLines(lines);
    }

    private static string HashLines(IEnumerable<string> lines)
    {
        var bytes = Encoding.UTF8.GetBytes(string.Join('\n', lines) + "\n");
        return Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();
    }

    private static ProjectServiceContractException Invalid(
        string message,
        Exception? inner = null)
    {
        return new ProjectServiceContractException(
            "source_epoch_fast_handoff_invalid",
            message,
            inner);
    }
}

internal sealed record SourceEpochWorkerReceipt(
    [property: JsonRequired] string Schema,
    [property: JsonRequired] string HandoffSha256,
    [property: JsonRequired] string JobId,
    [property: JsonRequired] string WorkerLaunchId,
    [property: JsonRequired] string Generation,
    [property: JsonRequired] string BindingIdentity,
    [property: JsonRequired] string ProofSchema,
    [property: JsonRequired] string ProofSha256,
    [property: JsonRequired] string FinalInventoryIdentity,
    [property: JsonRequired] string Outcome,
    [property: JsonRequired] string Reason,
    [property: JsonRequired] int RoundCount,
    [property: JsonRequired] int InventoryCaptureCount,
    [property: JsonRequired] long ObservedWatcherEventCount,
    [property: JsonRequired] long CoalescedWatcherPathCount,
    [property: JsonRequired] long DirtyPathCount,
    [property: JsonRequired] int RouteDispatchCount,
    [property: JsonRequired] long QuietWaitMicroseconds,
    [property: JsonRequired] long SourceInventoryContentBytesRead,
    [property: JsonRequired] long MetaInventoryContentBytesRead,
    [property: JsonRequired] string CandidateStatus,
    [property: JsonRequired] string CandidateLogicalContentSha256,
    [property: JsonRequired] string CandidateDatabaseSha256,
    [property: JsonRequired] long CandidateDatabaseBytes,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    string? CoveragePolicyIdentity = null)
{
    public const string ExpectedSchema = "resdb-source-epoch-worker-receipt-v1";
    public const string ScopedSchema = "resdb-source-epoch-worker-receipt-v2";

    public static SourceEpochWorkerReceipt Create(
        SourceEpochWorkerFastHandoff handoff,
        string handoffSha256,
        SourceEpochResult epoch,
        Aggregator.AggregatorRunResult candidate)
    {
        ArgumentNullException.ThrowIfNull(epoch);
        ArgumentNullException.ThrowIfNull(candidate);
        var proof = epoch.Proof ?? throw Invalid(
            "A Source Epoch Worker receipt requires a convergence proof.");
        var receipt = new SourceEpochWorkerReceipt(
            handoff.CoveragePolicyIdentity == null ? ExpectedSchema : ScopedSchema,
            handoffSha256,
            handoff.JobId,
            handoff.WorkerLaunchId,
            handoff.Generation,
            handoff.BindingIdentity,
            proof.Schema,
            proof.ProofSha256,
            proof.FinalInventoryIdentity,
            epoch.Outcome,
            epoch.Reason,
            epoch.RoundCount,
            epoch.InventoryCaptureCount,
            epoch.ObservedWatcherEventCount,
            epoch.CoalescedWatcherPathCount,
            epoch.DirtyPathCounts.Sum(value => (long)value),
            epoch.RouteDispatchCount,
            epoch.QuietWaitMicroseconds,
            epoch.SourceInventoryContentBytesRead,
            epoch.MetaInventoryContentBytesRead,
            candidate.Database.CandidateStatus,
            candidate.Database.LogicalContentSha256,
            IndexWorkerProtocol.ComputeSha256(candidate.DatabasePath),
            new FileInfo(candidate.DatabasePath).Length,
            handoff.CoveragePolicyIdentity);
        receipt.Validate(handoff, handoffSha256);
        return receipt;
    }

    public SourceEpochConvergenceProof Validate(
        SourceEpochWorkerFastHandoff handoff,
        string expectedHandoffSha256)
    {
        ArgumentNullException.ThrowIfNull(handoff);
        ExternalControlProtocol.RequireSha256(HandoffSha256, "epoch_receipt.handoff_sha256");
        ExternalControlProtocol.RequireSha256(ProofSha256, "epoch_receipt.proof_sha256");
        ExternalControlProtocol.RequireSha256(
            FinalInventoryIdentity,
            "epoch_receipt.final_inventory_identity");
        ExternalControlProtocol.RequireSha256(
            CandidateLogicalContentSha256,
            "epoch_receipt.candidate_logical_content_sha256");
        ExternalControlProtocol.RequireSha256(
            CandidateDatabaseSha256,
            "epoch_receipt.candidate_database_sha256");
        if (Schema != (handoff.CoveragePolicyIdentity == null ? ExpectedSchema : ScopedSchema) ||
            CoveragePolicyIdentity != handoff.CoveragePolicyIdentity ||
            HandoffSha256 != expectedHandoffSha256 ||
            JobId != handoff.JobId || WorkerLaunchId != handoff.WorkerLaunchId ||
            Generation != handoff.Generation || BindingIdentity != handoff.BindingIdentity ||
            ProofSchema != SourceEpochKernel.ProofSchema ||
            Outcome != SourceEpochOutcome.Converged ||
            !string.Equals(Reason, string.Empty, StringComparison.Ordinal) ||
            RoundCount is < 1 or > 3 || InventoryCaptureCount < 2 ||
            ObservedWatcherEventCount < 0 || CoalescedWatcherPathCount < 0 ||
            DirtyPathCount < 0 || RouteDispatchCount < 0 || QuietWaitMicroseconds < 0 ||
            SourceInventoryContentBytesRead != 0 || MetaInventoryContentBytesRead != 0 ||
            CandidateStatus is not ("valid_complete" or "valid_degraded") ||
            handoff.RequireCompleteCandidate && CandidateStatus != "valid_complete" ||
            CandidateDatabaseBytes <= 0)
        {
            throw Invalid("Source Epoch Worker receipt does not match its frozen job evidence.");
        }

        var binding = handoff.ValidateBindingOnly();
        var proof = new SourceEpochConvergenceProof(
            ProofSchema,
            BindingIdentity,
            FinalInventoryIdentity,
            RoundCount,
            ProofSha256);
        SourceEpochKernel.ValidateProofForIntegration(binding, proof);
        return proof;
    }

    private static ProjectServiceContractException Invalid(string message)
    {
        return new ProjectServiceContractException(
            "source_epoch_worker_receipt_invalid",
            message);
    }
}

internal static class SourceEpochWorkerFastHandoffExtensions
{
    public static SourceEpochFrozenBinding ValidateBindingOnly(
        this SourceEpochWorkerFastHandoff handoff)
    {
        ArgumentNullException.ThrowIfNull(handoff);
        var binding = SourceEpochKernel.FreezeBindingForIntegration(handoff.CreateBindingInput());
        if (!string.Equals(binding.Identity, handoff.BindingIdentity, StringComparison.Ordinal))
        {
            throw new ProjectServiceContractException(
                "source_epoch_fast_handoff_invalid",
                "Fast Worker binding identity changed.");
        }

        return binding;
    }
}

internal sealed class SourceEpochWorkerPaths
{
    private const string CandidateMarkerName = ".resdb-source-epoch-worker-staging-v1";

    public SourceEpochWorkerPaths(ProjectServicePaths paths, string jobId)
    {
        ArgumentNullException.ThrowIfNull(paths);
        if (!IndexWorkerProtocol.IsJobId(jobId))
        {
            throw new ArgumentException("Invalid Source Epoch Worker job ID.", nameof(jobId));
        }

        var controlRoot = Path.Combine(paths.RunRoot, "worker", "fast-control");
        HandoffPath = Path.Combine(controlRoot, jobId + ".fast-handoff.json");
        ReceiptPath = Path.Combine(controlRoot, jobId + ".source-epoch-receipt.json");
        ResultPath = Path.Combine(controlRoot, jobId + ".fast-result.json");
        CandidateRoot = Path.Combine(paths.RunRoot, "worker", "fast-staging", jobId);
        CandidateMarkerPath = Path.Combine(CandidateRoot, CandidateMarkerName);
        ManifestRoot = Path.Combine(CandidateRoot, "manifest");
        CandidateDatabasePath = Path.Combine(CandidateRoot, "candidate", "resdb.sqlite");
        foreach (var path in new[]
        {
            controlRoot,
            HandoffPath,
            ReceiptPath,
            ResultPath,
            CandidateRoot,
            CandidateMarkerPath,
            ManifestRoot,
            CandidateDatabasePath
        })
        {
            paths.AssertOwned(path);
        }
    }

    public string HandoffPath { get; }

    public string ReceiptPath { get; }

    public string ResultPath { get; }

    public string CandidateRoot { get; }

    public string CandidateMarkerPath { get; }

    public static string CandidateMarkerContent => CandidateMarkerName + "\n";

    public string ManifestRoot { get; }

    public string CandidateDatabasePath { get; }
}

internal static partial class IndexWorkerProtocol
{
    public static void WriteFastHandoff(
        ProjectServicePaths paths,
        string path,
        SourceEpochWorkerFastHandoff handoff)
    {
        handoff.Validate(paths);
        WriteCanonical(paths, path, handoff);
    }

    public static (SourceEpochWorkerFastHandoff Handoff, string Sha256) ReadFastHandoff(
        ProjectServicePaths paths,
        string path)
    {
        var handoff = ReadCanonical<SourceEpochWorkerFastHandoff>(
            paths,
            path,
            "Source Epoch Worker Fast handoff",
            out var sha256);
        handoff.Validate(paths);
        return (handoff, sha256);
    }

    public static void WriteSourceEpochWorkerReceipt(
        ProjectServicePaths paths,
        string path,
        SourceEpochWorkerReceipt receipt,
        SourceEpochWorkerFastHandoff handoff,
        string handoffSha256)
    {
        receipt.Validate(handoff, handoffSha256);
        WriteCanonical(paths, path, receipt);
    }

    public static (SourceEpochWorkerReceipt Receipt, string Sha256)
        ReadSourceEpochWorkerReceipt(
            ProjectServicePaths paths,
            string path,
            SourceEpochWorkerFastHandoff handoff,
            string handoffSha256)
    {
        var receipt = ReadCanonical<SourceEpochWorkerReceipt>(
            paths,
            path,
            "Source Epoch Worker receipt",
            out var sha256);
        receipt.Validate(handoff, handoffSha256);
        return (receipt, sha256);
    }
}

internal enum SourceEpochWorkerCandidateState
{
    Provisional,
    Completed,
    Aborted
}

internal interface ISourceEpochWorkerSession : IAsyncDisposable
{
    ISourceEpochBindingProbe BindingProbe { get; }

    ISourceEpochInventory Inventory { get; }

    ISourceEpochWatcherObservation Watcher { get; }

    ISourceEpochRouteExecutor Routes { get; }

    ISourceEpochScheduler Scheduler { get; }

    SourceEpochWorkerCandidateState CandidateState { get; }

    ValueTask<Aggregator.AggregatorRunResult> CompleteCandidateAsync(
        SourceEpochConvergenceProof proof,
        CancellationToken cancellationToken);

    void AbortCandidate();

    void MarkPublicationCommitted();
}

internal interface ISourceEpochWorkerSessionFactory
{
    ValueTask<ISourceEpochWorkerSession> CreateAsync(
        ProjectServicePaths paths,
        SourceEpochWorkerPaths workerPaths,
        SourceEpochWorkerFastHandoff handoff,
        string handoffSha256,
        CancellationToken cancellationToken);
}

internal interface ISourceEpochWorkerPublicationObserver
{
    void BeforePublish(string receiptPath, string receiptSha256);

    void AfterCommit(Aggregator.PublishedGeneration published);
}

internal sealed class NullSourceEpochWorkerPublicationObserver :
    ISourceEpochWorkerPublicationObserver
{
    public static NullSourceEpochWorkerPublicationObserver Instance { get; } = new();

    public void BeforePublish(string receiptPath, string receiptSha256)
    {
        _ = receiptPath;
        _ = receiptSha256;
    }

    public void AfterCommit(Aggregator.PublishedGeneration published)
    {
        _ = published;
    }
}

internal sealed record SourceEpochWorkerGateResult(
    string Outcome,
    string Reason,
    bool Published,
    bool Recovered,
    string JobId,
    string Generation,
    string? ActiveGenerationBefore,
    string? ActiveGenerationAfter,
    string? ReceiptSha256,
    SourceEpochResult? Epoch,
    Aggregator.PublishedGeneration? Publication,
    SourceEpochWorkerCleanupEvidence? Cleanup = null);

internal sealed record SourceEpochWorkerCleanupEvidence(
    bool SessionDisposeAttempted,
    bool SessionDisposeCompleted,
    bool CandidateOwnershipChecked,
    bool CandidateOwnershipVerified,
    bool CandidateDeleteAttempted,
    bool CandidateDeleteCompleted,
    string? SessionDisposeFailureCode,
    string? CandidateCleanupFailureCode);

internal sealed record SourceEpochWorkerPublicationAdmission(
    string HandoffPath,
    string HandoffSha256,
    string ReceiptPath,
    string ReceiptSha256,
    SourceEpochWorkerFastHandoff Handoff,
    SourceEpochWorkerReceipt Receipt,
    SourceEpochConvergenceProof Proof,
    SourceEpochFrozenBinding Binding,
    ISourceEpochBindingProbe BindingProbe,
    Aggregator.AggregatorRunResult Candidate,
    Aggregator.PublishedGeneration? ActiveBefore);

internal sealed class SourceEpochWorkerPublicationGate
{
    private readonly ProjectServicePaths paths;
    private readonly Aggregator.ImmutableGenerationPublisher publisher;

    public SourceEpochWorkerPublicationGate(
        ProjectServicePaths paths,
        Aggregator.ImmutableGenerationPublisher publisher)
    {
        this.paths = paths ?? throw new ArgumentNullException(nameof(paths));
        this.publisher = publisher ?? throw new ArgumentNullException(nameof(publisher));
    }

    public Aggregator.PublishedGeneration? ReadActive() => publisher.ReadActive();

    public Aggregator.PublishedGeneration Publish(
        SourceEpochWorkerPublicationAdmission admission,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(admission);
        cancellationToken.ThrowIfCancellationRequested();
        var reloadedHandoff = IndexWorkerProtocol.ReadFastHandoff(
            paths,
            admission.HandoffPath);
        if (!string.Equals(
                reloadedHandoff.Sha256,
                admission.HandoffSha256,
                StringComparison.Ordinal))
        {
            throw Invalid("Fast Worker handoff changed before publication.");
        }

        var reloadedReceipt = IndexWorkerProtocol.ReadSourceEpochWorkerReceipt(
            paths,
            admission.ReceiptPath,
            reloadedHandoff.Handoff,
            reloadedHandoff.Sha256);
        if (!string.Equals(
                reloadedReceipt.Sha256,
                admission.ReceiptSha256,
                StringComparison.Ordinal))
        {
            throw Invalid("Source Epoch Worker receipt changed before publication.");
        }

        var currentBinding = SourceEpochKernel.FreezeBindingForIntegration(
            admission.BindingProbe.Capture());
        SourceEpochKernel.ValidateProofForIntegration(admission.Binding, admission.Proof);
        if (!string.Equals(currentBinding.Identity, admission.Binding.Identity, StringComparison.Ordinal) ||
            !string.Equals(admission.Receipt.ProofSha256, admission.Proof.ProofSha256, StringComparison.Ordinal) ||
            !string.Equals(
                admission.Receipt.FinalInventoryIdentity,
                admission.Proof.FinalInventoryIdentity,
                StringComparison.Ordinal) ||
            !string.Equals(
                admission.Receipt.CandidateStatus,
                admission.Candidate.Database.CandidateStatus,
                StringComparison.Ordinal) ||
            !string.Equals(
                admission.Receipt.CandidateLogicalContentSha256,
                admission.Candidate.Database.LogicalContentSha256,
                StringComparison.Ordinal) ||
            !string.Equals(
                admission.Receipt.CandidateDatabaseSha256,
                IndexWorkerProtocol.ComputeSha256(admission.Candidate.DatabasePath),
                StringComparison.Ordinal) ||
            admission.Receipt.CoveragePolicyIdentity !=
                admission.Handoff.CoveragePolicyIdentity ||
            admission.Candidate.Database.CoverageSchema !=
                (admission.Handoff.CoveragePolicyIdentity == null
                    ? Aggregator.AggregatorDatabase.CoverageSchema
                    : Aggregator.AggregatorDatabase.ScopedCoverageSchema) ||
            admission.Receipt.CandidateDatabaseBytes !=
                new FileInfo(admission.Candidate.DatabasePath).Length)
        {
            throw Invalid("Fast Worker publication evidence no longer matches the candidate.");
        }

        var active = publisher.ReadActive();
        if (!SameGeneration(active, admission.ActiveBefore))
        {
            throw Invalid("Active generation changed before Fast Worker publication.");
        }

        cancellationToken.ThrowIfCancellationRequested();
        return publisher.Publish(
            admission.Candidate,
            admission.Handoff.Generation,
            cancellationToken);
    }

    public (Aggregator.PublishedGeneration Published, string ReceiptSha256) Recover(
        string handoffPath,
        string handoffSha256,
        SourceEpochWorkerFastHandoff handoff,
        string receiptPath)
    {
        var reloadedHandoff = IndexWorkerProtocol.ReadFastHandoff(paths, handoffPath);
        if (!string.Equals(reloadedHandoff.Sha256, handoffSha256, StringComparison.Ordinal))
        {
            throw Invalid("Fast Worker recovery handoff changed.");
        }

        var evidence = IndexWorkerProtocol.ReadSourceEpochWorkerReceipt(
            paths,
            receiptPath,
            handoff,
            handoffSha256);
        var active = publisher.ReadActive();
        if (active == null || active.Generation != handoff.Generation ||
            active.CoverageSchema != (handoff.CoveragePolicyIdentity == null
                ? Aggregator.AggregatorDatabase.CoverageSchema
                : Aggregator.AggregatorDatabase.ScopedCoverageSchema) ||
            active.CandidateStatus != evidence.Receipt.CandidateStatus ||
            active.LogicalContentSha256 != evidence.Receipt.CandidateLogicalContentSha256 ||
            active.DatabaseSha256 != evidence.Receipt.CandidateDatabaseSha256 ||
            active.DatabaseBytes != evidence.Receipt.CandidateDatabaseBytes)
        {
            throw Invalid("Fast Worker recovery evidence does not close over the active generation.");
        }

        return (active, evidence.Sha256);
    }

    private static bool SameGeneration(
        Aggregator.PublishedGeneration? left,
        Aggregator.PublishedGeneration? right)
    {
        return left?.Generation == right?.Generation &&
            left?.LogicalContentSha256 == right?.LogicalContentSha256;
    }

    private static ProjectServiceContractException Invalid(string message)
    {
        return new ProjectServiceContractException(
            "source_epoch_publication_gate_invalid",
            message);
    }
}

internal sealed class SourceEpochWorkerGate
{
    private readonly ProjectServicePaths paths;
    private readonly ISourceEpochWorkerSessionFactory sessions;
    private readonly SourceEpochWorkerPublicationGate publication;
    private readonly ISourceEpochWorkerPublicationObserver observer;
    private readonly ISourceEpochWorkerCandidateStorage candidateStorage;

    public SourceEpochWorkerGate(
        ProjectServicePaths paths,
        ISourceEpochWorkerSessionFactory sessions,
        Aggregator.ImmutableGenerationPublisher publisher,
        ISourceEpochWorkerPublicationObserver? observer = null,
        ISourceEpochWorkerCandidateStorage? candidateStorage = null)
    {
        this.paths = paths ?? throw new ArgumentNullException(nameof(paths));
        this.sessions = sessions ?? throw new ArgumentNullException(nameof(sessions));
        publication = new SourceEpochWorkerPublicationGate(paths, publisher);
        this.observer = observer ?? NullSourceEpochWorkerPublicationObserver.Instance;
        this.candidateStorage = candidateStorage ?? new SourceEpochWorkerCandidateStorage();
    }

    public async Task<SourceEpochWorkerGateResult> RunAsync(
        string handoffPath,
        CancellationToken cancellationToken = default)
    {
        return await RunBoundAsync(
            handoffPath,
            expectedHandoffSha256: null,
            cancellationToken).ConfigureAwait(false);
    }

    internal async Task<SourceEpochWorkerGateResult> RunBoundAsync(
        string handoffPath,
        string? expectedHandoffSha256,
        CancellationToken cancellationToken = default)
    {
        var handoffEvidence = IndexWorkerProtocol.ReadFastHandoff(paths, handoffPath);
        if (expectedHandoffSha256 != null)
        {
            ExternalControlProtocol.RequireSha256(
                expectedHandoffSha256,
                "fast_handoff.expected_sha256");
            if (!string.Equals(
                    handoffEvidence.Sha256,
                    expectedHandoffSha256,
                    StringComparison.Ordinal))
            {
                throw new ProjectServiceContractException(
                    "source_epoch_fast_handoff_changed",
                    "Fast Worker handoff changed after coordinator admission.");
            }
        }

        var handoff = handoffEvidence.Handoff;
        var workerPaths = new SourceEpochWorkerPaths(paths, handoff.JobId);
        if (!string.Equals(
                Path.GetFullPath(handoffPath),
                Path.GetFullPath(workerPaths.HandoffPath),
                StringComparison.OrdinalIgnoreCase))
        {
            throw new ProjectServiceContractException(
                "source_epoch_fast_handoff_path_mismatch",
                "Fast Worker handoff is not at its canonical per-job path.");
        }

        var activeBefore = publication.ReadActive();
        if (File.Exists(workerPaths.ReceiptPath))
        {
            var recovered = publication.Recover(
                handoffPath,
                handoffEvidence.Sha256,
                handoff,
                workerPaths.ReceiptPath);
            CleanupRecoveredCandidate(workerPaths);
            return new SourceEpochWorkerGateResult(
                SourceEpochOutcome.Converged,
                SourceEpochReason.None,
                Published: true,
                Recovered: true,
                handoff.JobId,
                handoff.Generation,
                activeBefore?.Generation,
                recovered.Published.Generation,
                recovered.ReceiptSha256,
                Epoch: null,
                recovered.Published);
        }

        if (activeBefore?.Generation == handoff.Generation)
        {
            CleanupRecoveredCandidate(workerPaths);
            throw new ProjectServiceContractException(
                "source_epoch_worker_receipt_missing",
                "An active Fast generation has no matching Source Epoch Worker receipt.");
        }

        ISourceEpochWorkerSession? session = null;
        SourceEpochResult? epoch = null;
        SourceEpochWorkerGateResult? terminal = null;
        Exception? pendingException = null;
        var publicationCommitted = false;
        var sessionDisposeAttempted = false;
        var sessionDisposeCompleted = false;
        var candidateOwnershipChecked = false;
        var candidateOwnershipVerified = false;
        var candidateDeleteAttempted = false;
        var candidateDeleteCompleted = false;
        string? sessionDisposeFailureCode = null;
        string? candidateCleanupFailureCode = null;
        try
        {
            cancellationToken.ThrowIfCancellationRequested();
            candidateStorage.Prepare(paths, workerPaths);
            session = await sessions.CreateAsync(
                paths,
                workerPaths,
                handoff,
                handoffEvidence.Sha256,
                cancellationToken).ConfigureAwait(false);
            if (session.CandidateState != SourceEpochWorkerCandidateState.Provisional)
            {
                throw new ProjectServiceContractException(
                    "source_epoch_candidate_not_provisional",
                    "Fast Worker candidate must start provisional.");
            }

            var binding = handoff.Validate(paths);
            epoch = await new SourceEpochKernel(
                session.BindingProbe,
                session.Inventory,
                session.Watcher,
                session.Routes,
                session.Scheduler,
                new SourceEpochOptions(
                    TimeSpan.FromMilliseconds(handoff.QuietWindowMilliseconds),
                    TimeSpan.FromMilliseconds(handoff.RoundDeadlineMilliseconds)))
                .RunAsync(cancellationToken).ConfigureAwait(false);
            if (epoch.Outcome != SourceEpochOutcome.Converged || epoch.Proof == null)
            {
                terminal = Failed(epoch, handoff, activeBefore);
            }
            else
            {
                if (epoch.SourceInventoryContentBytesRead != 0 ||
                    epoch.MetaInventoryContentBytesRead != 0)
                {
                    throw new ProjectServiceContractException(
                        "source_epoch_inventory_content_read",
                        "Fast Worker Inventory read source or meta content.");
                }

                SourceEpochKernel.ValidateProofForIntegration(binding, epoch.Proof);
                cancellationToken.ThrowIfCancellationRequested();
                var candidate = await session.CompleteCandidateAsync(
                    epoch.Proof,
                    cancellationToken).ConfigureAwait(false);
                if (session.CandidateState != SourceEpochWorkerCandidateState.Completed ||
                    candidate.Database.CandidateStatus is not (
                        "valid_complete" or "valid_degraded") ||
                    handoff.RequireCompleteCandidate &&
                        candidate.Database.CandidateStatus != "valid_complete")
                {
                    throw new ProjectServiceContractException(
                        "source_epoch_candidate_invalid",
                        "Fast Worker candidate did not complete under its publication policy.");
                }

                sessionDisposeAttempted = true;
                try
                {
                    await session.DisposeAsync().ConfigureAwait(false);
                    sessionDisposeCompleted = true;
                }
                catch (Exception exception)
                {
                    sessionDisposeFailureCode = CleanupFailureCode(
                        exception,
                        "source_epoch_worker_dispose_failed");
                    terminal = Blocked(
                        handoff,
                        activeBefore,
                        epoch,
                        "source_epoch_worker_termination_unproven");
                }

                if (terminal == null)
                {
                    candidateOwnershipChecked = true;
                    try
                    {
                        candidateStorage.VerifyOwnership(paths, workerPaths);
                        candidateOwnershipVerified = true;
                    }
                    catch (Exception exception)
                    {
                        candidateCleanupFailureCode = CleanupFailureCode(
                            exception,
                            "source_epoch_candidate_ownership_unproven");
                        terminal = Blocked(
                            handoff,
                            activeBefore,
                            epoch,
                            "source_epoch_candidate_ownership_unproven");
                    }
                }

                if (terminal == null)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    var receipt = SourceEpochWorkerReceipt.Create(
                        handoff,
                        handoffEvidence.Sha256,
                        epoch,
                        candidate);
                    IndexWorkerProtocol.WriteSourceEpochWorkerReceipt(
                        paths,
                        workerPaths.ReceiptPath,
                        receipt,
                        handoff,
                        handoffEvidence.Sha256);
                    var receiptEvidence = IndexWorkerProtocol.ReadSourceEpochWorkerReceipt(
                        paths,
                        workerPaths.ReceiptPath,
                        handoff,
                        handoffEvidence.Sha256);
                    if (receiptEvidence.Receipt != receipt)
                    {
                        throw new ProjectServiceContractException(
                            "source_epoch_worker_receipt_replaced",
                            "Source Epoch Worker receipt changed before its first stable read.");
                    }

                    observer.BeforePublish(workerPaths.ReceiptPath, receiptEvidence.Sha256);
                    cancellationToken.ThrowIfCancellationRequested();
                    var published = publication.Publish(
                        new SourceEpochWorkerPublicationAdmission(
                            handoffPath,
                            handoffEvidence.Sha256,
                            workerPaths.ReceiptPath,
                            receiptEvidence.Sha256,
                            handoff,
                            receiptEvidence.Receipt,
                            epoch.Proof,
                            binding,
                            session.BindingProbe,
                            candidate,
                            activeBefore),
                        cancellationToken);
                    publicationCommitted = true;
                    session.MarkPublicationCommitted();
                    observer.AfterCommit(published);
                    terminal = new SourceEpochWorkerGateResult(
                        epoch.Outcome,
                        epoch.Reason,
                        Published: true,
                        Recovered: false,
                        handoff.JobId,
                        handoff.Generation,
                        activeBefore?.Generation,
                        published.Generation,
                        receiptEvidence.Sha256,
                        epoch,
                        published);
                }
            }
        }
        catch (OperationCanceledException) when (
            !publicationCommitted && cancellationToken.IsCancellationRequested)
        {
            terminal = new SourceEpochWorkerGateResult(
                SourceEpochOutcome.Cancelled,
                SourceEpochReason.Cancelled,
                Published: false,
                Recovered: false,
                handoff.JobId,
                handoff.Generation,
                activeBefore?.Generation,
                publication.ReadActive()?.Generation,
                ReceiptSha256: null,
                epoch,
                Publication: null);
        }
        catch (Exception exception) when (
            !publicationCommitted && IsExpectedFailure(exception))
        {
            terminal = new SourceEpochWorkerGateResult(
                SourceEpochOutcome.Failed,
                FailureCode(exception),
                Published: false,
                Recovered: false,
                handoff.JobId,
                handoff.Generation,
                activeBefore?.Generation,
                publication.ReadActive()?.Generation,
                ReceiptSha256: null,
                epoch,
                Publication: null);
        }
        catch (Exception exception)
        {
            pendingException = exception;
        }
        finally
        {
            if (!publicationCommitted && session != null)
            {
                session.AbortCandidate();
            }

            if (!sessionDisposeAttempted && session != null)
            {
                sessionDisposeAttempted = true;
                try
                {
                    await session.DisposeAsync().ConfigureAwait(false);
                    sessionDisposeCompleted = true;
                }
                catch (Exception exception)
                {
                    sessionDisposeFailureCode = CleanupFailureCode(
                        exception,
                        "source_epoch_worker_dispose_failed");
                }
            }

            if (Directory.Exists(workerPaths.CandidateRoot))
            {
                if (!candidateOwnershipChecked)
                {
                    candidateOwnershipChecked = true;
                    try
                    {
                        candidateStorage.VerifyOwnership(paths, workerPaths);
                        candidateOwnershipVerified = true;
                    }
                    catch (Exception exception)
                    {
                        candidateCleanupFailureCode ??= CleanupFailureCode(
                            exception,
                            "source_epoch_candidate_ownership_unproven");
                    }
                }

                if (candidateOwnershipVerified)
                {
                    candidateDeleteAttempted = true;
                    try
                    {
                        candidateStorage.DeleteOwned(paths, workerPaths);
                        candidateDeleteCompleted = true;
                    }
                    catch (Exception exception)
                    {
                        candidateCleanupFailureCode ??= CleanupFailureCode(
                            exception,
                            "source_epoch_candidate_cleanup_failed");
                    }
                }
            }
        }

        if (pendingException != null)
        {
            ExceptionDispatchInfo.Capture(pendingException).Throw();
        }

        terminal ??= new SourceEpochWorkerGateResult(
            SourceEpochOutcome.Failed,
            "source_epoch_worker_terminal_missing",
            Published: false,
            Recovered: false,
            handoff.JobId,
            handoff.Generation,
            activeBefore?.Generation,
            publication.ReadActive()?.Generation,
            ReceiptSha256: null,
            epoch,
            Publication: null);
        return terminal with
        {
            Cleanup = new SourceEpochWorkerCleanupEvidence(
                sessionDisposeAttempted,
                sessionDisposeCompleted,
                candidateOwnershipChecked,
                candidateOwnershipVerified,
                candidateDeleteAttempted,
                candidateDeleteCompleted,
                sessionDisposeFailureCode,
                candidateCleanupFailureCode)
        };
    }

    private static SourceEpochWorkerGateResult Failed(
        SourceEpochResult epoch,
        SourceEpochWorkerFastHandoff handoff,
        Aggregator.PublishedGeneration? activeBefore)
    {
        return new SourceEpochWorkerGateResult(
            epoch.Outcome,
            epoch.Reason,
            Published: false,
            Recovered: false,
            handoff.JobId,
            handoff.Generation,
            activeBefore?.Generation,
            activeBefore?.Generation,
            ReceiptSha256: null,
            epoch,
            Publication: null);
    }

    private static SourceEpochWorkerGateResult Blocked(
        SourceEpochWorkerFastHandoff handoff,
        Aggregator.PublishedGeneration? activeBefore,
        SourceEpochResult epoch,
        string reason)
    {
        return new SourceEpochWorkerGateResult(
            SourceEpochOutcome.Blocked,
            reason,
            Published: false,
            Recovered: false,
            handoff.JobId,
            handoff.Generation,
            activeBefore?.Generation,
            activeBefore?.Generation,
            ReceiptSha256: null,
            epoch with
            {
                Outcome = SourceEpochOutcome.Blocked,
                Reason = reason,
                Proof = null
            },
            Publication: null);
    }

    private void CleanupRecoveredCandidate(SourceEpochWorkerPaths workerPaths)
    {
        if (!Directory.Exists(workerPaths.CandidateRoot))
        {
            return;
        }

        candidateStorage.VerifyOwnership(paths, workerPaths);
        candidateStorage.DeleteOwned(paths, workerPaths);
    }

    private static string CleanupFailureCode(Exception exception, string fallback)
    {
        return exception switch
        {
            ProjectServiceContractException value => value.Code,
            IndexWorkerContractException value => value.Code,
            Aggregator.AggregatorContractException value => value.Code,
            _ => fallback
        };
    }

    private static bool IsExpectedFailure(Exception exception)
    {
        return exception is ProjectServiceContractException or IndexWorkerContractException or
            SourceEpochKernelException or
            Aggregator.AggregatorContractException or Aggregator.PublicationContractException or
            IOException or InvalidDataException;
    }

    private static string FailureCode(Exception exception)
    {
        return exception switch
        {
            ProjectServiceContractException value => value.Code,
            IndexWorkerContractException value => value.Code,
            SourceEpochKernelException value => value.Reason,
            Aggregator.AggregatorContractException value => value.Code,
            Aggregator.PublicationContractException value => value.Code,
            _ => "source_epoch_worker_failure"
        };
    }
}
