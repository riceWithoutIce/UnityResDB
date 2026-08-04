using System.Diagnostics;
using System.Text;

namespace Rice.UnityResDB.UnityYamlProvider;

internal sealed class DocumentRangeV4AdmissionContractRunner
{
    private const string SuiteRevision =
        "unity-yaml-automatic-document-range-parallelism-v4-admission-slice-3";
    private const string ReportSchema =
        "unity-yaml-document-range-v4-admission-contract-report-v1";

    private readonly List<DocumentRangeV4AdmissionReceipt> receipts = new();

    public int Run(PocOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        var started = DateTimeOffset.UtcNow;
        var fixtures = RunFixtures();
        var decision = fixtures.All(value => value.Passed)
            ? "ready_for_automatic_range_planning"
            : "stop_document_range_v4_admission_contract_failure";
        var report = new DocumentRangeV4AdmissionContractReport(
            ReportSchema,
            SuiteRevision,
            DocumentRangeV4ProfileCodec.ContractIdentity,
            DocumentRangeV4ProviderCapabilityRegistry.RegistryVersion,
            options.RunId,
            started,
            DateTimeOffset.UtcNow,
            Environment.GetEnvironmentVariable("UNITY_YAML_PROVIDER_RESDB_COMMIT") ?? "unknown",
            Environment.GetEnvironmentVariable("UNITY_YAML_PROVIDER_SOURCE_STATE") ?? "unknown",
            DocumentRangeV4UnityYamlPrefixClassifier.MaximumPrefixProbeBytes,
            decision,
            DocumentRangeV4ProviderCapabilityRegistry.InitialMatrix,
            fixtures,
            receipts.ToArray(),
            "This generated-only suite validates Provider capability admission after the " +
            "ordinary Provider route and before any Parser or worker starts. Scaled profile " +
            "values and prefix bytes are contract fixtures, not defaults, calibration, or " +
            "Provider activation. It performs no file or source read, does not run a Parser, " +
            "does not create a worker, does not execute fallback, does not activate Scene or " +
            "Prefab in production, and does not run Unity, AssetDatabase, or representative " +
            "project evidence. Reports remain below the selected output project's " +
            "Library/ResDB and contain no consumer identity, path, source hash, or source " +
            "content.");
        var reportRoot = options.CreateDocumentRangeV4AdmissionReportRunRoot();
        DocumentRangeV4AdmissionContractReportWriter.Write(reportRoot, report);

        Console.WriteLine(
            $"Document-range v4 admission fixtures: " +
            $"{fixtures.Count(value => value.Passed)}/{fixtures.Count}");
        Console.WriteLine($"Decision: {decision}");
        Console.WriteLine(
            $"Report JSON: " +
            $"{Path.Combine(reportRoot, "document-range-v4-admission-report.json")}");
        Console.WriteLine(
            $"Report Markdown: " +
            $"{Path.Combine(reportRoot, "document-range-v4-admission-report.md")}");
        return fixtures.All(value => value.Passed) ? 0 : 1;
    }

    private IReadOnlyList<ContractFixtureResult> RunFixtures()
    {
        return new (string Name, Action Test)[]
        {
            ("capability_matrix_is_exact_and_separate", CapabilityMatrixIsExact),
            ("known_and_unknown_threshold_matrix_is_deterministic", ThresholdMatrixIsDeterministic),
            ("profile_and_provider_gates_fail_closed", ProfileGatesFailClosed),
            ("identity_gates_fail_before_prefix_probe", IdentityGatesFailBeforePrefix),
            ("bounded_prefix_requires_unity_envelope", PrefixRequiresUnityEnvelope),
            ("extension_only_and_content_sniffing_are_denied", ExtensionAndContentSniffingAreDenied),
            ("prefab_and_other_providers_cannot_inherit_scene", ProvidersCannotInheritScene),
            ("admitted_attempt_locks_fail_closed_route", AdmissionTicketLocksFailureRoute),
            ("receipts_exclude_source_identity_and_content", ReceiptsExcludeSourceDetails),
            ("admission_has_zero_parser_source_or_fallback_activity", NoRuntimeActivity)
        }.Select(value => RunOne(value.Name, value.Test)).ToArray();
    }

    private static ContractFixtureResult RunOne(string name, Action test)
    {
        var stopwatch = Stopwatch.StartNew();
        try
        {
            test();
            stopwatch.Stop();
            return new ContractFixtureResult(
                name,
                true,
                ToMicroseconds(stopwatch.ElapsedTicks),
                null);
        }
        catch (Exception exception)
        {
            stopwatch.Stop();
            return new ContractFixtureResult(
                name,
                false,
                ToMicroseconds(stopwatch.ElapsedTicks),
                exception.ToString());
        }
    }

    private static void CapabilityMatrixIsExact()
    {
        var expected = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            [DocumentRangeV4ProviderKinds.Scene] =
                DocumentRangeV4CapabilityStates.Candidate,
            [DocumentRangeV4ProviderKinds.Prefab] =
                DocumentRangeV4CapabilityStates.ReservedDisabled,
            [DocumentRangeV4ProviderKinds.Material] =
                DocumentRangeV4CapabilityStates.Disabled,
            [DocumentRangeV4ProviderKinds.Asset] =
                DocumentRangeV4CapabilityStates.Disabled,
            [DocumentRangeV4ProviderKinds.Animation] =
                DocumentRangeV4CapabilityStates.Disabled,
            [DocumentRangeV4ProviderKinds.Controller] =
                DocumentRangeV4CapabilityStates.Disabled,
            [DocumentRangeV4ProviderKinds.Code] =
                DocumentRangeV4CapabilityStates.Unsupported,
            [DocumentRangeV4ProviderKinds.Shader] =
                DocumentRangeV4CapabilityStates.Unsupported,
            [DocumentRangeV4ProviderKinds.OpaqueBinary] =
                DocumentRangeV4CapabilityStates.Unsupported,
            [DocumentRangeV4ProviderKinds.Unknown] =
                DocumentRangeV4CapabilityStates.Unsupported
        };
        var actual = DocumentRangeV4ProviderCapabilityRegistry.InitialMatrix;
        Require(actual.Count == expected.Count && actual.All(value =>
            expected.TryGetValue(value.ProviderKind, out var state) &&
            string.Equals(value.CapabilityState, state, StringComparison.Ordinal)),
            "The initial v4 Provider capability matrix changed.");
        Require(actual.Count(value => value.MayAdmit) == 1 &&
            actual.Single(value => value.MayAdmit).ProviderKind ==
                DocumentRangeV4ProviderKinds.Scene,
            "Scene is not the only first capability candidate.");

        var spoofed = DocumentRangeV4ProviderCapabilityRegistry.Resolve(
            new ProviderRoute(
                ".unity",
                SourceProviderKind.None,
                AssetNodeKind.Opaque,
                ReadsSourceContent: false));
        Require(spoofed.ProviderKind == DocumentRangeV4ProviderKinds.RouteMismatch &&
            !spoofed.MayAdmit,
            "A mismatched ordinary route entered the capability registry.");
    }

    private void ThresholdMatrixIsDeterministic()
    {
        var active = CreateActiveProfile(EnabledProfiles());
        var cases = new[]
        {
            ("Generated/Source.unity", DocumentRangeV4ProviderKinds.Scene),
            ("Generated/Source.prefab", DocumentRangeV4ProviderKinds.Prefab),
            ("Generated/Source.mat", DocumentRangeV4ProviderKinds.Material),
            ("Generated/Source.asset", DocumentRangeV4ProviderKinds.Asset),
            ("Generated/Source.anim", DocumentRangeV4ProviderKinds.Animation),
            ("Generated/Source.controller", DocumentRangeV4ProviderKinds.Controller),
            ("Generated/Source.cs", DocumentRangeV4ProviderKinds.Code),
            ("Generated/Source.shader", DocumentRangeV4ProviderKinds.Shader),
            ("Generated/Source.png", DocumentRangeV4ProviderKinds.OpaqueBinary),
            ("Generated/Source.unknown", DocumentRangeV4ProviderKinds.Unknown)
        };

        foreach (var (logicalPath, providerKind) in cases)
        {
            var threshold = ThresholdFor(providerKind);
            foreach (var length in new[] { threshold - 1, threshold, threshold + 1 })
            {
                var result = Evaluate(active, logicalPath, StableIdentity(length), ValidPrefix());
                receipts.Add(result.Receipt);
                if (providerKind == DocumentRangeV4ProviderKinds.Scene && length >= threshold)
                {
                    Require(result.Receipt.ParallelAttemptAdmitted && result.Ticket != null &&
                        result.Receipt.ReasonCode ==
                            DocumentRangeV4AdmissionReasons.ParallelAdmitted,
                        "Scene did not admit exactly at or above its own threshold.");
                }
                else
                {
                    var expectedReason = providerKind == DocumentRangeV4ProviderKinds.Scene
                        ? DocumentRangeV4AdmissionReasons.BelowActivationThreshold
                        : DocumentRangeV4AdmissionReasons.ProviderCapabilityDenied;
                    Require(!result.Receipt.ParallelAttemptAdmitted && result.Ticket == null &&
                        result.Receipt.OrdinaryRouteSelected &&
                        result.Receipt.ReasonCode == expectedReason,
                        $"Provider {providerKind} produced a non-deterministic threshold decision.");
                    Require(providerKind != DocumentRangeV4ProviderKinds.Scene ||
                        result.Receipt.PrefixBytesExamined == 0,
                        "A below-threshold Scene inspected the prefix.");
                }
            }
        }
    }

    private void ProfileGatesFailClosed()
    {
        var identity = StableIdentity(ThresholdFor(DocumentRangeV4ProviderKinds.Scene));
        var prefix = ValidPrefix();
        var inactive = Evaluate(null, "Generated/Source.unity", identity, prefix);
        var profileDisabled = Evaluate(
            CreateActiveProfile(
                new[] { Profile(DocumentRangeV4ProviderKinds.Scene, enabled: true) },
                profileEnabled: false),
            "Generated/Source.unity",
            identity,
            prefix);
        var providerMissing = Evaluate(
            CreateActiveProfile(
                new[] { Profile(DocumentRangeV4ProviderKinds.Prefab, enabled: true) }),
            "Generated/Source.unity",
            identity,
            prefix);
        var providerDisabled = Evaluate(
            CreateActiveProfile(
                new[] { Profile(DocumentRangeV4ProviderKinds.Scene, enabled: false) }),
            "Generated/Source.unity",
            identity,
            prefix);
        var results = new[] { inactive, profileDisabled, providerMissing, providerDisabled };
        receipts.AddRange(results.Select(value => value.Receipt));
        Require(results.Select(value => value.Receipt.ReasonCode).SequenceEqual(new[]
        {
            DocumentRangeV4AdmissionReasons.ProfileInactive,
            DocumentRangeV4AdmissionReasons.ProfileDisabled,
            DocumentRangeV4AdmissionReasons.ProviderProfileMissing,
            DocumentRangeV4AdmissionReasons.ProviderProfileDisabled
        }), "Profile and Provider rejection reasons changed.");
        Require(results.All(value => value.Ticket == null &&
            value.Receipt.OrdinaryRouteSelected &&
            value.Receipt.PrefixBytesExamined == 0),
            "A rejected profile inspected the prefix or created an admission ticket.");
    }

    private void IdentityGatesFailBeforePrefix()
    {
        var active = CreateActiveProfile(
            new[] { Profile(DocumentRangeV4ProviderKinds.Scene, enabled: true) });
        var threshold = ThresholdFor(DocumentRangeV4ProviderKinds.Scene);
        var identities = new[]
        {
            new DocumentRangeV4SourceMetaIdentityAdmission(false, true, true, threshold),
            new DocumentRangeV4SourceMetaIdentityAdmission(true, false, true, threshold),
            new DocumentRangeV4SourceMetaIdentityAdmission(true, true, false, threshold),
            new DocumentRangeV4SourceMetaIdentityAdmission(true, true, true, null),
            new DocumentRangeV4SourceMetaIdentityAdmission(true, true, true, -1)
        };
        foreach (var identity in identities)
        {
            var result = Evaluate(
                active,
                "Generated/Source.unity",
                identity,
                ValidPrefix());
            receipts.Add(result.Receipt);
            Require(result.Receipt.ReasonCode ==
                    DocumentRangeV4AdmissionReasons.IdentityNotAdmitted &&
                result.Receipt.PrefixBytesExamined == 0 &&
                result.Receipt.PrefixClassificationReasonCode == null &&
                result.Ticket == null,
                "Invalid source/meta identity reached prefix classification.");
        }
    }

    private void PrefixRequiresUnityEnvelope()
    {
        var valid = new[]
        {
            ValidPrefix("\n"),
            ValidPrefix("\r\n"),
            Encoding.UTF8.GetPreamble().Concat(ValidPrefix()).ToArray()
        };
        Require(valid.All(value =>
            DocumentRangeV4UnityYamlPrefixClassifier.Classify(value)
                .IsStructuredUnityYaml),
            "A valid bounded Unity YAML prefix was rejected.");

        var invalid = new (byte[] Prefix, string Reason)[]
        {
            (Array.Empty<byte>(), DocumentRangeV4PrefixReasons.Empty),
            (Encoding.UTF8.GetBytes("--- !u!1 &1\nRoot:\n"),
                DocumentRangeV4PrefixReasons.YamlDirectiveRequired),
            (Encoding.UTF8.GetBytes(
                "%YAML 1.1\n%TAG !x! tag:example.invalid,1:\n--- !u!1 &1\n"),
                DocumentRangeV4PrefixReasons.UnityTagDirectiveRequired),
            (Encoding.UTF8.GetBytes(
                "%YAML 1.1\n%TAG !u! tag:unity3d.com,2011:\n---\n"),
                DocumentRangeV4PrefixReasons.UnityEnvelopeRequired),
            (Encoding.UTF8.GetBytes(
                "%YAML 1.1\n%TAG !u! tag:unity3d.com,2011:\n--- !u!" +
                new string('0', UnityYamlV2HeaderGrammar.MaximumHeaderBytes) +
                " &1\n"),
                DocumentRangeV4PrefixReasons.UnityEnvelopeRequired),
            (new byte[DocumentRangeV4UnityYamlPrefixClassifier.MaximumPrefixProbeBytes + 1],
                DocumentRangeV4PrefixReasons.ProbeLimitExceeded)
        };
        var active = CreateActiveProfile(
            new[] { Profile(DocumentRangeV4ProviderKinds.Scene, enabled: true) });
        var identity = StableIdentity(ThresholdFor(DocumentRangeV4ProviderKinds.Scene));
        foreach (var (prefix, expectedReason) in invalid)
        {
            var classification = DocumentRangeV4UnityYamlPrefixClassifier.Classify(prefix);
            Require(!classification.IsStructuredUnityYaml &&
                classification.ReasonCode == expectedReason,
                "An invalid prefix produced the wrong bounded classification.");
            var result = Evaluate(active, "Generated/Source.unity", identity, prefix);
            receipts.Add(result.Receipt);
            Require(result.Receipt.ReasonCode ==
                    DocumentRangeV4AdmissionReasons.ClassificationRejected &&
                result.Receipt.PrefixClassificationReasonCode == expectedReason &&
                result.Ticket == null,
                "A rejected prefix entered document-range admission.");
        }
    }

    private void ExtensionAndContentSniffingAreDenied()
    {
        var active = CreateActiveProfile(EnabledProfiles());
        var sceneThreshold = ThresholdFor(DocumentRangeV4ProviderKinds.Scene);
        var extensionOnly = Evaluate(
            active,
            "Generated/Source.unity",
            StableIdentity(sceneThreshold),
            ReadOnlyMemory<byte>.Empty);
        var contentSniff = Evaluate(
            active,
            "Generated/Source.unknown",
            StableIdentity(ThresholdFor(DocumentRangeV4ProviderKinds.Unknown)),
            ValidPrefix());
        receipts.AddRange(new[] { extensionOnly.Receipt, contentSniff.Receipt });
        Require(extensionOnly.Receipt.ReasonCode ==
                DocumentRangeV4AdmissionReasons.ClassificationRejected &&
            !extensionOnly.Receipt.ParallelAttemptAdmitted,
            "A Scene extension alone entered document-range admission.");
        Require(contentSniff.Receipt.ReasonCode ==
                DocumentRangeV4AdmissionReasons.ProviderCapabilityDenied &&
            contentSniff.Receipt.PrefixBytesExamined == 0 &&
            !contentSniff.Receipt.ParallelAttemptAdmitted,
            "Unity-like content expanded an unknown ordinary Provider route.");
    }

    private void ProvidersCannotInheritScene()
    {
        var sceneOnly = CreateActiveProfile(
            new[] { Profile(DocumentRangeV4ProviderKinds.Scene, enabled: true) });
        var adversarial = CreateActiveProfile(EnabledProfiles());
        foreach (var active in new[] { sceneOnly, adversarial })
        {
            foreach (var path in new[]
            {
                "Generated/Source.prefab",
                "Generated/Source.mat",
                "Generated/Source.asset",
                "Generated/Source.anim",
                "Generated/Source.controller"
            })
            {
                var route = UnityYamlExtensionRegistry.Select(path);
                var capability = DocumentRangeV4ProviderCapabilityRegistry.Resolve(route);
                var result = Evaluate(
                    active,
                    path,
                    StableIdentity(ThresholdFor(capability.ProviderKind) + 1),
                    ValidPrefix());
                receipts.Add(result.Receipt);
                Require(result.Receipt.ReasonCode ==
                        DocumentRangeV4AdmissionReasons.ProviderCapabilityDenied &&
                    result.Ticket == null,
                    $"Provider {capability.ProviderKind} inherited Scene admission.");
            }
        }
    }

    private void AdmissionTicketLocksFailureRoute()
    {
        var active = CreateActiveProfile(
            new[] { Profile(DocumentRangeV4ProviderKinds.Scene, enabled: true) });
        var result = Evaluate(
            active,
            "Generated/Source.unity",
            StableIdentity(ThresholdFor(DocumentRangeV4ProviderKinds.Scene)),
            ValidPrefix());
        receipts.Add(result.Receipt);
        var ticket = result.Ticket ?? throw new InvalidOperationException(
            "The admitted Scene did not produce a ticket.");
        var expectedFirstDocumentStart = Encoding.UTF8.GetByteCount(
            "%YAML 1.1\n%TAG !u! tag:unity3d.com,2011:\n");
        Require(ticket is
            {
                ContractIdentity: DocumentRangeV4ProfileCodec.ContractIdentity,
                CapabilityRegistryVersion:
                    DocumentRangeV4ProviderCapabilityRegistry.RegistryVersion,
                ProviderKind: DocumentRangeV4ProviderKinds.Scene,
                FailureDisposition: DocumentRangeV4AdmissionTicket.FailClosedDisposition
            } &&
            ticket.ConfigurationHash == active.ConfigurationHash &&
            ticket.ProfileEpoch == active.ProfileEpoch &&
            ticket.FirstDocumentStartByteOffset == expectedFirstDocumentStart &&
            !result.Receipt.OrdinaryRouteSelected &&
            !result.Receipt.ParserFallbackAllowed &&
            result.Receipt.FallbackCount == 0,
            "An admitted attempt did not lock the fail-closed no-fallback route.");
    }

    private static void ReceiptsExcludeSourceDetails()
    {
        var names = typeof(DocumentRangeV4AdmissionReceipt).GetProperties()
            .Select(value => value.Name)
            .ToArray();
        Require(names.All(value =>
            !value.Contains("Path", StringComparison.Ordinal) &&
            !value.Contains("Content", StringComparison.Ordinal) &&
            !value.Contains("Sha", StringComparison.OrdinalIgnoreCase)),
            "Admission receipts expose source path, content, or hash details.");
    }

    private void NoRuntimeActivity()
    {
        Require(receipts.Count > 0 && receipts.All(value =>
            value.ParserStartCount == 0 &&
            value.SourceAttemptCount == 0 &&
            value.FallbackCount == 0 &&
            !value.ParserFallbackAllowed),
            "Provider admission reported Parser, source-attempt, or fallback activity.");
    }

    private static DocumentRangeV4AdmissionResult Evaluate(
        DocumentRangeV4ActiveProfile? active,
        string logicalPath,
        DocumentRangeV4SourceMetaIdentityAdmission identity,
        ReadOnlyMemory<byte> prefix)
    {
        return DocumentRangeV4AdmissionFilter.Evaluate(
            logicalPath,
            active,
            identity,
            prefix);
    }

    private static DocumentRangeV4ActiveProfile CreateActiveProfile(
        IReadOnlyList<DocumentRangeV4ProviderProfile> providerProfiles,
        bool profileEnabled = true)
    {
        var candidate = new DocumentRangeV4ProfileCandidate(
            DocumentRangeV4ProfileCodec.ProfileSchema,
            DocumentRangeV4ProfileCodec.ContractIdentity,
            "generated-provider-admission-fixture",
            ProfileVersion: 1,
            Enabled: profileEnabled,
            TargetRangeBytes: 16 * 1024,
            BoundarySearchBeforeBytes: 4 * 1024,
            BoundarySearchAfterBytes: 4 * 1024,
            SmallTailBytes: 8 * 1024,
            MaximumMergedRangeBytes: 24 * 1024,
            DeadlineMilliseconds: 30_000,
            MaximumProcessWorkingSetBytes: 64L * 1024 * 1024,
            MaximumSessionSpillBytes: 16L * 1024 * 1024,
            WorkerBatchTargetBytes: 4 * 1024,
            WorkerBatchItemLimit: 64,
            PerLaneMemoryReservationBytes: 4L * 1024 * 1024,
            CoordinatorMemoryReservationBytes: 2L * 1024 * 1024,
            IntegrityMemoryReservationBytes: 2L * 1024 * 1024,
            ReductionMemoryReservationBytes: 2L * 1024 * 1024,
            providerProfiles);
        var store = new DocumentRangeV4ProfileStore();
        var update = store.TryPromote(DocumentRangeV4ProfileCodec.SerializeCandidate(candidate));
        Require(update is { Accepted: true, Changed: true } && store.Active != null,
            "The generated admission profile did not promote.");
        return store.Active ?? throw new InvalidOperationException(
            "The promoted admission profile is unavailable.");
    }

    private static IReadOnlyList<DocumentRangeV4ProviderProfile> EnabledProfiles()
    {
        return DocumentRangeV4ProviderCapabilityRegistry.InitialMatrix
            .Select(value => Profile(value.ProviderKind, enabled: true))
            .ToArray();
    }

    private static DocumentRangeV4ProviderProfile Profile(
        string providerKind,
        bool enabled)
    {
        return new DocumentRangeV4ProviderProfile(
            providerKind,
            enabled,
            ThresholdFor(providerKind));
    }

    private static long ThresholdFor(string providerKind)
    {
        return providerKind switch
        {
            DocumentRangeV4ProviderKinds.Scene => 32 * 1024,
            DocumentRangeV4ProviderKinds.Prefab => 28 * 1024,
            DocumentRangeV4ProviderKinds.Material => 24 * 1024,
            DocumentRangeV4ProviderKinds.Asset => 20 * 1024,
            DocumentRangeV4ProviderKinds.Animation => 16 * 1024,
            DocumentRangeV4ProviderKinds.Controller => 12 * 1024,
            DocumentRangeV4ProviderKinds.Code => 10 * 1024,
            DocumentRangeV4ProviderKinds.Shader => 8 * 1024,
            DocumentRangeV4ProviderKinds.OpaqueBinary => 6 * 1024,
            DocumentRangeV4ProviderKinds.Unknown => 4 * 1024,
            _ => throw new ArgumentOutOfRangeException(
                nameof(providerKind),
                providerKind,
                "The generated threshold matrix has no Provider entry.")
        };
    }

    private static DocumentRangeV4SourceMetaIdentityAdmission StableIdentity(long length)
    {
        return new DocumentRangeV4SourceMetaIdentityAdmission(
            SourceIdentitySucceeded: true,
            MetaIdentitySucceeded: true,
            PairIdentitySucceeded: true,
            StableSourceLength: length);
    }

    private static byte[] ValidPrefix(string newline = "\n")
    {
        return Encoding.UTF8.GetBytes(
            "%YAML 1.1" + newline +
            "%TAG !u! tag:unity3d.com,2011:" + newline +
            "--- !u!1 &1001" + newline +
            "GeneratedRoot:" + newline);
    }

    private static long ToMicroseconds(long elapsedTicks)
    {
        return checked(elapsedTicks * 1_000_000L / Stopwatch.Frequency);
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
        {
            throw new InvalidOperationException(message);
        }
    }
}
