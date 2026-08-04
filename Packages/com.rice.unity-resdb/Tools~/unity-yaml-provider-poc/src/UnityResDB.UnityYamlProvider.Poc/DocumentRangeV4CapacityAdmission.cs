using System.Runtime.CompilerServices;
using Microsoft.Win32.SafeHandles;
using Rice.UnityResDB.StableReader;

namespace Rice.UnityResDB.UnityYamlProvider;

internal sealed class DocumentRangeV4CapacityAdmission
{
    public const int WorkerBufferMaximumBytes = 64 * 1024;
    public const int IntegrityBufferMaximumBytes = 64 * 1024;
    public const string AdmittedDecision =
        "ready_for_rollback_and_admission_receipt";
    public const string RejectedDecision = "capacity_admission_rejected";

    private static readonly SemaphoreSlim SessionLease = new(1, 1);

    private readonly IDocumentRangeV4CapacityResourceProbe resourceProbe;

    public DocumentRangeV4CapacityAdmission(
        IDocumentRangeV4CapacityResourceProbe? resourceProbe = null)
    {
        this.resourceProbe = resourceProbe ??
            new DocumentRangeV4SystemCapacityResourceProbe();
    }

    public DocumentRangeV4CapacityAdmissionResult Execute(
        DocumentRangeV4CapacityRequest request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        return new CapacityOperation(resourceProbe, request, cancellationToken).Execute();
    }

    private sealed class CapacityOperation
    {
        private readonly IDocumentRangeV4CapacityResourceProbe resourceProbe;
        private readonly DocumentRangeV4CapacityRequest request;
        private readonly CancellationToken callerCancellation;
        private readonly SessionResourceLedger resources = new();
        private readonly List<WorkerContext> workers = new();
        private readonly List<string> stateHistory = new() { "created", "planned" };
        private readonly object rootFailureGate = new();

        private IntegrityContext? integrity;
        private CancellationTokenSource? deadlineCancellation;
        private CancellationTokenSource? sessionCancellation;
        private ManualResetEventSlim? startGate;
        private Exception? rootFailure;
        private DocumentRangeV4CapacityBudgetReceipt? budget;
        private string? sessionStorageRoot;
        private bool sessionLeaseAcquired;
        private bool sessionLeaseWasAcquired;
        private bool capacityChecked;
        private bool resourcesReserved;
        private bool tasksJoined;
        private bool sessionStorageAcquired;
        private bool budgetAcquired;
        private bool deadlineAcquired;
        private bool cancellationAcquired;
        private bool startGateAcquired;
        private int startGateReleaseCount;
        private int earlyParserStartCount;
        private int activeParserLanes;
        private int maximumConcurrentParserLanes;
        private int cleanupErrorCount;

        public CapacityOperation(
            IDocumentRangeV4CapacityResourceProbe resourceProbe,
            DocumentRangeV4CapacityRequest request,
            CancellationToken callerCancellation)
        {
            this.resourceProbe = resourceProbe;
            this.request = request;
            this.callerCancellation = callerCancellation;
        }

        public DocumentRangeV4CapacityAdmissionResult Execute()
        {
            DocumentRangeV4CapacityException? failure = null;
            var succeeded = false;
            try
            {
                ValidateRequest();
                AcquireSessionLease();
                CheckStructuralCapacity();
                callerCancellation.ThrowIfCancellationRequested();
                ReserveBudgetAndStorage();
                CreateCoordinatorState();
                CreateWorkerContexts();
                CreateIntegrityContext();
                resourcesReserved = true;
                stateHistory.Add("resources_reserved");
                WaitForReadiness();
                stateHistory.Add("workers_ready");
                CommitAdmissionAndReleaseStartGate();
                stateHistory.Add("running");
                JoinAllTasks();
                stateHistory.Add("joined");
                ThrowIfChildFailed();
                VerifySuccessfulExecution();
                succeeded = true;
            }
            catch (OperationCanceledException)
            {
                failure = new DocumentRangeV4CapacityException(
                    DocumentRangeV4CapacityCodes.Cancelled,
                    "Capacity admission was cancelled.");
            }
            catch (DocumentRangeV4CapacityException exception)
            {
                failure = exception;
            }
            catch (Exception exception) when (
                exception is IOException or UnauthorizedAccessException or
                    InvalidOperationException or ObjectDisposedException or
                    OverflowException or ArgumentException)
            {
                failure = new DocumentRangeV4CapacityException(
                    DocumentRangeV4CapacityCodes.ResourceAdmissionFailed,
                    "A required capacity-admission resource could not be reserved.",
                    exception);
            }
            finally
            {
                if (!succeeded)
                {
                    TryCancelSession();
                }
                if (!tasksJoined)
                {
                    JoinAllTasks();
                    if (workers.Any(value => value.Task != null) || integrity?.Task != null)
                    {
                        stateHistory.Add("joined");
                    }
                }
                stateHistory.Add("rollback");
                DisposeAllResources();
                stateHistory.Add("disposed");
            }

            if (!succeeded && failure == null)
            {
                failure = SelectRootFailure() ?? new DocumentRangeV4CapacityException(
                    DocumentRangeV4CapacityCodes.ResourceAdmissionFailed,
                    "Capacity admission failed before the start gate was released.");
            }

            return new DocumentRangeV4CapacityAdmissionResult(
                BuildReceipt(succeeded, failure));
        }

        private void ValidateRequest()
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(request.SourcePath);
            ArgumentException.ThrowIfNullOrWhiteSpace(request.OutputProjectRoot);
            ArgumentException.ThrowIfNullOrWhiteSpace(request.SessionId);
            ArgumentNullException.ThrowIfNull(request.Plan);
            ArgumentNullException.ThrowIfNull(request.ActiveProfile);
            ArgumentNullException.ThrowIfNull(request.LockedSourceHandleIdentity);

            if (request.SessionId is "." or ".." ||
                request.SessionId.Any(value =>
                    !(char.IsAsciiLetterOrDigit(value) || value is '-' or '_' or '.')))
            {
                throw ResourceFailure(
                    "The generated session identifier is not a safe path segment.");
            }

            var plan = request.Plan;
            var active = request.ActiveProfile;
            if (!string.Equals(
                    plan.ContractIdentity,
                    DocumentRangeV4ProfileCodec.ContractIdentity,
                    StringComparison.Ordinal) ||
                !string.Equals(
                    plan.CapabilityRegistryVersion,
                    DocumentRangeV4ProviderCapabilityRegistry.RegistryVersion,
                    StringComparison.Ordinal) ||
                !string.Equals(
                    plan.ConfigurationHash,
                    active.ConfigurationHash,
                    StringComparison.Ordinal) ||
                plan.ProfileEpoch != active.ProfileEpoch ||
                !string.Equals(
                    plan.ProfileId,
                    active.Profile.ProfileId,
                    StringComparison.Ordinal) ||
                plan.ProfileVersion != active.Profile.ProfileVersion ||
                plan.SourceLength != request.LockedSourceHandleIdentity.Length)
            {
                throw ResourceFailure(
                    "The frozen plan does not match the admitted profile and source size.");
            }

            if (plan.Ranges.Count == 0 ||
                plan.Ranges[0].StartByteOffset != 0 ||
                plan.Ranges[^1].EndByteOffsetExclusive != plan.SourceLength)
            {
                throw ResourceFailure(
                    "The frozen plan does not cover the complete source.");
            }
            for (var index = 0; index < plan.Ranges.Count; index++)
            {
                var range = plan.Ranges[index];
                if (range.RangeIndex != index || range.Length <= 0 ||
                    (index > 0 &&
                        plan.Ranges[index - 1].EndByteOffsetExclusive !=
                        range.StartByteOffset))
                {
                    throw ResourceFailure(
                        "The frozen plan contains a non-canonical byte interval.");
                }
            }
        }

        private void AcquireSessionLease()
        {
            if (!SessionLease.Wait(0))
            {
                throw new DocumentRangeV4CapacityException(
                    DocumentRangeV4CapacityCodes.SessionBusy,
                    "Another large parallel session owns process-wide admission.");
            }
            sessionLeaseAcquired = true;
            sessionLeaseWasAcquired = true;
            resources.Acquire("session_lease");
        }

        private void CheckStructuralCapacity()
        {
            capacityChecked = true;
            stateHistory.Add("capacity_checked");
            if (request.Plan.FinalRangeCount >
                DocumentRangeV4ProfileCodec.StructuralLaneLimit)
            {
                throw new DocumentRangeV4CapacityException(
                    DocumentRangeV4CapacityCodes.CapacityExceeded,
                    $"The final plan requires {request.Plan.FinalRangeCount} lanes; " +
                    $"the structural limit is " +
                    $"{DocumentRangeV4ProfileCodec.StructuralLaneLimit}.");
            }
        }

        private void ReserveBudgetAndStorage()
        {
            Inject(
                DocumentRangeV4CapacityFaultPoint.BeforeBudgetReservation,
                DocumentRangeV4CapacityCodes.ResourceAdmissionFailed);
            var profile = request.ActiveProfile.Profile;
            var workerBufferBytes = BoundedBufferBytes(
                profile.PerLaneMemoryReservationBytes,
                WorkerBufferMaximumBytes);
            var integrityBufferBytes = BoundedBufferBytes(
                profile.IntegrityMemoryReservationBytes,
                IntegrityBufferMaximumBytes);
            long laneReservation;
            long sharedReservation;
            long totalReservation;
            long observedWorkingSet;
            long projectedWorkingSet;
            long availableStorage;
            try
            {
                laneReservation = checked(
                    profile.PerLaneMemoryReservationBytes *
                    request.Plan.FinalRangeCount);
                sharedReservation = checked(
                    profile.CoordinatorMemoryReservationBytes +
                    profile.IntegrityMemoryReservationBytes +
                    profile.ReductionMemoryReservationBytes);
                totalReservation = checked(laneReservation + sharedReservation);
                observedWorkingSet = resourceProbe.ObserveWorkingSetBytes();
                projectedWorkingSet = checked(observedWorkingSet + totalReservation);
                sessionStorageRoot = ResolveSessionStorageRoot();
                availableStorage = resourceProbe.ObserveAvailableStorageBytes(
                    sessionStorageRoot);
            }
            catch (Exception exception) when (
                exception is IOException or UnauthorizedAccessException or
                    OverflowException or ArgumentException)
            {
                throw ResourceFailure(
                    "Capacity budget observation failed.",
                    exception);
            }

            budget = new DocumentRangeV4CapacityBudgetReceipt(
                profile.PerLaneMemoryReservationBytes,
                laneReservation,
                profile.CoordinatorMemoryReservationBytes,
                profile.IntegrityMemoryReservationBytes,
                profile.ReductionMemoryReservationBytes,
                sharedReservation,
                totalReservation,
                observedWorkingSet,
                projectedWorkingSet,
                profile.MaximumProcessWorkingSetBytes,
                profile.MaximumSessionSpillBytes,
                availableStorage,
                workerBufferBytes,
                integrityBufferBytes);

            if (observedWorkingSet < 0 || availableStorage < 0 ||
                projectedWorkingSet > profile.MaximumProcessWorkingSetBytes ||
                availableStorage < profile.MaximumSessionSpillBytes)
            {
                throw ResourceFailure(
                    "Working Set or generated-storage headroom is insufficient.");
            }

            resources.Acquire("logical_memory_reservation");
            resources.Acquire("session_spill_reservation");
            budgetAcquired = true;
            Inject(
                DocumentRangeV4CapacityFaultPoint.AfterBudgetReservation,
                DocumentRangeV4CapacityCodes.ResourceAdmissionFailed);
            Inject(
                DocumentRangeV4CapacityFaultPoint.SessionStorage,
                DocumentRangeV4CapacityCodes.ResourceAdmissionFailed);
            Directory.CreateDirectory(sessionStorageRoot);
            resources.Acquire("session_storage");
            sessionStorageAcquired = true;
        }

        private void CreateCoordinatorState()
        {
            Inject(
                DocumentRangeV4CapacityFaultPoint.CoordinatorState,
                DocumentRangeV4CapacityCodes.ResourceAdmissionFailed);
            var deadline = TimeSpan.FromMilliseconds(
                request.ActiveProfile.Profile.DeadlineMilliseconds);
            deadlineCancellation = new CancellationTokenSource(deadline);
            resources.Acquire("deadline_ownership");
            deadlineAcquired = true;
            sessionCancellation = CancellationTokenSource.CreateLinkedTokenSource(
                callerCancellation,
                deadlineCancellation.Token);
            resources.Acquire("shared_cancellation_ownership");
            cancellationAcquired = true;
            startGate = new ManualResetEventSlim(false);
            resources.Acquire("one_shot_start_gate");
            startGateAcquired = true;
        }

        private void CreateWorkerContexts()
        {
            var cancellation = RequiredSessionCancellation();
            for (var index = 0; index < request.Plan.Ranges.Count; index++)
            {
                cancellation.Token.ThrowIfCancellationRequested();
                Inject(
                    DocumentRangeV4CapacityFaultPoint.WorkerContext,
                    DocumentRangeV4CapacityCodes.ResourceAdmissionFailed,
                    index);
                var context = new WorkerContext(index, request.Plan.Ranges[index]);
                context.Resources.Acquire("worker_context");
                context.ContextAcquired = true;
                workers.Add(context);

                InjectWorkerResource(
                    DocumentRangeV4CapacityFaultPoint.WorkerSourceHandle,
                    index);
                var stream = OpenIndependentSourceStream(request.SourcePath);
                context.SetSourceStream(stream);
                RequireLockedIdentity(stream.SafeFileHandle);

                InjectWorkerResource(
                    DocumentRangeV4CapacityFaultPoint.WorkerBuffer,
                    index);
                context.SetBuffer(new byte[RequiredBudget().WorkerBufferBytes]);

                InjectWorkerResource(
                    DocumentRangeV4CapacityFaultPoint.WorkerRangeReader,
                    index);
                context.SetRangeReader(new DocumentRangeV4RangeReaderLease(
                    context.Range,
                    context.RequiredSourceHandle(),
                    context.RequiredBuffer()));

                InjectWorkerResource(
                    DocumentRangeV4CapacityFaultPoint.WorkerParser,
                    index);
                var parser = new YamlDotNetUnitySyntaxParser();
                context.SetParser(parser);

                InjectWorkerResource(
                    DocumentRangeV4CapacityFaultPoint.WorkerProvider,
                    index);
                context.SetProvider(new UnityYamlReferenceProvider(parser));

                InjectWorkerResource(
                    DocumentRangeV4CapacityFaultPoint.WorkerLocalBatch,
                    index);
                context.SetLocalBatch(new DocumentRangeV4LocalBatchOwner());

                InjectWorkerResource(
                    DocumentRangeV4CapacityFaultPoint.WorkerSpillLedger,
                    index);
                var spillDirectory = Path.Combine(
                    RequiredSessionStorageRoot(),
                    $"worker-{index:D2}");
                Directory.CreateDirectory(spillDirectory);
                context.SetSpillLedger(new DocumentRangeV4SpillLedger(
                    WorkerSpillBudget(
                        request.ActiveProfile.Profile.MaximumSessionSpillBytes,
                        request.Plan.FinalRangeCount,
                        index),
                    spillDirectory));

                InjectWorkerResource(
                    DocumentRangeV4CapacityFaultPoint.WorkerLocalResult,
                    index);
                context.SetResultOwner(new DocumentRangeV4LocalResultOwner(index));

                InjectWorkerResource(
                    DocumentRangeV4CapacityFaultPoint.WorkerCancellationRegistration,
                    index);
                context.SetCancellationOwner(
                    new CancellationRegistrationOwner(cancellation.Token));

                InjectWorkerResource(
                    DocumentRangeV4CapacityFaultPoint.WorkerTerminalReceipt,
                    index);
                context.SetTerminalReceipt(new DocumentRangeV4TerminalReceiptSlot(index));
                context.SetLane(new DocumentRangeV4WorkerLane(
                    index,
                    context.Range,
                    context.RequiredSourceHandle(),
                    context.RequiredRangeReader(),
                    context.RequiredParser(),
                    context.RequiredProvider(),
                    context.RequiredBuffer(),
                    context.RequiredLocalBatch(),
                    context.RequiredSpillLedger(),
                    context.RequiredResultOwner(),
                    context.Resources));

                InjectWorkerResource(
                    DocumentRangeV4CapacityFaultPoint.WorkerTask,
                    index);
                var task = new Task(
                    () => RunWorker(context),
                    CancellationToken.None,
                    TaskCreationOptions.LongRunning);
                context.SetTask(task);
                task.Start(TaskScheduler.Default);
            }
        }

        private void CreateIntegrityContext()
        {
            RequiredSessionCancellation().Token.ThrowIfCancellationRequested();
            Inject(
                DocumentRangeV4CapacityFaultPoint.IntegrityContext,
                DocumentRangeV4CapacityCodes.ResourceAdmissionFailed);
            var context = new IntegrityContext();
            context.Resources.Acquire("integrity_context");
            context.ContextAcquired = true;
            integrity = context;

            Inject(
                DocumentRangeV4CapacityFaultPoint.IntegritySourceHandle,
                DocumentRangeV4CapacityCodes.ResourceAdmissionFailed);
            var stream = OpenIndependentSourceStream(request.SourcePath);
            context.SetSourceStream(stream);
            RequireLockedIdentity(stream.SafeFileHandle);

            Inject(
                DocumentRangeV4CapacityFaultPoint.IntegrityBuffer,
                DocumentRangeV4CapacityCodes.ResourceAdmissionFailed);
            context.SetBuffer(new byte[RequiredBudget().IntegrityBufferBytes]);

            Inject(
                DocumentRangeV4CapacityFaultPoint.IntegrityCancellationRegistration,
                DocumentRangeV4CapacityCodes.ResourceAdmissionFailed);
            context.SetCancellationOwner(new CancellationRegistrationOwner(
                RequiredSessionCancellation().Token));

            Inject(
                DocumentRangeV4CapacityFaultPoint.IntegrityTerminalReceipt,
                DocumentRangeV4CapacityCodes.ResourceAdmissionFailed);
            context.SetTerminalReceipt(new DocumentRangeV4TerminalReceiptSlot(-1));
            context.SetLane(new DocumentRangeV4IntegrityLane(
                context.RequiredSourceHandle(),
                context.RequiredBuffer(),
                context.Resources));

            Inject(
                DocumentRangeV4CapacityFaultPoint.IntegrityTask,
                DocumentRangeV4CapacityCodes.ResourceAdmissionFailed);
            var task = new Task(
                () => RunIntegrity(context),
                CancellationToken.None,
                TaskCreationOptions.LongRunning);
            context.SetTask(task);
            task.Start(TaskScheduler.Default);
        }

        private void WaitForReadiness()
        {
            var readiness = workers.Select(value => value.ReadySignal.Task)
                .Append(RequiredIntegrity().ReadySignal.Task)
                .ToArray();
            try
            {
                Task.WhenAll(readiness).GetAwaiter().GetResult();
            }
            catch (Exception exception)
            {
                var failure = SelectRootFailure();
                if (failure != null)
                {
                    throw failure;
                }
                if (RequiredSessionCancellation().IsCancellationRequested)
                {
                    throw new OperationCanceledException(
                        RequiredSessionCancellation().Token);
                }
                throw new DocumentRangeV4CapacityException(
                    DocumentRangeV4CapacityCodes.WorkerStartFailed,
                    "A worker or integrity context failed before the ready barrier.",
                    exception);
            }

            if (workers.Count != request.Plan.FinalRangeCount ||
                workers.Any(value => !value.Ready) ||
                !RequiredIntegrity().Ready)
            {
                throw new DocumentRangeV4CapacityException(
                    DocumentRangeV4CapacityCodes.WorkerStartFailed,
                    "Not every admitted context reached the ready barrier.");
            }
        }

        // HIGH-RISK INVARIANT: Do not release the Parser start gate until the immutable
        // plan is within the 32-lane cap, every resource reservation has succeeded, and
        // every worker plus the integrity context is ready. Any failure must join and
        // dispose all created contexts, commit zero Facts, and preserve the active
        // generation.
        private void CommitAdmissionAndReleaseStartGate()
        {
            Inject(
                DocumentRangeV4CapacityFaultPoint.BeforeStartGateRelease,
                DocumentRangeV4CapacityCodes.WorkerStartFailed);
            if (!sessionLeaseAcquired || !capacityChecked || !resourcesReserved ||
                request.Plan.FinalRangeCount >
                    DocumentRangeV4ProfileCodec.StructuralLaneLimit ||
                workers.Count != request.Plan.FinalRangeCount ||
                workers.Any(value => !value.Ready) ||
                integrity is not { Ready: true })
            {
                throw new DocumentRangeV4CapacityException(
                    DocumentRangeV4CapacityCodes.StartGateViolation,
                    "The start gate release preconditions were not satisfied.");
            }
            if (Interlocked.CompareExchange(ref startGateReleaseCount, 1, 0) != 0)
            {
                throw new DocumentRangeV4CapacityException(
                    DocumentRangeV4CapacityCodes.StartGateViolation,
                    "The one-shot Parser start gate was released more than once.");
            }

            stateHistory.Add("start_gate_released");
            RequiredStartGate().Set();
            request.Hooks?.OnStartGateReleased?.Invoke();
        }

        private void RunWorker(WorkerContext context)
        {
            try
            {
                context.ManagedThreadId = Environment.CurrentManagedThreadId;
                Inject(
                    DocumentRangeV4CapacityFaultPoint.WorkerReadiness,
                    DocumentRangeV4CapacityCodes.WorkerStartFailed,
                    context.WorkerIndex);
                request.Hooks?.OnWorkerReady?.Invoke(context.OwnershipSnapshot());
                context.Ready = true;
                context.ReadySignal.TrySetResult();

                RequiredStartGate().Wait(RequiredSessionCancellation().Token);
                if (Volatile.Read(ref startGateReleaseCount) != 1 || !context.Ready)
                {
                    Interlocked.Increment(ref earlyParserStartCount);
                    throw new DocumentRangeV4CapacityException(
                        DocumentRangeV4CapacityCodes.StartGateViolation,
                        "A Parser lane crossed the start gate before admission committed.");
                }

                context.ParserStarted = true;
                var active = Interlocked.Increment(ref activeParserLanes);
                RecordMaximum(ref maximumConcurrentParserLanes, active);
                try
                {
                    request.Hooks?.RunParser?.Invoke(
                        context.RequiredLane(),
                        RequiredSessionCancellation().Token);
                    context.Completed = true;
                }
                finally
                {
                    Interlocked.Decrement(ref activeParserLanes);
                }
            }
            catch (OperationCanceledException)
            {
                context.Cancelled = true;
                context.ReadySignal.TrySetCanceled();
            }
            catch (Exception exception)
            {
                context.Failed = true;
                var failure = exception as DocumentRangeV4CapacityException ??
                    new DocumentRangeV4CapacityException(
                        context.ParserStarted
                            ? DocumentRangeV4CapacityCodes.WorkerExecutionFailed
                            : DocumentRangeV4CapacityCodes.WorkerStartFailed,
                        context.ParserStarted
                            ? "A Parser lane failed after the start gate was released."
                            : "A worker failed before the ready barrier.",
                        exception);
                context.Failure = failure;
                CaptureRootFailure(failure);
                context.ReadySignal.TrySetException(failure);
                TryCancelSession();
            }
        }

        private void RunIntegrity(IntegrityContext context)
        {
            try
            {
                context.ManagedThreadId = Environment.CurrentManagedThreadId;
                Inject(
                    DocumentRangeV4CapacityFaultPoint.IntegrityReadiness,
                    DocumentRangeV4CapacityCodes.WorkerStartFailed);
                context.Ready = true;
                context.ReadySignal.TrySetResult();

                RequiredStartGate().Wait(RequiredSessionCancellation().Token);
                if (Volatile.Read(ref startGateReleaseCount) != 1 || !context.Ready)
                {
                    throw new DocumentRangeV4CapacityException(
                        DocumentRangeV4CapacityCodes.StartGateViolation,
                        "The integrity lane crossed the start gate before admission committed.");
                }
                context.Started = true;
                request.Hooks?.RunIntegrity?.Invoke(
                    context.RequiredLane(),
                    RequiredSessionCancellation().Token);
                context.Completed = true;
            }
            catch (OperationCanceledException)
            {
                context.Cancelled = true;
                context.ReadySignal.TrySetCanceled();
            }
            catch (Exception exception)
            {
                context.Failed = true;
                var failure = exception as DocumentRangeV4CapacityException ??
                    new DocumentRangeV4CapacityException(
                        context.Started
                            ? DocumentRangeV4CapacityCodes.WorkerExecutionFailed
                            : DocumentRangeV4CapacityCodes.WorkerStartFailed,
                        context.Started
                            ? "The integrity lane failed after the start gate was released."
                            : "The integrity lane failed before the ready barrier.",
                        exception);
                context.Failure = failure;
                CaptureRootFailure(failure);
                context.ReadySignal.TrySetException(failure);
                TryCancelSession();
            }
        }

        private void JoinAllTasks()
        {
            foreach (var worker in workers)
            {
                Join(worker.Task, () => worker.Joined = true);
            }
            if (integrity != null)
            {
                Join(integrity.Task, () => integrity.Joined = true);
            }
            tasksJoined = true;
        }

        private void Join(Task? task, Action markJoined)
        {
            if (task == null)
            {
                return;
            }
            try
            {
                task.GetAwaiter().GetResult();
                markJoined();
            }
            catch (Exception exception)
            {
                cleanupErrorCount++;
                CaptureRootFailure(new DocumentRangeV4CapacityException(
                    DocumentRangeV4CapacityCodes.WorkerExecutionFailed,
                    "An admitted child task could not be joined cleanly.",
                    exception));
            }
        }

        private void ThrowIfChildFailed()
        {
            var failure = SelectRootFailure();
            if (failure != null)
            {
                throw failure;
            }
            if (callerCancellation.IsCancellationRequested ||
                RequiredSessionCancellation().IsCancellationRequested)
            {
                throw new OperationCanceledException();
            }
        }

        private void VerifySuccessfulExecution()
        {
            if (startGateReleaseCount != 1 || earlyParserStartCount != 0 ||
                workers.Count(value => value.ParserStarted) != workers.Count ||
                workers.Any(value => !value.Completed || value.Failed || value.Cancelled) ||
                integrity is not
                {
                    Started: true,
                    Completed: true,
                    Failed: false,
                    Cancelled: false
                })
            {
                throw new DocumentRangeV4CapacityException(
                    DocumentRangeV4CapacityCodes.StartGateViolation,
                    "The admitted contexts did not obey the one-shot start gate.");
            }
        }

        private void DisposeAllResources()
        {
            foreach (var worker in workers)
            {
                TryCleanup(worker.Dispose);
            }
            if (integrity != null)
            {
                TryCleanup(integrity.Dispose);
            }

            if (startGate != null)
            {
                TryCleanup(startGate.Dispose);
                if (startGateAcquired)
                {
                    TryRelease(resources, "one_shot_start_gate");
                    startGateAcquired = false;
                }
            }
            if (sessionCancellation != null)
            {
                TryCleanup(sessionCancellation.Dispose);
                if (cancellationAcquired)
                {
                    TryRelease(resources, "shared_cancellation_ownership");
                    cancellationAcquired = false;
                }
            }
            if (deadlineCancellation != null)
            {
                TryCleanup(deadlineCancellation.Dispose);
                if (deadlineAcquired)
                {
                    TryRelease(resources, "deadline_ownership");
                    deadlineAcquired = false;
                }
            }

            if (sessionStorageRoot != null && Directory.Exists(sessionStorageRoot))
            {
                TryCleanup(() => Directory.Delete(sessionStorageRoot, recursive: true));
            }
            if (sessionStorageAcquired)
            {
                TryRelease(resources, "session_storage");
                sessionStorageAcquired = false;
            }
            if (budgetAcquired)
            {
                TryRelease(resources, "session_spill_reservation");
                TryRelease(resources, "logical_memory_reservation");
                budgetAcquired = false;
            }
            if (sessionLeaseAcquired)
            {
                TryRelease(resources, "session_lease");
                SessionLease.Release();
                sessionLeaseAcquired = false;
            }
        }

        private DocumentRangeV4CapacityAdmissionReceipt BuildReceipt(
            bool success,
            DocumentRangeV4CapacityException? failure)
        {
            var workerReceipts = workers
                .OrderBy(value => value.WorkerIndex)
                .Select(value => value.Receipt())
                .ToArray();
            var integrityReceipt = integrity?.Receipt() ??
                new DocumentRangeV4CapacityIntegrityReceipt(
                    Created: false,
                    Ready: false,
                    Started: false,
                    Completed: false,
                    Cancelled: false,
                    Failed: false,
                    Joined: false,
                    Disposed: false,
                    ManagedThreadId: 0,
                    SourceHandleOwnerId: string.Empty,
                    BufferOwnerId: string.Empty,
                    ResourceLedgerOwnerId: string.Empty,
                    new SessionResourceReceipt(Array.Empty<SessionResourceCount>()));
            return new DocumentRangeV4CapacityAdmissionReceipt(
                success,
                success ? AdmittedDecision : RejectedDecision,
                failure?.Code,
                failure?.Message,
                request.Plan.ContractIdentity,
                request.Plan.CapabilityRegistryVersion,
                request.Plan.ProviderKind,
                request.Plan.ProfileId,
                request.Plan.ProfileVersion,
                request.Plan.ConfigurationHash,
                request.Plan.ProfileEpoch,
                request.Plan.EngineBinaryHash,
                request.Plan.PlanIdentity,
                request.Plan.SourceLength,
                request.ActiveProfile.Profile.TargetRangeBytes,
                request.Plan.PlanningRangeEstimate,
                request.Plan.FinalRangeCount,
                DocumentRangeV4ProfileCodec.StructuralLaneLimit,
                budget,
                SessionLeaseAcquired: sessionLeaseWasAcquired,
                capacityChecked,
                resourcesReserved,
                workers.Count,
                workers.Count(value => value.Task != null),
                workers.Count(value => value.Ready),
                workers.Count(value => value.ParserStarted),
                workers.Count(value => value.Completed),
                workers.Count(value => value.Cancelled),
                workers.Count(value => value.Failed),
                workers.Count(value => value.Joined),
                workers.Count(value => value.Disposed),
                startGateReleaseCount,
                earlyParserStartCount,
                maximumConcurrentParserLanes,
                workerReceipts.Select(value => value.ManagedThreadId)
                    .Where(value => value != 0)
                    .Distinct()
                    .Count(),
                UniqueCount(workers.Select(value => value.SourceHandleOwner)),
                UniqueCount(workers.Select(value => value.RangeReaderOwner)),
                UniqueCount(workers.Select(value => value.ParserOwner)),
                UniqueCount(workers.Select(value => value.ProviderOwner)),
                UniqueCount(workers.Select(value => value.BufferOwner)),
                UniqueCount(workers.Select(value => value.LocalBatchOwner)),
                UniqueCount(workers.Select(value => value.SpillLedgerOwner)),
                UniqueCount(workers.Select(value => value.ResultOwner)),
                UniqueCount(workers.Select(value => (object?)value.Resources)),
                integrityReceipt,
                SharedDataPathQueueCount: 0,
                SharedDataPathAggregatorCount: 0,
                SharedDataPathParserCount: 0,
                SharedDataPathProviderCount: 0,
                SharedDataPathStreamCount: 0,
                SharedDataPathBufferCount: 0,
                SharedDataPathBatchCount: 0,
                SharedDataPathSpillCount: 0,
                SharedDataPathLockCount: 0,
                SharedDataPathSemaphoreCount: 0,
                PeerWaitCount: 0,
                LaneClampCount: 0,
                FallbackCount: 0,
                PlanMutationCount: 0,
                CommittedFactCount: 0,
                ActiveGenerationPreserved: true,
                FreshnessFailureExposed: !success,
                OutstandingGeneratedArtifactCount: CountOutstandingArtifacts(),
                cleanupErrorCount,
                stateHistory.ToArray(),
                workerReceipts,
                resources.Snapshot());
        }

        private string ResolveSessionStorageRoot()
        {
            var generatedRoot = Path.GetFullPath(Path.Combine(
                request.OutputProjectRoot,
                "Library",
                "ResDB"));
            var sessionsRoot = Path.GetFullPath(Path.Combine(
                generatedRoot,
                "poc",
                "unity-yaml-provider-v1",
                "document-range-v4",
                "capacity-admission",
                "sessions"));
            var resolved = Path.GetFullPath(Path.Combine(sessionsRoot, request.SessionId));
            if (!resolved.StartsWith(
                sessionsRoot.TrimEnd(Path.DirectorySeparatorChar) +
                    Path.DirectorySeparatorChar,
                StringComparison.OrdinalIgnoreCase))
            {
                throw ResourceFailure(
                    "The generated capacity-admission path escaped its owned root.");
            }
            return resolved;
        }

        private int CountOutstandingArtifacts()
        {
            if (sessionStorageRoot == null || !Directory.Exists(sessionStorageRoot))
            {
                return 0;
            }
            try
            {
                return checked(1 + Directory.EnumerateFileSystemEntries(
                    sessionStorageRoot,
                    "*",
                    SearchOption.AllDirectories).Count());
            }
            catch
            {
                return 1;
            }
        }

        private void RequireLockedIdentity(SafeFileHandle handle)
        {
            FileSignature observed;
            try
            {
                observed = WindowsFileIdentity.CaptureHandle(handle);
            }
            catch (Exception exception) when (
                exception is IOException or UnauthorizedAccessException or
                    WeakIdentityUnavailableException)
            {
                throw ResourceFailure(
                    "An independent source handle identity could not be captured.",
                    exception);
            }
            if (!observed.EquivalentTo(request.LockedSourceHandleIdentity))
            {
                throw ResourceFailure(
                    "An independent source handle did not match the locked identity.");
            }
        }

        private static FileStream OpenIndependentSourceStream(string path)
        {
            return new FileStream(
                path,
                FileMode.Open,
                FileAccess.Read,
                FileShare.ReadWrite | FileShare.Delete,
                bufferSize: 1,
                FileOptions.RandomAccess);
        }

        private void InjectWorkerResource(
            DocumentRangeV4CapacityFaultPoint point,
            int workerIndex)
        {
            Inject(
                point,
                DocumentRangeV4CapacityCodes.ResourceAdmissionFailed,
                workerIndex);
        }

        private void Inject(
            DocumentRangeV4CapacityFaultPoint point,
            string code,
            int? workerIndex = null)
        {
            if (request.FaultInjection?.Matches(point, workerIndex) == true)
            {
                var location = workerIndex == null
                    ? point.ToString()
                    : $"{point} for worker {workerIndex.Value}";
                throw new DocumentRangeV4CapacityException(
                    code,
                    $"Injected capacity-admission fault at {location}.");
            }
        }

        private void CaptureRootFailure(DocumentRangeV4CapacityException failure)
        {
            lock (rootFailureGate)
            {
                rootFailure ??= failure;
            }
        }

        private DocumentRangeV4CapacityException? SelectRootFailure()
        {
            lock (rootFailureGate)
            {
                return rootFailure as DocumentRangeV4CapacityException;
            }
        }

        private void TryCancelSession()
        {
            try
            {
                sessionCancellation?.Cancel();
            }
            catch (ObjectDisposedException)
            {
            }
        }

        private void TryCleanup(Action cleanup)
        {
            try
            {
                cleanup();
            }
            catch
            {
                cleanupErrorCount++;
            }
        }

        private void TryRelease(SessionResourceLedger ledger, string name)
        {
            try
            {
                ledger.Release(name);
            }
            catch
            {
                cleanupErrorCount++;
            }
        }

        private DocumentRangeV4CapacityBudgetReceipt RequiredBudget()
        {
            return budget ?? throw ResourceFailure(
                "Capacity budget ownership is unavailable.");
        }

        private CancellationTokenSource RequiredSessionCancellation()
        {
            return sessionCancellation ?? throw ResourceFailure(
                "Shared cancellation ownership is unavailable.");
        }

        private ManualResetEventSlim RequiredStartGate()
        {
            return startGate ?? throw ResourceFailure(
                "The one-shot start gate is unavailable.");
        }

        private IntegrityContext RequiredIntegrity()
        {
            return integrity ?? throw ResourceFailure(
                "The integrity context is unavailable.");
        }

        private string RequiredSessionStorageRoot()
        {
            return sessionStorageRoot ?? throw ResourceFailure(
                "Generated session storage ownership is unavailable.");
        }

        private static DocumentRangeV4CapacityException ResourceFailure(
            string message,
            Exception? innerException = null)
        {
            return new DocumentRangeV4CapacityException(
                DocumentRangeV4CapacityCodes.ResourceAdmissionFailed,
                message,
                innerException);
        }

        private static int BoundedBufferBytes(long reservationBytes, int maximumBytes)
        {
            if (reservationBytes <= 0)
            {
                throw ResourceFailure("A buffer reservation must be positive.");
            }
            return checked((int)Math.Min(reservationBytes, maximumBytes));
        }

        private static long WorkerSpillBudget(long totalBytes, int count, int index)
        {
            var quotient = totalBytes / count;
            var remainder = totalBytes % count;
            return checked(quotient + (index < remainder ? 1 : 0));
        }

        private static int UniqueCount(IEnumerable<object?> values)
        {
            return values.Where(value => value != null)
                .Cast<object>()
                .Distinct(ReferenceEqualityComparer.Instance)
                .Count();
        }

        private static void RecordMaximum(ref int destination, int candidate)
        {
            while (true)
            {
                var current = Volatile.Read(ref destination);
                if (candidate <= current ||
                    Interlocked.CompareExchange(ref destination, candidate, current) == current)
                {
                    return;
                }
            }
        }
    }

    private sealed class CancellationRegistrationOwner : IDisposable
    {
        private CancellationTokenRegistration registration;
        private bool disposed;

        public CancellationRegistrationOwner(CancellationToken cancellationToken)
        {
            registration = cancellationToken.Register(static () => { });
        }

        public void Dispose()
        {
            if (!disposed)
            {
                registration.Dispose();
                disposed = true;
            }
        }
    }

    private sealed class WorkerContext : IDisposable
    {
        private FileStream? sourceStream;
        private SafeFileHandle? sourceHandle;
        private DocumentRangeV4RangeReaderLease? rangeReader;
        private YamlDotNetUnitySyntaxParser? parser;
        private UnityYamlReferenceProvider? provider;
        private byte[]? buffer;
        private DocumentRangeV4LocalBatchOwner? localBatch;
        private DocumentRangeV4SpillLedger? spillLedger;
        private DocumentRangeV4LocalResultOwner? resultOwner;
        private CancellationRegistrationOwner? cancellationOwner;
        private DocumentRangeV4TerminalReceiptSlot? terminalReceipt;
        private DocumentRangeV4WorkerLane? lane;

        public WorkerContext(int workerIndex, DocumentRangeV4PlannedRange range)
        {
            WorkerIndex = workerIndex;
            Range = range;
        }

        public int WorkerIndex { get; }
        public DocumentRangeV4PlannedRange Range { get; }
        public SessionResourceLedger Resources { get; } = new();
        public TaskCompletionSource ReadySignal { get; } = new(
            TaskCreationOptions.RunContinuationsAsynchronously);
        public Task? Task { get; private set; }
        public bool ContextAcquired { get; set; }
        public bool Ready { get; set; }
        public bool ParserStarted { get; set; }
        public bool Completed { get; set; }
        public bool Cancelled { get; set; }
        public bool Failed { get; set; }
        public bool Joined { get; set; }
        public bool Disposed { get; private set; }
        public int ManagedThreadId { get; set; }
        public Exception? Failure { get; set; }

        public object? SourceHandleOwner => sourceHandle;
        public object? RangeReaderOwner => rangeReader;
        public object? ParserOwner => parser;
        public object? ProviderOwner => provider;
        public object? BufferOwner => buffer;
        public object? LocalBatchOwner => localBatch;
        public object? SpillLedgerOwner => spillLedger;
        public object? ResultOwner => resultOwner;

        public void SetSourceStream(FileStream value)
        {
            sourceStream = value;
            sourceHandle = value.SafeFileHandle;
            Resources.Acquire("source_stream");
            Resources.Acquire("source_handle");
        }

        public void SetRangeReader(DocumentRangeV4RangeReaderLease value)
        {
            rangeReader = value;
            Resources.Acquire("range_reader");
        }

        public void SetParser(YamlDotNetUnitySyntaxParser value)
        {
            parser = value;
            Resources.Acquire("parser");
        }

        public void SetProvider(UnityYamlReferenceProvider value)
        {
            provider = value;
            Resources.Acquire("provider");
        }

        public void SetBuffer(byte[] value)
        {
            buffer = value;
            Resources.Acquire("buffer");
        }

        public void SetLocalBatch(DocumentRangeV4LocalBatchOwner value)
        {
            localBatch = value;
            Resources.Acquire("local_batch");
        }

        public void SetSpillLedger(DocumentRangeV4SpillLedger value)
        {
            spillLedger = value;
            Resources.Acquire("spill_ledger");
        }

        public void SetResultOwner(DocumentRangeV4LocalResultOwner value)
        {
            resultOwner = value;
            Resources.Acquire("local_result");
        }

        public void SetCancellationOwner(CancellationRegistrationOwner value)
        {
            cancellationOwner = value;
            Resources.Acquire("cancellation_registration");
        }

        public void SetTerminalReceipt(DocumentRangeV4TerminalReceiptSlot value)
        {
            terminalReceipt = value;
            Resources.Acquire("terminal_receipt");
        }

        public void SetLane(DocumentRangeV4WorkerLane value)
        {
            lane = value;
        }

        public void SetTask(Task value)
        {
            Task = value;
            Resources.Acquire("worker_task");
        }

        public SafeFileHandle RequiredSourceHandle() =>
            sourceHandle ?? throw Missing("source handle");
        public DocumentRangeV4RangeReaderLease RequiredRangeReader() =>
            rangeReader ?? throw Missing("range reader");
        public YamlDotNetUnitySyntaxParser RequiredParser() =>
            parser ?? throw Missing("Parser");
        public UnityYamlReferenceProvider RequiredProvider() =>
            provider ?? throw Missing("Provider");
        public byte[] RequiredBuffer() => buffer ?? throw Missing("buffer");
        public DocumentRangeV4LocalBatchOwner RequiredLocalBatch() =>
            localBatch ?? throw Missing("local batch");
        public DocumentRangeV4SpillLedger RequiredSpillLedger() =>
            spillLedger ?? throw Missing("spill ledger");
        public DocumentRangeV4LocalResultOwner RequiredResultOwner() =>
            resultOwner ?? throw Missing("local result");
        public DocumentRangeV4WorkerLane RequiredLane() =>
            lane ?? throw Missing("lane view");

        public DocumentRangeV4WorkerOwnershipSnapshot OwnershipSnapshot()
        {
            return new DocumentRangeV4WorkerOwnershipSnapshot(
                WorkerIndex,
                Range,
                sourceStream ?? throw Missing("source stream"),
                RequiredSourceHandle(),
                RequiredRangeReader(),
                RequiredParser(),
                RequiredProvider(),
                RequiredBuffer(),
                RequiredLocalBatch(),
                RequiredSpillLedger(),
                RequiredResultOwner(),
                cancellationOwner ?? throw Missing("cancellation registration"),
                terminalReceipt ?? throw Missing("terminal receipt"),
                Resources);
        }

        public DocumentRangeV4CapacityWorkerReceipt Receipt()
        {
            return new DocumentRangeV4CapacityWorkerReceipt(
                WorkerIndex,
                Range.StartByteOffset,
                Range.EndByteOffsetExclusive,
                Ready,
                ParserStarted,
                Completed,
                Cancelled,
                Failed,
                Joined,
                Disposed,
                ManagedThreadId,
                Identity(sourceHandle),
                Identity(rangeReader),
                Identity(parser),
                Identity(provider),
                Identity(buffer),
                Identity(localBatch),
                Identity(spillLedger),
                Identity(resultOwner),
                Identity(Resources),
                PeerWaitCount: 0,
                SharedQueueCount: 0,
                Resources.Snapshot());
        }

        public void Dispose()
        {
            if (Disposed)
            {
                return;
            }
            if (Task is { IsCompleted: true })
            {
                Task.Dispose();
                Resources.Release("worker_task");
            }
            cancellationOwner?.Dispose();
            if (cancellationOwner != null)
            {
                Resources.Release("cancellation_registration");
            }
            if (terminalReceipt != null)
            {
                Resources.Release("terminal_receipt");
            }
            if (resultOwner != null)
            {
                Resources.Release("local_result");
            }
            if (spillLedger != null)
            {
                Resources.Release("spill_ledger");
            }
            if (localBatch != null)
            {
                localBatch.Clear();
                Resources.Release("local_batch");
            }
            if (provider != null)
            {
                Resources.Release("provider");
            }
            if (parser != null)
            {
                Resources.Release("parser");
            }
            if (rangeReader != null)
            {
                Resources.Release("range_reader");
            }
            if (buffer != null)
            {
                Array.Clear(buffer);
                Resources.Release("buffer");
            }
            if (sourceHandle != null)
            {
                Resources.Release("source_handle");
            }
            if (sourceStream != null)
            {
                sourceStream.Dispose();
                Resources.Release("source_stream");
            }
            if (ContextAcquired)
            {
                Resources.Release("worker_context");
            }
            Disposed = true;
        }

        private static DocumentRangeV4CapacityException Missing(string resource)
        {
            return new DocumentRangeV4CapacityException(
                DocumentRangeV4CapacityCodes.ResourceAdmissionFailed,
                $"Worker-local {resource} ownership is unavailable.");
        }
    }

    private sealed class IntegrityContext : IDisposable
    {
        private FileStream? sourceStream;
        private SafeFileHandle? sourceHandle;
        private byte[]? buffer;
        private CancellationRegistrationOwner? cancellationOwner;
        private DocumentRangeV4TerminalReceiptSlot? terminalReceipt;
        private DocumentRangeV4IntegrityLane? lane;

        public SessionResourceLedger Resources { get; } = new();
        public TaskCompletionSource ReadySignal { get; } = new(
            TaskCreationOptions.RunContinuationsAsynchronously);
        public Task? Task { get; private set; }
        public bool ContextAcquired { get; set; }
        public bool Ready { get; set; }
        public bool Started { get; set; }
        public bool Completed { get; set; }
        public bool Cancelled { get; set; }
        public bool Failed { get; set; }
        public bool Joined { get; set; }
        public bool Disposed { get; private set; }
        public int ManagedThreadId { get; set; }
        public Exception? Failure { get; set; }

        public void SetSourceStream(FileStream value)
        {
            sourceStream = value;
            sourceHandle = value.SafeFileHandle;
            Resources.Acquire("source_stream");
            Resources.Acquire("source_handle");
        }

        public void SetBuffer(byte[] value)
        {
            buffer = value;
            Resources.Acquire("buffer");
        }

        public void SetCancellationOwner(CancellationRegistrationOwner value)
        {
            cancellationOwner = value;
            Resources.Acquire("cancellation_registration");
        }

        public void SetTerminalReceipt(DocumentRangeV4TerminalReceiptSlot value)
        {
            terminalReceipt = value;
            Resources.Acquire("terminal_receipt");
        }

        public void SetLane(DocumentRangeV4IntegrityLane value)
        {
            lane = value;
        }

        public void SetTask(Task value)
        {
            Task = value;
            Resources.Acquire("integrity_task");
        }

        public SafeFileHandle RequiredSourceHandle() =>
            sourceHandle ?? throw Missing("source handle");
        public byte[] RequiredBuffer() => buffer ?? throw Missing("buffer");
        public DocumentRangeV4IntegrityLane RequiredLane() =>
            lane ?? throw Missing("lane view");

        public DocumentRangeV4CapacityIntegrityReceipt Receipt()
        {
            return new DocumentRangeV4CapacityIntegrityReceipt(
                Created: true,
                Ready,
                Started,
                Completed,
                Cancelled,
                Failed,
                Joined,
                Disposed,
                ManagedThreadId,
                Identity(sourceHandle),
                Identity(buffer),
                Identity(Resources),
                Resources.Snapshot());
        }

        public void Dispose()
        {
            if (Disposed)
            {
                return;
            }
            if (Task is { IsCompleted: true })
            {
                Task.Dispose();
                Resources.Release("integrity_task");
            }
            cancellationOwner?.Dispose();
            if (cancellationOwner != null)
            {
                Resources.Release("cancellation_registration");
            }
            if (terminalReceipt != null)
            {
                Resources.Release("terminal_receipt");
            }
            if (buffer != null)
            {
                Array.Clear(buffer);
                Resources.Release("buffer");
            }
            if (sourceHandle != null)
            {
                Resources.Release("source_handle");
            }
            if (sourceStream != null)
            {
                sourceStream.Dispose();
                Resources.Release("source_stream");
            }
            if (ContextAcquired)
            {
                Resources.Release("integrity_context");
            }
            Disposed = true;
        }

        private static DocumentRangeV4CapacityException Missing(string resource)
        {
            return new DocumentRangeV4CapacityException(
                DocumentRangeV4CapacityCodes.ResourceAdmissionFailed,
                $"Integrity-local {resource} ownership is unavailable.");
        }
    }

    private static string Identity(object? value)
    {
        return value == null
            ? string.Empty
            : $"{value.GetType().Name}:" +
                RuntimeHelpers.GetHashCode(value).ToString("x8");
    }
}
