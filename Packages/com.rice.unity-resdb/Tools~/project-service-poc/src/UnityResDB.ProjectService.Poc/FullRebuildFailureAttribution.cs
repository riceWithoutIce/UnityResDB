using System.Runtime.CompilerServices;
using Aggregator = Rice.UnityResDB.FactAggregator;

namespace Rice.UnityResDB.ProjectService;

internal sealed record FullRebuildFailureDetail(
    string Code,
    string Classification,
    string ExceptionType,
    string Stage,
    string Summary,
    string? Route = null,
    string? LogicalPath = null);

internal sealed record FullRebuildFailureAttribution(
    string Schema,
    FullRebuildFailureDetail? Initiating,
    IReadOnlyList<FullRebuildFailureDetail> Secondary,
    string? SourceIdentity,
    string? AttemptIdentity)
{
    public const string ExpectedSchema = "full_rebuild_failure_attribution_v1";
    public const int MaximumSecondary = 8;

    public void Validate()
    {
        if (Schema != ExpectedSchema || Secondary == null ||
            Secondary.Count > MaximumSecondary || Initiating == null && Secondary.Count == 0 ||
            SourceIdentity != null && !FullRebuildFailureDiagnostics.IsToken(SourceIdentity, 128) ||
            AttemptIdentity != null && !FullRebuildFailureDiagnostics.IsToken(AttemptIdentity, 128))
            throw Invalid();
        foreach (var detail in Secondary.Prepend(Initiating).OfType<FullRebuildFailureDetail>())
        {
            if (!FullRebuildFailureDiagnostics.IsToken(detail.Code, 128) ||
                !FullRebuildFailureDiagnostics.IsExceptionType(detail.ExceptionType) ||
                !FastFullRebuildStageNames.IsKnown(detail.Stage) ||
                FullRebuildFailureDiagnostics.SummaryFor(detail.Classification) == null ||
                detail.Summary != FullRebuildFailureDiagnostics.SummaryFor(detail.Classification) ||
                detail.Route != null && !FullRebuildFailureDiagnostics.IsRoute(detail.Route) ||
                detail.LogicalPath != null &&
                    detail.LogicalPath != FullRebuildFailureDiagnostics.SafeLogicalPath(detail.LogicalPath))
                throw Invalid();
        }
    }

    private static ProjectServiceContractException Invalid() => new(
        "full_rebuild_failure_attribution_invalid", "Full Rebuild failure evidence is invalid.");
}

/// <summary>Diagnostic-only context attached to the exact thrown exception, never a last-path cursor.</summary>
internal static class FullRebuildFailureDiagnostics
{
    private static readonly ConditionalWeakTable<Exception, FullRebuildFailureDetail> Context = new();

    public static void Attach(Exception exception, string stage, string? route = null,
        string? logicalPath = null)
    {
        Context.GetValue(exception, value => Capture(value, CodeFor(value), stage, route, logicalPath));
    }

    public static FullRebuildFailureDetail Capture(Exception exception, string code, string stage,
        string? route = null, string? logicalPath = null)
    {
        // Inner chains and aggregate children are deliberately not searched for a resource path.
        // Multiple concurrent parsers may each have independent contexts.
        if (Context.TryGetValue(exception, out var attached))
            return attached with { Code = SafeCode(code) };
        var classification = exception switch
        {
            OperationCanceledException => "cancelled",
            TimeoutException => "timeout",
            OutOfMemoryException => "resource_failure",
            InvalidDataException or System.Text.DecoderFallbackException => "data_invalid",
            Aggregator.PublicationContractException or Aggregator.InjectedPublicationException =>
                "publication_failure",
            IOException or UnauthorizedAccessException => "io_failure",
            _ => ClassificationForCode(CodeFor(exception))
        };
        return Detail(code, classification, TypeFor(exception), stage, route, logicalPath);
    }

    public static FullRebuildFailureDetail FromReason(string code, string stage) =>
        Detail(code, ClassificationForCode(code), "absent", stage);

    public static FullRebuildFailureAttribution? Create(FullRebuildFailureDetail? initiating,
        IReadOnlyList<FullRebuildFailureDetail> secondary, SourceEpochWorkerFastHandoff? handoff)
    {
        if (initiating == null && secondary.Count == 0) return null;
        var value = new FullRebuildFailureAttribution(
            FullRebuildFailureAttribution.ExpectedSchema, initiating,
            secondary.Take(FullRebuildFailureAttribution.MaximumSecondary).ToArray(),
            handoff?.BindingIdentity, handoff?.JobId);
        value.Validate();
        return value;
    }

    public static string CodeFor(Exception exception) => exception switch
    {
        ProjectServiceContractException value => value.Code,
        IndexWorkerContractException value => value.Code,
        SourceEpochKernelException value => value.Reason,
        Aggregator.AggregatorContractException value => value.Code,
        Aggregator.PublicationContractException value => value.Code,
        Aggregator.InjectedPublicationException => "fast_full_rebuild_publication_injected_failure",
        _ => "fast_full_rebuild_failure"
    };

    private static string ClassificationForCode(string code) => code switch
    {
        SourceEpochReason.Cancelled or GlobalCapacityGovernor.CancelledReason => "cancelled",
        SourceEpochReason.Deadline or GlobalCapacityGovernor.TimeoutReason or
            "stop_budget_expired" or "file_timeout" => "timeout",
        GlobalCapacityGovernor.RejectedReason or GlobalCapacityGovernor.PartialAcquireFailureReason or
            "resource_input_bytes" or "resource_source_bytes" or "resource_working_set" or
            "resource_available_memory" or "resource_memory_budget_insufficient" or "resource_memory_probe" or
            "resource_available_disk" or "resource_worker_cpu" or
            "resource_candidate_database" or "capacity_lease_missing" => "resource_failure",
        SourceEpochReason.RouteFailure or "source_epoch_route_unowned" or
            "source_epoch_route_owner_drift" => "route_failure",
        "source_epoch_publication_gate_invalid" => "publication_failure",
        "fast_full_rebuild_data_invalid" or "source_epoch_candidate_invalid" or "source_epoch_initial_inventory_invalid" or
            "source_epoch_required_meta_missing" => "data_invalid",
        "fast_full_rebuild_io_failure" or "fast_full_rebuild_handoff_missing" => "io_failure",
        _ => "unclassified_failure"
    };

    private static FullRebuildFailureDetail Detail(string code, string classification,
        string type, string stage, string? route = null, string? logicalPath = null) => new(
        SafeCode(code), classification, type, stage, SummaryFor(classification)!,
        route != null && IsRoute(route) ? route : null, SafeLogicalPath(logicalPath));

    public static string? SummaryFor(string classification) => classification switch
    {
        "io_failure" => "An input or owned file operation failed.",
        "data_invalid" => "Input or candidate evidence was invalid.",
        "resource_failure" => "The operation could not obtain its required bounded resources.",
        "route_failure" => "A production route did not complete.",
        "publication_failure" => "Publication evidence or the publication operation failed.",
        "cancelled" => "The operation was cancelled.",
        "timeout" => "The operation reached its explicit deadline.",
        "unclassified_failure" => "An exception occurred; its cause is unclassified.",
        _ => null
    };

    private static string TypeFor(Exception exception) => exception switch
    {
        InsufficientMemoryException => nameof(InsufficientMemoryException),
        OutOfMemoryException => nameof(OutOfMemoryException),
        OperationCanceledException => nameof(OperationCanceledException),
        TimeoutException => nameof(TimeoutException),
        InvalidDataException => nameof(InvalidDataException),
        System.Text.DecoderFallbackException => "DecoderFallbackException",
        FileNotFoundException => nameof(FileNotFoundException),
        UnauthorizedAccessException => nameof(UnauthorizedAccessException),
        ProjectServiceContractException => nameof(ProjectServiceContractException),
        IndexWorkerContractException => nameof(IndexWorkerContractException),
        SourceEpochKernelException => nameof(SourceEpochKernelException),
        Aggregator.AggregatorContractException => "AggregatorContractException",
        Aggregator.PublicationContractException => "PublicationContractException",
        Aggregator.InjectedPublicationException => "InjectedPublicationException",
        IOException => nameof(IOException),
        _ => "unclassified_exception"
    };

    public static bool IsExceptionType(string value) => value is "absent" or
        "InsufficientMemoryException" or "OutOfMemoryException" or "OperationCanceledException" or
        "TimeoutException" or "InvalidDataException" or "DecoderFallbackException" or
        "FileNotFoundException" or "IOException" or "UnauthorizedAccessException" or
        "ProjectServiceContractException" or "IndexWorkerContractException" or
        "SourceEpochKernelException" or "AggregatorContractException" or
        "PublicationContractException" or "InjectedPublicationException" or "unclassified_exception";

    public static bool IsToken(string value, int maximum) => value.Length is > 0 &&
        value.Length <= maximum && value.All(c => char.IsAsciiLetterOrDigit(c) || c is '_' or '-' or '.');

    private static string SafeCode(string code) => IsToken(code, 128) ? code : "unclassified_failure";

    public static bool IsRoute(string route) => route is
        IndexWorkerProductionRouteOwners.IdentityOnly or IndexWorkerProductionRouteOwners.OrdinaryYaml or
        IndexWorkerProductionRouteOwners.LargeYamlV4 or IndexWorkerProductionRouteOwners.DeferredLargeYaml;

    public static string? SafeLogicalPath(string? path)
    {
        if (path == null || path.Length is 0 or > 512 || path.Contains('\\') ||
            path.Any(char.IsControl) || path.Contains(':') ||
            !(path.StartsWith("Assets/", StringComparison.Ordinal) ||
              path.StartsWith("Packages/", StringComparison.Ordinal)) ||
            path.Split('/').Any(part => part is "" or "." or "..")) return null;
        return path;
    }
}
