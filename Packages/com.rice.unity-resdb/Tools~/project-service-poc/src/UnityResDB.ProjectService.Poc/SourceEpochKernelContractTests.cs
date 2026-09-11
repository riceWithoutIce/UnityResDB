using System.Diagnostics;
using StableReader = Rice.UnityResDB.StableReader;

namespace Rice.UnityResDB.ProjectService;

internal static class SourceEpochKernelContractTests
{
    private static readonly (string Name, Action Run)[] Fixtures =
    {
        ("watcher_precedes_zero_content_inventory_and_quiet_converges",
            WatcherPrecedesZeroContentInventoryAndQuietConverges),
        ("inventory_and_watcher_changes_coalesce_to_one_owner_per_round",
            InventoryAndWatcherChangesCoalesceToOneOwnerPerRound),
        ("route_and_terminal_boundary_events_survive_to_the_next_round",
            RouteAndTerminalBoundaryEventsSurviveToNextRound),
        ("terminal_seal_binding_drift_fails_closed_without_a_proof",
            TerminalSealBindingDriftFailsClosedWithoutProof),
        ("terminal_seal_cancellation_returns_cancelled_without_a_proof",
            TerminalSealCancellationReturnsCancelledWithoutProof),
        ("round_three_is_a_hard_non_convergence_boundary",
            RoundThreeIsHardNonConvergenceBoundary),
        ("watcher_error_and_overflow_are_distinct_fail_closed_results",
            WatcherErrorAndOverflowAreDistinct),
        ("weak_missing_and_delete_pending_identities_fail_closed",
            WeakMissingAndDeletePendingIdentitiesFailClosed),
        ("binding_drift_fails_closed_without_a_proof",
            BindingDriftFailsClosedWithoutProof),
        ("path_escape_exclusion_and_case_ambiguity_fail_closed",
            PathEscapeExclusionAndCaseAmbiguityFailClosed),
        ("inventory_content_and_route_failures_preserve_their_boundaries",
            InventoryContentAndRouteFailuresPreserveBoundaries),
        ("deadline_and_cancellation_are_distinct_and_deterministic",
            DeadlineAndCancellationAreDistinctAndDeterministic),
        ("convergence_proof_has_no_publication_authority",
            ConvergenceProofHasNoPublicationAuthority)
    };

    public static IReadOnlyList<ContractFixtureResult> RunFocused(ProjectServicePaths paths)
    {
        ArgumentNullException.ThrowIfNull(paths);
        return Fixtures.Select(value => RunOne(value.Name, value.Run)).ToArray();
    }

    private static ContractFixtureResult RunOne(string name, Action run)
    {
        var stopwatch = Stopwatch.StartNew();
        try
        {
            run();
            stopwatch.Stop();
            return new ContractFixtureResult(name, true, ToMicroseconds(stopwatch), null);
        }
        catch (Exception exception)
        {
            stopwatch.Stop();
            return new ContractFixtureResult(
                name,
                false,
                ToMicroseconds(stopwatch),
                exception.ToString().ReplaceLineEndings(" "));
        }
    }

    private static void WatcherPrecedesZeroContentInventoryAndQuietConverges()
    {
        var scheduler = new ManualSourceEpochScheduler();
        var watcher = new TestWatcher(scheduler);
        var entries = new[]
        {
            Entry("Assets/First.cs", "code_target", 1),
            Entry("Assets/Second.asset", "yaml_candidate", 2)
        };
        var inventory = new TestInventory(call =>
        {
            Require(watcher.Started, "Inventory started before Watcher observation.");
            return Capture(call % 2 == 0 ? entries.Reverse().ToArray() : entries);
        });
        var routes = new TestRoutes();
        var result = Run(CreateKernel(
            new TestBindingProbe(Binding()), inventory, watcher, routes, scheduler));

        Require(
            result.Outcome == SourceEpochOutcome.Converged &&
            result.Reason == SourceEpochReason.None &&
            result.RoundCount == 1 &&
            result.InventoryCaptureCount == 2 &&
            result.InitialInventoryEntryCount == 2 &&
            result.FinalInventoryEntryCount == 2 &&
            result.DirtyPathCounts.SequenceEqual(new[] { 0 }) &&
            result.RouteDispatchCount == 0 &&
            result.ObservedWatcherEventCount == 0 &&
            result.SourceInventoryContentBytesRead == 0 &&
            result.MetaInventoryContentBytesRead == 0 &&
            result.QuietWaitMicroseconds == 10_000 &&
            result.Proof != null &&
            result.Proof.BindingIdentity == result.Binding?.Identity &&
            watcher.Sealed &&
            routes.InitialBuildCount == 1,
            "A quiet Source Epoch did not converge with canonical zero-content evidence.");
    }

    private static void InventoryAndWatcherChangesCoalesceToOneOwnerPerRound()
    {
        var scheduler = new ManualSourceEpochScheduler();
        var watcher = new TestWatcher(scheduler);
        var initial = new[]
        {
            Entry("Assets/Old.asset", "yaml_candidate", 10),
            Entry("Assets/Deleted.asset", "yaml_candidate", 11),
            Entry("Assets/Changed.asset", "yaml_candidate", 12)
        };
        IReadOnlyList<SourceEpochInventoryEntry> current = initial;
        var inventory = new TestInventory(call =>
        {
            var selected = call == 1 ? initial : current;
            return Capture(call % 2 == 0 ? selected.Reverse().ToArray() : selected);
        });
        var routes = new TestRoutes
        {
            OnInitialBuild = () =>
            {
                current = new[]
                {
                    Entry("Assets/New.asset", "yaml_candidate", 13),
                    Entry("Assets/Changed.asset", "opaque", 14),
                    Entry("Assets/Created.asset", "yaml_candidate", 15)
                };
                watcher.Emit(
                    SourceEpochWatcherEventKind.Renamed,
                    "Assets/New.asset",
                    "Assets/Old.asset");
                watcher.Emit(SourceEpochWatcherEventKind.Changed, "Assets/New.asset");
                watcher.Emit(SourceEpochWatcherEventKind.Deleted, "Assets/Deleted.asset");
                watcher.Emit(SourceEpochWatcherEventKind.Created, "Assets/Created.asset");
                watcher.Emit(SourceEpochWatcherEventKind.Changed, "Assets/Created.asset.meta");
            }
        };

        var result = Run(CreateKernel(
            new TestBindingProbe(Binding()), inventory, watcher, routes, scheduler));
        var dispatchedPaths = routes.Dispatches.Select(value => value.LogicalPath).ToArray();
        Require(
            result.Outcome == SourceEpochOutcome.Converged &&
            result.RoundCount == 2 &&
            result.DirtyPathCounts.SequenceEqual(new[] { 5, 0 }) &&
            result.RouteDispatchCount == 5 &&
            result.ObservedWatcherEventCount == 5 &&
            result.CoalescedWatcherPathCount == 4 &&
            routes.Dispatches.All(value => value.Round == 2) &&
            dispatchedPaths.Distinct(StringComparer.OrdinalIgnoreCase).Count() == 5 &&
            dispatchedPaths.SequenceEqual(dispatchedPaths.OrderBy(value => value, StringComparer.Ordinal)) &&
            routes.Dispatches.Single(value => value.LogicalPath == "Assets/Changed.asset")
                .ClassificationKey == "opaque",
            "Inventory differences and Watcher events did not coalesce into deterministic route work.");
    }

    private static void RouteAndTerminalBoundaryEventsSurviveToNextRound()
    {
        var scheduler = new ManualSourceEpochScheduler();
        var watcher = new TestWatcher(scheduler);
        IReadOnlyList<SourceEpochInventoryEntry> current = new[]
        {
            Entry("Assets/A.asset", "yaml_candidate", 20)
        };
        var inventory = new TestInventory(_ => Capture(current));
        var routes = new TestRoutes
        {
            OnDispatch = dispatch =>
            {
                if (dispatch.LogicalPath == "Assets/A.asset")
                {
                    current = new[]
                    {
                        Entry("Assets/A.asset", "yaml_candidate", 21),
                        Entry("Assets/B.asset", "yaml_candidate", 22)
                    };
                    watcher.Emit(SourceEpochWatcherEventKind.Created, "Assets/B.asset");
                }
            }
        };
        watcher.OnFirstSeal = () =>
        {
            current = new[] { Entry("Assets/A.asset", "yaml_candidate", 21) };
            watcher.Emit(SourceEpochWatcherEventKind.Changed, "Assets/A.asset");
        };

        var result = Run(CreateKernel(
            new TestBindingProbe(Binding()), inventory, watcher, routes, scheduler));
        Require(
            result.Outcome == SourceEpochOutcome.Converged &&
            result.RoundCount == 3 &&
            result.DirtyPathCounts.SequenceEqual(new[] { 1, 1, 0 }) &&
            result.RouteDispatchCount == 2 &&
            routes.Dispatches.Select(value => value.LogicalPath).SequenceEqual(new[]
            {
                "Assets/A.asset",
                "Assets/B.asset"
            }) &&
            result.ObservedWatcherEventCount == 2 &&
            watcher.Sealed,
            "Events at the terminal boundary or during route work were lost or cleared early.");
    }

    private static void TerminalSealBindingDriftFailsClosedWithoutProof()
    {
        var scheduler = new ManualSourceEpochScheduler();
        var watcher = new TestWatcher(scheduler);
        var probe = new TestBindingProbe(Binding());
        watcher.OnFirstSeal = () => probe.Current = probe.Current with
        {
            ConfigurationHash = new string('b', 64)
        };

        var result = Run(CreateKernel(
            probe,
            StableInventory(23),
            watcher,
            new TestRoutes(),
            scheduler));

        Require(
            watcher.Sealed &&
            result.Outcome == SourceEpochOutcome.Failed &&
            result.Reason == SourceEpochReason.ScopeOrConfigurationDrift &&
            result.Proof == null,
            "Binding drift after the terminal Watcher seal produced a convergence proof.");
    }

    private static void TerminalSealCancellationReturnsCancelledWithoutProof()
    {
        using var cancellation = new CancellationTokenSource();
        var scheduler = new ManualSourceEpochScheduler();
        var watcher = new TestWatcher(scheduler)
        {
            OnFirstSeal = cancellation.Cancel
        };

        var result = Run(CreateKernel(
            new TestBindingProbe(Binding()),
            StableInventory(24),
            watcher,
            new TestRoutes(),
            scheduler), cancellation.Token);

        Require(
            watcher.Sealed &&
            result.Outcome == SourceEpochOutcome.Cancelled &&
            result.Reason == SourceEpochReason.Cancelled &&
            result.Proof == null,
            "Cancellation after the terminal Watcher seal produced a convergence proof.");
    }

    private static void RoundThreeIsHardNonConvergenceBoundary()
    {
        var scheduler = new ManualSourceEpochScheduler();
        var watcher = new TestWatcher(scheduler);
        var identitySeed = 30;
        IReadOnlyList<SourceEpochInventoryEntry> current = new[]
        {
            Entry("Assets/Moving.asset", "yaml_candidate", identitySeed)
        };
        var inventory = new TestInventory(_ => Capture(current));
        var routes = new TestRoutes
        {
            OnInitialBuild = Change,
            OnDispatch = _ => Change()
        };

        var result = Run(CreateKernel(
            new TestBindingProbe(Binding()), inventory, watcher, routes, scheduler));
        Require(
            result.Outcome == SourceEpochOutcome.Failed &&
            result.Reason == SourceEpochReason.NonConvergent &&
            result.RoundCount == 3 &&
            result.DirtyPathCounts.SequenceEqual(new[] { 1, 1, 1 }) &&
            result.RouteDispatchCount == 2 &&
            result.Proof == null &&
            !watcher.Sealed,
            "A continuously changing source crossed the three-round convergence boundary.");

        void Change()
        {
            identitySeed++;
            current = new[]
            {
                Entry("Assets/Moving.asset", "yaml_candidate", identitySeed)
            };
            watcher.Emit(SourceEpochWatcherEventKind.Changed, "Assets/Moving.asset");
        }
    }

    private static void WatcherErrorAndOverflowAreDistinct()
    {
        var error = RunWithWatcherFault(SourceEpochWatcherFault.Error);
        var overflow = RunWithWatcherFault(SourceEpochWatcherFault.Overflow);
        RequireFailure(error, SourceEpochReason.WatcherError);
        RequireFailure(overflow, SourceEpochReason.WatcherOverflow);
        Require(
            error.InventoryCaptureCount == 0 && overflow.InventoryCaptureCount == 0,
            "A Watcher fault did not stop before initial Inventory.");
    }

    private static void WeakMissingAndDeletePendingIdentitiesFailClosed()
    {
        var weak = Signature(40) with { Strength = StableReader.FileIdentityStrength.Weak };
        var weakResult = RunWithCaptures(new[]
        {
            Capture(new[]
            {
                new SourceEpochInventoryEntry(
                    "Assets/Weak.asset",
                    "yaml_candidate",
                    SourcePresent: true,
                    SourceIdentity: weak,
                    MetaPresent: true,
                    MetaIdentity: Signature(41))
            })
        });
        var missingResult = RunWithCaptures(new[]
        {
            Capture(new[]
            {
                new SourceEpochInventoryEntry(
                    "Assets/Missing.asset",
                    "yaml_candidate",
                    SourcePresent: true,
                    SourceIdentity: null,
                    MetaPresent: false,
                    MetaIdentity: null)
            })
        });
        var deletePendingResult = RunWithCaptures(new[]
        {
            Capture(new[]
            {
                new SourceEpochInventoryEntry(
                    "Assets/Pending.asset",
                    "yaml_candidate",
                    SourcePresent: true,
                    SourceIdentity: Signature(42) with { DeletePending = true },
                    MetaPresent: false,
                    MetaIdentity: null)
            })
        });

        RequireFailure(weakResult, SourceEpochReason.IdentityFailure);
        RequireFailure(missingResult, SourceEpochReason.IdentityFailure);
        RequireFailure(deletePendingResult, SourceEpochReason.IdentityFailure);
    }

    private static void BindingDriftFailsClosedWithoutProof()
    {
        var scheduler = new ManualSourceEpochScheduler();
        var watcher = new TestWatcher(scheduler);
        var probe = new TestBindingProbe(Binding());
        var routes = new TestRoutes
        {
            OnInitialBuild = () => probe.Current = probe.Current with
            {
                ExecutionProfileIdentity = "profile-v2"
            }
        };
        var result = Run(CreateKernel(
            probe,
            new TestInventory(_ => Capture(new[]
            {
                Entry("Assets/Stable.asset", "yaml_candidate", 50)
            })),
            watcher,
            routes,
            scheduler));
        RequireFailure(result, SourceEpochReason.ScopeOrConfigurationDrift);
        Require(result.InventoryCaptureCount == 1,
            "Binding drift crossed into a final Inventory.");
    }

    private static void PathEscapeExclusionAndCaseAmbiguityFailClosed()
    {
        var escape = RunWithCaptures(new[]
        {
            Capture(new[] { Entry("../Escape.asset", "yaml_candidate", 60) })
        });
        var excluded = RunWithCaptures(new[]
        {
            Capture(new[] { Entry("Assets/Excluded/Hidden.asset", "yaml_candidate", 61) })
        });
        var ambiguous = RunWithCaptures(new[]
        {
            Capture(new[]
            {
                Entry("Assets/Duplicate.asset", "yaml_candidate", 62),
                Entry("assets/duplicate.asset", "yaml_candidate", 63)
            })
        });

        RequireFailure(escape, SourceEpochReason.PathAmbiguityOrEscape);
        RequireFailure(excluded, SourceEpochReason.PathAmbiguityOrEscape);
        RequireFailure(ambiguous, SourceEpochReason.PathAmbiguityOrEscape);
    }

    private static void InventoryContentAndRouteFailuresPreserveBoundaries()
    {
        var inventoryFailure = RunWithInventory(new TestInventory(_ =>
            throw new IOException("generated inventory failure")));
        var contentRead = RunWithCaptures(new[]
        {
            new SourceEpochInventoryCapture(
                new[] { Entry("Assets/Read.asset", "yaml_candidate", 70) },
                SourceContentBytesRead: 1,
                MetaContentBytesRead: 0)
        });

        var scheduler = new ManualSourceEpochScheduler();
        var watcher = new TestWatcher(scheduler);
        var routeFailure = Run(CreateKernel(
            new TestBindingProbe(Binding()),
            new TestInventory(_ => Capture(new[]
            {
                Entry("Assets/Route.asset", "yaml_candidate", 71)
            })),
            watcher,
            new TestRoutes
            {
                OnInitialBuild = () => throw new IOException("generated route failure")
            },
            scheduler));

        RequireFailure(inventoryFailure, SourceEpochReason.InventoryFailure);
        RequireFailure(contentRead, SourceEpochReason.InventoryContentRead);
        Require(contentRead.SourceInventoryContentBytesRead == 1,
            "A rejected Inventory content read was hidden from result counters.");
        RequireFailure(routeFailure, SourceEpochReason.RouteFailure);
    }

    private static void DeadlineAndCancellationAreDistinctAndDeterministic()
    {
        var deadlineScheduler = new ManualSourceEpochScheduler();
        var deadlineWatcher = new TestWatcher(deadlineScheduler);
        var deadline = Run(CreateKernel(
            new TestBindingProbe(Binding()),
            StableInventory(80),
            deadlineWatcher,
            new TestRoutes(),
            deadlineScheduler,
            quietWindow: TimeSpan.FromMilliseconds(10),
            roundDeadline: TimeSpan.FromMilliseconds(5)));
        RequireFailure(deadline, SourceEpochReason.Deadline);

        using var cancellation = new CancellationTokenSource();
        var cancelScheduler = new ManualSourceEpochScheduler();
        cancelScheduler.Schedule(TimeSpan.FromMilliseconds(5).Ticks, cancellation.Cancel);
        var cancelWatcher = new TestWatcher(cancelScheduler);
        var cancelled = Run(CreateKernel(
            new TestBindingProbe(Binding()),
            StableInventory(81),
            cancelWatcher,
            new TestRoutes(),
            cancelScheduler), cancellation.Token);
        Require(
            cancelled.Outcome == SourceEpochOutcome.Cancelled &&
            cancelled.Reason == SourceEpochReason.Cancelled &&
            cancelled.Proof == null &&
            !cancelWatcher.Sealed,
            "Cancellation did not remain distinct from deadline failure.");
    }

    private static void ConvergenceProofHasNoPublicationAuthority()
    {
        var result = RunWithCaptures(new[]
        {
            Capture(new[] { Entry("Assets/Proof.cs", "code_target", 90) }),
            Capture(new[] { Entry("Assets/Proof.cs", "code_target", 90) })
        });
        var proofProperties = typeof(SourceEpochConvergenceProof)
            .GetProperties()
            .Select(value => value.Name)
            .ToArray();
        var epochMeasurement = new RebuildMeasurementCollector()
            .Snapshot()
            .Single(value => value.Name == "epoch_convergence");
        Require(
            result.Proof != null &&
            result.Proof.Schema == "source-epoch-convergence-proof-v1" &&
            proofProperties.All(value =>
                !value.Contains("Generation", StringComparison.Ordinal) &&
                !value.Contains("Publish", StringComparison.Ordinal)) &&
            epochMeasurement.Status == RebuildMeasurementContract.Unavailable,
            "The kernel proof acquired publication authority or enabled production measurement.");
    }

    private static SourceEpochResult RunWithWatcherFault(SourceEpochWatcherFault fault)
    {
        var scheduler = new ManualSourceEpochScheduler();
        var watcher = new TestWatcher(scheduler) { Fault = fault };
        return Run(CreateKernel(
            new TestBindingProbe(Binding()),
            StableInventory(100),
            watcher,
            new TestRoutes(),
            scheduler));
    }

    private static SourceEpochResult RunWithCaptures(
        IReadOnlyList<SourceEpochInventoryCapture> captures)
    {
        var index = 0;
        return RunWithInventory(new TestInventory(_ =>
        {
            var selected = captures[Math.Min(index, captures.Count - 1)];
            index++;
            return selected;
        }));
    }

    private static SourceEpochResult RunWithInventory(TestInventory inventory)
    {
        var scheduler = new ManualSourceEpochScheduler();
        return Run(CreateKernel(
            new TestBindingProbe(Binding()),
            inventory,
            new TestWatcher(scheduler),
            new TestRoutes(),
            scheduler));
    }

    private static TestInventory StableInventory(int seed)
    {
        return new TestInventory(_ => Capture(new[]
        {
            Entry("Assets/Stable.asset", "yaml_candidate", seed)
        }));
    }

    private static SourceEpochKernel CreateKernel(
        TestBindingProbe binding,
        TestInventory inventory,
        TestWatcher watcher,
        TestRoutes routes,
        ManualSourceEpochScheduler scheduler,
        TimeSpan? quietWindow = null,
        TimeSpan? roundDeadline = null)
    {
        return new SourceEpochKernel(
            binding,
            inventory,
            watcher,
            routes,
            scheduler,
            new SourceEpochOptions(
                quietWindow ?? TimeSpan.FromMilliseconds(10),
                roundDeadline ?? TimeSpan.FromMilliseconds(100)));
    }

    private static SourceEpochResult Run(
        SourceEpochKernel kernel,
        CancellationToken cancellationToken = default)
    {
        return kernel.RunAsync(cancellationToken).GetAwaiter().GetResult();
    }

    private static SourceEpochBindingInput Binding()
    {
        return new SourceEpochBindingInput(
            new[] { "Assets", "Packages/com.example.generated" },
            new[] { "Assets/Excluded" },
            SourceEpochPathComparison.OrdinalIgnoreCase,
            "extension-policy-v1",
            "profile-v1",
            new string('a', 64));
    }

    private static SourceEpochInventoryEntry Entry(
        string path,
        string classification,
        int seed)
    {
        return new SourceEpochInventoryEntry(
            path,
            classification,
            SourcePresent: true,
            Signature(seed),
            MetaPresent: true,
            Signature(seed + 10_000));
    }

    private static StableReader.FileSignature Signature(int seed)
    {
        return new StableReader.FileSignature(
            StableReader.FileIdentityStrength.Strong,
            VolumeSerialNumber: (ulong)(seed + 1),
            FileId: seed.ToString("x32", System.Globalization.CultureInfo.InvariantCulture),
            Length: seed + 100,
            CreationTimeUtcTicks: 638_700_000_000_000_000 + seed,
            LastWriteTimeUtcTicks: 638_700_000_100_000_000 + seed,
            ChangeTimeUtcTicks: 638_700_000_200_000_000 + seed,
            DeletePending: false);
    }

    private static SourceEpochInventoryCapture Capture(
        IReadOnlyList<SourceEpochInventoryEntry> entries)
    {
        return new SourceEpochInventoryCapture(
            entries,
            SourceContentBytesRead: 0,
            MetaContentBytesRead: 0);
    }

    private static void RequireFailure(SourceEpochResult result, string reason)
    {
        Require(
            result.Outcome == SourceEpochOutcome.Failed &&
            result.Reason == reason &&
            result.Proof == null,
            $"Expected fail-closed reason {reason}, got {result.Outcome}/{result.Reason}.");
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
        {
            throw new InvalidOperationException(message);
        }
    }

    private static long ToMicroseconds(Stopwatch stopwatch)
    {
        return (long)Math.Round(
            stopwatch.ElapsedTicks * 1_000_000d / Stopwatch.Frequency,
            MidpointRounding.AwayFromZero);
    }

    private sealed class TestBindingProbe : ISourceEpochBindingProbe
    {
        public TestBindingProbe(SourceEpochBindingInput current)
        {
            Current = current;
        }

        public SourceEpochBindingInput Current { get; set; }

        public SourceEpochBindingInput Capture() => Current;
    }

    private sealed class TestInventory : ISourceEpochInventory
    {
        private readonly Func<int, SourceEpochInventoryCapture> capture;

        public TestInventory(Func<int, SourceEpochInventoryCapture> capture)
        {
            this.capture = capture;
        }

        public int CaptureCount { get; private set; }

        public ValueTask<SourceEpochInventoryCapture> CaptureAsync(
            SourceEpochFrozenBinding binding,
            CancellationToken cancellationToken)
        {
            _ = binding;
            cancellationToken.ThrowIfCancellationRequested();
            CaptureCount++;
            return ValueTask.FromResult(capture(CaptureCount));
        }
    }

    private sealed class TestWatcher : ISourceEpochWatcherObservation
    {
        private readonly ManualSourceEpochScheduler scheduler;
        private readonly List<SourceEpochWatcherEvent> events = new();
        private bool firstSealAttempted;

        public TestWatcher(ManualSourceEpochScheduler scheduler)
        {
            this.scheduler = scheduler;
        }

        public bool Started { get; private set; }

        public bool Sealed { get; private set; }

        public SourceEpochWatcherFault Fault { get; set; }

        public Action? OnFirstSeal { get; set; }

        public void Start()
        {
            if (Started)
            {
                throw new InvalidOperationException("Watcher observation started twice.");
            }

            Started = true;
        }

        public void Emit(
            SourceEpochWatcherEventKind kind,
            string logicalPath,
            string? previousLogicalPath = null)
        {
            if (!Started || Sealed)
            {
                throw new InvalidOperationException("Watcher event escaped its observation lifetime.");
            }

            events.Add(new SourceEpochWatcherEvent(
                events.Count + 1,
                scheduler.NowTicks,
                kind,
                logicalPath,
                previousLogicalPath));
        }

        public SourceEpochWatcherRead ReadSince(long afterSequence)
        {
            return CreateRead(afterSequence);
        }

        public SourceEpochWatcherSeal TrySeal(long expectedHighWatermark)
        {
            if (!firstSealAttempted)
            {
                firstSealAttempted = true;
                OnFirstSeal?.Invoke();
            }

            var read = CreateRead(expectedHighWatermark);
            if (Fault == SourceEpochWatcherFault.None &&
                read.HighWatermark == expectedHighWatermark)
            {
                Sealed = true;
                return new SourceEpochWatcherSeal(true, read);
            }

            return new SourceEpochWatcherSeal(false, read);
        }

        private SourceEpochWatcherRead CreateRead(long afterSequence)
        {
            var selected = events.Where(value => value.Sequence > afterSequence).ToArray();
            return new SourceEpochWatcherRead(
                events.Count,
                events.Count,
                events.Count == 0 ? null : events[^1].ObservedTicks,
                Fault,
                selected);
        }
    }

    private sealed class TestRoutes : ISourceEpochRouteExecutor
    {
        public Action? OnInitialBuild { get; set; }

        public Action<SourceEpochRouteDispatch>? OnDispatch { get; set; }

        public int InitialBuildCount { get; private set; }

        public List<SourceEpochRouteDispatch> Dispatches { get; } = new();

        public ValueTask BuildInitialCandidateAsync(
            SourceEpochFrozenBinding binding,
            CancellationToken cancellationToken)
        {
            _ = binding;
            cancellationToken.ThrowIfCancellationRequested();
            InitialBuildCount++;
            OnInitialBuild?.Invoke();
            return ValueTask.CompletedTask;
        }

        public SourceEpochRouteSelection ResolveOwner(
            string logicalPath,
            string? knownClassificationKey)
        {
            var classification = knownClassificationKey ??
                (logicalPath.EndsWith(".cs", StringComparison.OrdinalIgnoreCase)
                    ? "code_target"
                    : "yaml_candidate");
            return new SourceEpochRouteSelection(
                classification,
                "route/" + classification,
                "extension-policy-v1");
        }

        public ValueTask DispatchAsync(
            SourceEpochRouteDispatch dispatch,
            CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            Dispatches.Add(dispatch);
            OnDispatch?.Invoke(dispatch);
            return ValueTask.CompletedTask;
        }
    }

    private sealed class ManualSourceEpochScheduler : ISourceEpochScheduler
    {
        private readonly SortedDictionary<long, Queue<Action>> scheduled = new();

        public long NowTicks { get; private set; }

        public void Schedule(long atTicks, Action action)
        {
            if (atTicks <= NowTicks)
            {
                throw new ArgumentOutOfRangeException(nameof(atTicks));
            }

            if (!scheduled.TryGetValue(atTicks, out var actions))
            {
                actions = new Queue<Action>();
                scheduled.Add(atTicks, actions);
            }

            actions.Enqueue(action);
        }

        public ValueTask WaitUntilAsync(long dueTicks, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (dueTicks < NowTicks)
            {
                throw new InvalidOperationException("Manual monotonic clock cannot move backwards.");
            }

            var next = scheduled.Keys.FirstOrDefault(value => value <= dueTicks);
            if (next != 0)
            {
                NowTicks = next;
                var actions = scheduled[next];
                scheduled.Remove(next);
                while (actions.Count != 0)
                {
                    actions.Dequeue()();
                }
            }
            else
            {
                NowTicks = dueTicks;
            }

            return ValueTask.CompletedTask;
        }
    }
}
