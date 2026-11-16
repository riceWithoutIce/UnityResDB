#nullable disable

using System;
using System.Globalization;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;

namespace RiceWithoutIce.UnityResDB.Editor
{
    internal sealed class UnityResDBProjectWindow : EditorWindow
    {
        private const double RefreshIntervalSeconds = 0.5d;

        private static readonly string[] TabNames =
        {
            "Setup", "Index", "Status", "MCP", "Query"
        };

        private UnityResDBExternalControlStore controlStore;
        private UnityResDBParallelSettingsStore parallelSettingsStore;
        private UnityResDBProductionExecutionProfileStore executionProfileStore;
        private UnityResDBCodexMcpRegistrationStore mcpStore;
        private UnityResDBExternalProjectConfiguration configuration;
        private UnityResDBParallelSettingsSnapshot parallelSettingsActive;
        private UnityResDBParallelSettingsDraft parallelSettingsDraft;
        private UnityResDBParallelSettingsValidation parallelSettingsValidation;
        private UnityResDBExternalServiceStatus serviceStatus;
        private UnityResDBProjectRuntime projectRuntime;
        private UnityResDBCodexMcpRegistrationSnapshot mcpRegistration;
        private UnityResDBExternalCommand indexRequest;
        private UnityResDBExternalCommand indexClaim;
        private UnityResDBExternalCommand runControlRequest;
        private UnityResDBExternalCommand cancelRequest;
        private UnityResDBProductionExecutionProfileIdentity activeExecutionProfile;
        private UnityResDBProductionExecutionProfileActivationRequest executionProfileRequest;
        private UnityResDBProductionExecutionProfileActivationRequest executionProfileClaim;
        private UnityResDBProductionExecutionProfileActivationAck executionProfileAck;
        private string configurationError;
        private string statusError;
        private string requestError;
        private string runtimeError;
        private string mcpError;
        private string parallelSettingsProjectId;
        private string parallelSettingsRepairProjectId;
        private string parallelSettingsError;
        private string executionProfileError;
        private string observationProducerEpoch;
        private string observationProducerState;
        private string observationRecoverySummary;
        private string observationRecoveryError;
        private bool observationRecoveryPending;
        private string actionMessage;
        private bool actionFailed;
        private bool parallelSettingsAdvancedExpanded;
        private bool parallelSettingsDraftDirty;
        private bool executionProfileAdvancedExpanded;
        private bool setupAdvancedExpanded;
        private UnityResDBProjectBindingScopePreview scopeTransitionPreview;
        private bool serviceRetryAcknowledged;
        private string fullRebuildStopBudgetSeconds = string.Empty;
        private int selectedExecutionProfileIndex = -1;
        private static readonly string[] QueryModes =
        {
            "Resource Base", "Search Base", "Direct references", "Reverse references"
        };
        private int queryMode;
        private int queryTypeFilter;
        private int queryLimit = 50;
        private string querySearch = string.Empty;
        private string queryNextCursor;
        private string queryGeneration;
        private string queryRequestedCursor;
        private bool queryPendingPage;
        private bool queryStatusOnly;
        private string queryMembers = string.Empty;
        private bool queryRequireFresh;
        private string queryState = "Idle";
        private string queryError;
        private CancellationTokenSource queryCancellation;
        private Task<string> queryTask;
        private string queryResult;
        private string queryObservationSummary;
        private string queryBindingRecordSha256;
        private int selectedTab;
        private Vector2 scroll;
        private double nextRefreshAt;

        [MenuItem("Tools/Unity ResDB/Project Control", false, 1)]
        private static void Open()
        {
            var window = GetWindow<UnityResDBProjectWindow>();
            window.titleContent = new GUIContent("Unity ResDB");
            window.minSize = new Vector2(680f, 500f);
            window.Show();
        }

        private void OnEnable()
        {
            var projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            controlStore = new UnityResDBExternalControlStore(projectRoot);
            parallelSettingsStore = new UnityResDBParallelSettingsStore(projectRoot);
            executionProfileStore = new UnityResDBProductionExecutionProfileStore(projectRoot);
            mcpStore = new UnityResDBCodexMcpRegistrationStore(projectRoot);
            RefreshState();
        }

        private void OnDisable()
        {
            UnityResDBProjectServiceSupervisor.CancelScopeReplacement();
            if (queryCancellation == null)
            {
                return;
            }

            var cancellation = queryCancellation;
            var task = queryTask;
            queryCancellation = null;
            queryTask = null;
            cancellation.Cancel();
            if (task == null)
            {
                cancellation.Dispose();
                return;
            }

            task.ContinueWith(completed =>
            {
                if (completed.IsFaulted)
                {
                    var ignored = completed.Exception;
                }

                cancellation.Dispose();
            }, TaskScheduler.Default);
        }

        private void OnProjectChange()
        {
            RefreshState();
            Repaint();
        }

        private void OnInspectorUpdate()
        {
            if (EditorApplication.timeSinceStartup < nextRefreshAt)
            {
                return;
            }

            ObserveQueryCompletion();
            RefreshState();
            Repaint();
        }

        private void OnGUI()
        {
            if (controlStore == null)
            {
                OnEnable();
            }

            EditorGUILayout.Space(8f);
            using (new EditorGUILayout.HorizontalScope())
            {
                EditorGUILayout.LabelField("Unity ResDB", EditorStyles.boldLabel);
                GUILayout.FlexibleSpace();
                if (GUILayout.Button("Refresh", GUILayout.Width(84f), GUILayout.Height(22f)))
                {
                    RefreshState();
                }
            }

            EditorGUILayout.Space(5f);
            var scopeOperation = UnityResDBProjectServiceSupervisor.ScopeOperation;
            if (scopeOperation != null)
            {
                EditorGUILayout.HelpBox(scopeOperation.State + "\n" + (scopeOperation.Error ?? string.Empty),
                    scopeOperation.Error == null ? MessageType.Info : MessageType.Error);
                if (scopeOperation.SuppressesLaunch && GUILayout.Button("Cancel Scope Replacement"))
                    UnityResDBProjectServiceSupervisor.CancelScopeReplacement();
                if (UnityResDBProjectServiceSupervisor.ScopeOperationBusy)
                {
                    EditorGUILayout.LabelField("Scope operation " + scopeOperation.OperationId + " owns Service supervision. Other actions are disabled.");
                    return;
                }
            }
            DrawSharedSummary();
            selectedTab = GUILayout.Toolbar(selectedTab, TabNames, GUILayout.Height(24f));
            EditorGUILayout.Space(8f);

            scroll = EditorGUILayout.BeginScrollView(scroll);
            switch (selectedTab)
            {
                case 0:
                    DrawSetup();
                    break;
                case 1:
                    DrawIndex();
                    break;
                case 2:
                    DrawStatus();
                    break;
                case 3:
                    DrawMcp();
                    break;
                case 4:
                    DrawQuery();
                    break;
            }

            DrawActionMessage();
            EditorGUILayout.EndScrollView();
        }

        private void DrawSetup()
        {
            DrawSectionTitle("Project Setup");
            DrawValue("State", GetConfigurationState());
            EditorGUILayout.HelpBox(
                "Initialize prepares the project binding and lightweight Service only. " +
                "Open Index to explicitly start the first index with a finite stop budget.",
                MessageType.Info);

            EditorGUILayout.Space(10f);
            using (new EditorGUI.DisabledScope(!string.IsNullOrEmpty(configurationError)))
            {
                if (GUILayout.Button("Initialize Project", GUILayout.Height(30f)))
                {
                    RunAction(() =>
                    {
                        var result = controlStore.InitializeDefaultWithOutcome(
                            Application.unityVersion,
                            DateTime.UtcNow);
                        if (result.BindingCommitted || result.AuxiliaryStateChanged)
                        {
                            InvalidateQueryEvidence();
                        }
                        UnityResDBProjectServiceSupervisor.RequestServiceReadiness(
                            result.BindingCommitted || result.AuxiliaryStateChanged);
                        actionMessage =
                            (result.BindingCommitted
                                ? "Project binding committed; "
                                : "Project binding retained; ") +
                            "auxiliary state complete; Project Service readiness requested; " +
                            "baseline availability pending.";
                    });
                }
            }
            DrawDisabledReason(configurationError);

            setupAdvancedExpanded = EditorGUILayout.Foldout(
                setupAdvancedExpanded, "Advanced / Diagnostics", true);
            if (setupAdvancedExpanded)
            {
                DrawValue("Package", UnityResDBExternalControlProtocol.PackageVersion);
                if (configuration != null)
                {
                    DrawValue("Project ID", configuration.ProjectId);
                    DrawValue("Initialized", configuration.InitializedUtc);
                    DrawValue("Roots", string.Join(", ", configuration.Roots));
                    DrawValue("Excludes", string.Join(", ", configuration.Excludes));
                    DrawValue("Providers", string.Join(", ", configuration.Providers));
                    DrawValue("Limits", configuration.LimitsProfile);
                }
                DrawScopeTransition();
                EditorGUILayout.Space(14f);
                DrawParallelSettings();
                EditorGUILayout.Space(14f);
                DrawExecutionProfile();
            }
        }

        private void DrawScopeTransition()
        {
            EditorGUILayout.Space(10f);
            DrawSectionTitle("Change Resource Scope");
            EditorGUILayout.HelpBox(
                "After changing roots/excludes in ProjectSettings, preview and explicitly apply the new scope. " +
                "Apply admits and gracefully stops only this project's idle Service, waits for exit and exclusive leases, " +
                "then restores supervision. Pending commands and active workers are refused. Existing Base generations are retained. " +
                "Affected queue/control state is archived. Reactivate the Build Profile and submit a new Full separately.",
                MessageType.Info);
            if (GUILayout.Button("Preview Scope Transition"))
            {
                RunAction(() =>
                {
                    scopeTransitionPreview = null;
                    scopeTransitionPreview = File.Exists(UnityResDBAtomicFile.GetFileSystemPath(
                        UnityResDBProjectRuntime.GetActiveGenerationPath(controlStore.Paths.ProjectRoot)))
                        ? controlStore.PreviewPublishedScopeReplacement(Application.unityVersion)
                        : controlStore.PreviewScopeTransition(Application.unityVersion);
                    actionMessage = "Scope preview prepared. Review the old and new coverage before applying.";
                });
            }
            var preview = scopeTransitionPreview;
            if (preview == null) return;
            DrawValue("Old roots", string.Join(", ", preview.Source.Roots));
            DrawValue("Old excludes", string.Join(", ", preview.Source.Excludes));
            DrawValue("New roots", string.Join(", ", preview.Target.Roots));
            DrawValue("New excludes", string.Join(", ", preview.Target.Excludes));
            DrawValue("New settings hash", preview.Target.SettingsHash);
            DrawValue("Retained published generation", preview.PublishedGeneration ?? "None; pre-first-Base transition");
            DrawValue("After apply", "Explicit Build Profile reactivation and new Full baseline required; neither is automatic.");
            if (GUILayout.Button("Apply Reviewed Scope Transition"))
            {
                if (!EditorUtility.DisplayDialog("Apply Scope Transition",
                        "Apply the displayed coverage to this project identity?\n\n" +
                        "Queue and incremental state will be reset after an archive is verified. " +
                        "Old service acknowledgements and Build Profile activation will be retired. " +
                        "Published generation is retained: " + (preview.PublishedGeneration ?? "none") + ".\n" +
                        "The idle Service will exit gracefully and supervision will resume. " +
                        "Select and activate the Build Profile again, then submit a new Full explicitly.", "Apply", "Cancel"))
                    return;
                RunAction(() =>
                {
                    UnityResDBProjectServiceSupervisor.BeginScopeReplacement(preview);
                    scopeTransitionPreview = null;
                    InvalidateQueryEvidence();
                    actionMessage = "Reviewed scope operation submitted; observing graceful exit, commit and Service readiness.";
                });
            }
        }

        private void DrawSharedSummary()
        {
            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                DrawValue("Project", Path.GetFileName(controlStore.Paths.ProjectRoot));
                EditorGUILayout.LabelField(controlStore.Paths.ProjectRoot, EditorStyles.wordWrappedLabel);
                DrawValue("Service", UnityResDBProjectPresentation.Service(
                    UnityResDBProjectServiceSupervisor.State,
                    UnityResDBProjectServiceSupervisor.LastError, HasFormalConfiguration()));
                DrawValue("Index", GetIndexSummary());
                DrawValue("Operation", GetOperationSummary());
                EditorGUILayout.LabelField("Next: " + GetNextAction(), EditorStyles.wordWrappedLabel);
                if (DrawActionButton("Retry Service",
                    HasFormalConfiguration() ? null : "Initialize a valid formal project binding first.", 22f))
                {
                    RunAction(() =>
                    {
                        UnityResDBProjectServiceSupervisor.RetryService();
                        serviceRetryAcknowledged = true;
                    });
                }
                if (serviceRetryAcknowledged)
                {
                    // Submission is transient feedback, never a readiness result.
                    EditorGUILayout.LabelField("Retry Service submitted; observing readiness.");
                    serviceRetryAcknowledged = false;
                }
                DrawDisabledReason(UnityResDBProjectServiceSupervisor.LastError, MessageType.Warning);
                DrawDisabledReason(configurationError, MessageType.Error);
                DrawDisabledReason(statusError, MessageType.Warning);
                DrawDisabledReason(requestError, MessageType.Error);
                if (actionFailed)
                {
                    DrawDisabledReason(actionMessage, MessageType.Error);
                }
            }
            EditorGUILayout.Space(5f);
        }

        private string GetIndexSummary()
        {
            return UnityResDBProjectPresentation.Index(
                serviceStatus, statusError, UnityResDBProjectServiceSupervisor.State);
        }

        private string GetOperationSummary()
        {
            return UnityResDBProjectPresentation.Operation(
                serviceStatus, indexRequest, indexClaim, cancelRequest != null,
                !string.IsNullOrEmpty(statusError) || !string.IsNullOrEmpty(requestError));
        }

        private string GetNextAction()
        {
            if (!HasFormalConfiguration()) return "Setup → Initialize Project; resolve the binding reason above.";
            if (HasPublishedCommandCompletionFailure()) return "Index → Complete Published Command; preserve the active index.";
            if (indexRequest != null || indexClaim != null || IsObservedRunning()) return "Index → observe progress or request Cancel.";
            if (!string.IsNullOrEmpty(UnityResDBProjectServiceSupervisor.LastError)) return "Resolve the Service reason above, then Retry Service.";
            return serviceStatus != null && serviceStatus.FirstFullComplete
                ? "Query the available generation, or Index → configure a stop budget and Full Rebuild."
                : "Index → configure a positive finite stop budget, then First Full Index.";
        }

        private void DrawParallelSettings()
        {
            DrawSectionTitle("Large-file Processing");
            if (parallelSettingsActive == null)
            {
                EditorGUILayout.HelpBox(
                    parallelSettingsError ?? "Large-file settings are unavailable.",
                    MessageType.Error);
                if (!string.IsNullOrEmpty(parallelSettingsRepairProjectId))
                {
                    EditorGUILayout.HelpBox(
                        "These settings use an identity generated by an earlier Project Control version. " +
                        "Repair preserves the effective values and binds them to the initialized project.",
                        MessageType.Warning);
                    if (GUILayout.Button("Repair Generated Settings", GUILayout.Height(26f)))
                    {
                        RepairParallelSettingsIdentity();
                    }
                }

                return;
            }

            DrawValue(
                "Reviewed default",
                FormatReviewedDefault());
            DrawValue("Active source", FormatParallelSettingsSource(parallelSettingsActive.Source));
            DrawValue(
                "Active mode",
                UnityResDBParallelSettingsContract.ModeToString(parallelSettingsActive.Mode));
            DrawValue(
                "Active threshold",
                FormatMiB(parallelSettingsActive.ActivationThresholdBytes));
            DrawValue(
                "Active target range",
                FormatMiB(parallelSettingsActive.TargetRangeBytes));
            DrawValue(
                "Active deadline",
                parallelSettingsActive.DeadlineMilliseconds.ToString(
                    CultureInfo.InvariantCulture) + " ms");
            DrawValue(
                "Profile epoch",
                parallelSettingsActive.ProfileEpoch.ToString(CultureInfo.InvariantCulture));
            DrawValue("Configuration hash", parallelSettingsActive.ConfigurationHash);
            DrawValue("Last apply", parallelSettingsActive.LastApply.Decision);
            DrawValue("Applied at", parallelSettingsActive.LastApply.AppliedUtc);

            if (parallelSettingsDraft == null)
            {
                return;
            }

            EditorGUILayout.Space(8f);
            EditorGUILayout.LabelField("Draft", EditorStyles.boldLabel);
            EditorGUI.BeginChangeCheck();
            var mode = (UnityResDBLargeFileProcessingMode)EditorGUILayout.EnumPopup(
                "Mode",
                parallelSettingsDraft.Mode);
            var thresholdMiB = EditorGUILayout.LongField(
                "Activation threshold (MiB)",
                parallelSettingsDraft.ActivationThresholdMiB);
            if (EditorGUI.EndChangeCheck())
            {
                parallelSettingsDraft.Mode = mode;
                parallelSettingsDraft.ActivationThresholdMiB = thresholdMiB;
                UpdateParallelSettingsDraftState();
            }

            parallelSettingsAdvancedExpanded = EditorGUILayout.Foldout(
                parallelSettingsAdvancedExpanded,
                "Advanced",
                true);
            if (parallelSettingsAdvancedExpanded)
            {
                EditorGUI.BeginChangeCheck();
                var targetRangeMiB = EditorGUILayout.LongField(
                    "Target range (MiB)",
                    parallelSettingsDraft.TargetRangeMiB);
                var deadlineMilliseconds = EditorGUILayout.LongField(
                    "Complete-file deadline (ms)",
                    parallelSettingsDraft.DeadlineMilliseconds);
                if (EditorGUI.EndChangeCheck())
                {
                    parallelSettingsDraft.TargetRangeMiB = targetRangeMiB;
                    parallelSettingsDraft.DeadlineMilliseconds = deadlineMilliseconds;
                    UpdateParallelSettingsDraftState();
                }
            }

            parallelSettingsValidation = parallelSettingsDraft.Validate();
            if (!parallelSettingsValidation.IsValid)
            {
                EditorGUILayout.HelpBox(
                    parallelSettingsValidation.ErrorMessage,
                    MessageType.Error);
            }
            else if (parallelSettingsDraftDirty)
            {
                EditorGUILayout.HelpBox(
                    "Draft differs from the active settings. Apply to use it for a later attempt.",
                    MessageType.Info);
            }

            if (parallelSettingsActive.LastApply.Decision == "rejected" &&
                !string.IsNullOrEmpty(parallelSettingsActive.LastApply.ErrorMessage))
            {
                EditorGUILayout.HelpBox(
                    "Last apply was rejected: " + parallelSettingsActive.LastApply.ErrorMessage,
                    MessageType.Warning);
            }

            using (new EditorGUILayout.HorizontalScope())
            {
                using (new EditorGUI.DisabledScope(
                    !parallelSettingsDraftDirty || !parallelSettingsValidation.IsValid))
                {
                    if (GUILayout.Button("Apply Settings", GUILayout.Height(26f)))
                    {
                        ApplyParallelSettings();
                    }
                }

                using (new EditorGUI.DisabledScope(!parallelSettingsDraftDirty))
                {
                    if (GUILayout.Button("Reset Draft", GUILayout.Height(26f)))
                    {
                        ResetParallelSettingsDraft();
                    }
                }
            }
            if (!parallelSettingsValidation.IsValid || !parallelSettingsDraftDirty)
            {
                DrawDisabledReason(!parallelSettingsValidation.IsValid
                    ? "Apply Settings: " + parallelSettingsValidation.ErrorMessage
                    : "Apply Settings / Reset Draft: no draft changes.");
            }
        }

        private void DrawExecutionProfile()
        {
            DrawSectionTitle("Build Profile");
            if (activeExecutionProfile == null)
            {
                EditorGUILayout.HelpBox(
                    executionProfileError ?? "Build profile is unavailable.",
                    MessageType.Error);
                return;
            }

            var activeDescriptor = UnityResDBProductionExecutionProfileRegistry.Resolve(
                activeExecutionProfile);
            DrawValue("Current", FormatExecutionProfile(activeDescriptor));
            DrawValue(
                "Activation epoch",
                activeExecutionProfile.ActivationEpoch.ToString(
                    CultureInfo.InvariantCulture));
            if (executionProfileRequest != null)
            {
                DrawValue(
                    "Queued",
                    FormatExecutionProfile(
                        UnityResDBProductionExecutionProfileRegistry.Resolve(
                            executionProfileRequest.Target)));
            }

            if (executionProfileClaim != null)
            {
                DrawValue(
                    "Applying",
                    FormatExecutionProfile(
                        UnityResDBProductionExecutionProfileRegistry.Resolve(
                            executionProfileClaim.Target)));
            }

            if (executionProfileAck != null)
            {
                DrawValue("Last result", FormatActivationDisposition(
                    executionProfileAck.Disposition));
                DrawValue("Completed", executionProfileAck.CompletedUtc);
                if (string.Equals(
                        executionProfileAck.Disposition,
                        "rejected",
                        StringComparison.Ordinal))
                {
                    EditorGUILayout.HelpBox(
                        executionProfileAck.ErrorMessage,
                        MessageType.Warning);
                }
            }

            if (!string.IsNullOrEmpty(executionProfileError))
            {
                EditorGUILayout.HelpBox(executionProfileError, MessageType.Error);
            }

            executionProfileAdvancedExpanded = EditorGUILayout.Foldout(
                executionProfileAdvancedExpanded,
                "Advanced",
                true);
            if (!executionProfileAdvancedExpanded)
            {
                return;
            }

            var profiles = UnityResDBProductionExecutionProfileRegistry.Profiles;
            selectedExecutionProfileIndex = Math.Max(
                0,
                Math.Min(selectedExecutionProfileIndex, profiles.Count - 1));
            selectedExecutionProfileIndex = EditorGUILayout.Popup(
                "Requested profile",
                selectedExecutionProfileIndex,
                GetExecutionProfileDisplayNames());
            var selected = profiles[selectedExecutionProfileIndex];
            DrawExecutionProfileLimits(selected);

            var configured = HasFormalConfiguration();
            var busy = serviceStatus != null &&
                (string.Equals(serviceStatus.ServiceState, "running", StringComparison.Ordinal) ||
                 string.Equals(serviceStatus.ServiceState, "draining", StringComparison.Ordinal));
            var pending = executionProfileRequest != null || executionProfileClaim != null;
            var changed = !selected.Target.Matches(activeExecutionProfile);
            using (new EditorGUI.DisabledScope(
                !configured ||
                !string.IsNullOrEmpty(executionProfileError) ||
                !string.IsNullOrEmpty(statusError) ||
                !string.IsNullOrEmpty(requestError) ||
                pending ||
                busy ||
                !changed))
            {
                if (GUILayout.Button("Request Profile Change", GUILayout.Height(28f)) &&
                    ConfirmExecutionProfileChange(activeDescriptor, selected))
                {
                    EnqueueExecutionProfileActivation(selected);
                }
            }
            DrawDisabledReason(!configured ? "Initialize a valid formal project binding first." :
                !string.IsNullOrEmpty(executionProfileError) ? executionProfileError :
                !string.IsNullOrEmpty(statusError) ? statusError :
                !string.IsNullOrEmpty(requestError) ? requestError :
                pending ? "A profile request or claim is already pending." :
                busy ? "Wait until the current running/draining operation finishes." :
                !changed ? "Select a different registered profile to request a change." : null);
        }

        private static string FormatExecutionProfile(
            UnityResDBProductionExecutionProfileDescriptor profile)
        {
            if (profile == null)
            {
                throw new ArgumentNullException(nameof(profile));
            }

            return profile.DisplayName + " (" + profile.Target.ProfileId + "/v" +
                profile.Target.ProfileVersion.ToString(CultureInfo.InvariantCulture) + ")";
        }

        private static string FormatActivationDisposition(string disposition)
        {
            switch (disposition)
            {
                case "activated": return "Activated";
                case "unchanged": return "Unchanged";
                case "rejected": return "Rejected";
                default: throw new ArgumentOutOfRangeException(nameof(disposition));
            }
        }

        private static string[] GetExecutionProfileDisplayNames()
        {
            var profiles = UnityResDBProductionExecutionProfileRegistry.Profiles;
            var result = new string[profiles.Count];
            for (var index = 0; index < profiles.Count; index++)
            {
                result[index] = FormatExecutionProfile(profiles[index]);
            }

            return result;
        }

        private static void DrawExecutionProfileLimits(
            UnityResDBProductionExecutionProfileDescriptor profile)
        {
            DrawValue("Maximum input", FormatExecutionProfileBytes(profile.MaximumInputBytes));
            DrawValue("Maximum source file", FormatExecutionProfileBytes(profile.MaximumSourceBytes));
            DrawValue("Working Set", FormatExecutionProfileBytes(profile.MaximumWorkingSetBytes));
            DrawValue(
                "Candidate database",
                FormatExecutionProfileBytes(profile.MaximumCandidateDatabaseBytes));
            DrawValue(
                "Performance acceptance target",
                FormatMilliseconds(600_000));
            DrawValue(
                "Profile elapsed observation",
                FormatMilliseconds(profile.MaximumElapsedMilliseconds) + " (not a stop budget)");
        }

        private static bool ConfirmExecutionProfileChange(
            UnityResDBProductionExecutionProfileDescriptor current,
            UnityResDBProductionExecutionProfileDescriptor target)
        {
            return EditorUtility.DisplayDialog(
                "Change Build Profile",
                "Current" + System.Environment.NewLine +
                FormatExecutionProfileConfirmation(current) +
                System.Environment.NewLine + System.Environment.NewLine +
                "Requested" + System.Environment.NewLine +
                FormatExecutionProfileConfirmation(target),
                "Request Change",
                "Cancel");
        }

        private void EnqueueExecutionProfileActivation(
            UnityResDBProductionExecutionProfileDescriptor target)
        {
            RunAction(() =>
            {
                controlStore.EnqueueProductionExecutionProfileActivation(
                    target.Target,
                    Application.unityVersion,
                    DateTime.UtcNow);
                actionMessage = "Build profile change to " +
                    FormatExecutionProfile(target) + " queued.";
            });
        }

        private static string FormatExecutionProfileConfirmation(
            UnityResDBProductionExecutionProfileDescriptor profile)
        {
            return FormatExecutionProfile(profile) + System.Environment.NewLine +
                "Maximum input: " + FormatExecutionProfileBytes(profile.MaximumInputBytes) +
                System.Environment.NewLine +
                "Maximum source file: " + FormatExecutionProfileBytes(profile.MaximumSourceBytes) +
                System.Environment.NewLine +
                "Working Set: " + FormatExecutionProfileBytes(profile.MaximumWorkingSetBytes) +
                System.Environment.NewLine +
                "Candidate database: " +
                FormatExecutionProfileBytes(profile.MaximumCandidateDatabaseBytes) +
                System.Environment.NewLine +
                "Performance acceptance target: " + FormatMilliseconds(600_000) +
                System.Environment.NewLine +
                "Profile elapsed observation: " +
                FormatMilliseconds(profile.MaximumElapsedMilliseconds) + " (not a stop budget)";
        }

        private static string FormatExecutionProfileBytes(long value)
        {
            const long bytesPerGiB = 1024L * 1024L * 1024L;
            if (value % bytesPerGiB == 0)
            {
                return (value / bytesPerGiB).ToString(CultureInfo.InvariantCulture) + " GiB";
            }

            return value.ToString("N0", CultureInfo.InvariantCulture) + " bytes";
        }

        private void DrawIndex()
        {
            DrawSectionTitle("Index Control");
            EditorGUILayout.LabelField(GetOperationSummary(), EditorStyles.wordWrappedLabel);
            EditorGUILayout.LabelField(GetIndexSummary(), EditorStyles.wordWrappedLabel);
            DrawOperationProgress();
            fullRebuildStopBudgetSeconds = EditorGUILayout.TextField(
                "Configured stop budget (s)",
                fullRebuildStopBudgetSeconds);
            var hasStopBudget = TryGetFullRebuildStopBudget(out var stopBudgetMilliseconds);
            DrawValue(
                "Configured budget",
                hasStopBudget
                    ? stopBudgetMilliseconds.ToString(CultureInfo.InvariantCulture) + " ms finite stop budget"
                    : "Select a positive finite stop budget before admission");
            var admitted = indexClaim != null && indexClaim.Matches(configuration)
                ? indexClaim : null;
            DrawValue("Admitted budget", admitted != null && admitted.StopBudgetMilliseconds > 0
                ? FormatMilliseconds(admitted.StopBudgetMilliseconds)
                : "Unavailable / no matching admitted Full Rebuild claim");
            // The existing Editor status/claim does not expose the durable lifecycle
            // claim time or stop deadline. CreatedUtc is submission time, not job origin.
            DrawValue("Job elapsed", "Unavailable: admitted lifecycle origin is not exposed here");
            DrawValue("Remaining budget", "Unavailable: authoritative stop deadline is not exposed here");
            EditorGUILayout.HelpBox(
                "The configured budget applies at admission. Service uptime and request creation " +
                "time are not job timing. No whole-job ETA is available.", MessageType.Info);

            DrawControlErrors();
            EditorGUILayout.Space(10f);
            DrawObservationRecovery();
            EditorGUILayout.Space(10f);

            var firstFullComplete = serviceStatus != null && serviceStatus.FirstFullComplete;
            var bindingReason = HasFormalConfiguration()
                ? null : configurationError ?? "Initialize a valid formal project binding on Setup first.";
            var startReason = bindingReason ??
                (observationRecoveryPending ? "Wait for observation recovery to finish before submitting Full Rebuild." :
                 indexRequest != null ? "An index request already occupies the fixed request slot." :
                 indexClaim != null ? "An unfinished index claim must finish or be cancelled/recovered first." :
                 !hasStopBudget ? "Enter a positive finite stop budget (at most 2147483.647 seconds)." : null);
            var label = firstFullComplete ? "Full Rebuild" : "First Full Index";
            if (DrawActionButton(label, startReason, 30f))
            {
                Enqueue(UnityResDBExternalCommandKind.FastFullRebuild, stopBudgetMilliseconds);
            }
            var incrementalReason = bindingReason ??
                (observationRecoveryPending ? "Wait for observation recovery to finish before submitting an index." :
                 !firstFullComplete ? "Incremental requires a confirmed completed first index." :
                 indexRequest != null ? "An index request already occupies the fixed request slot." : null);
            if (DrawActionButton("Incremental", incrementalReason, 26f))
            {
                Enqueue(UnityResDBExternalCommandKind.IncrementalIndex);
            }

            if (HasPublishedCommandCompletionFailure())
            {
                EditorGUILayout.HelpBox(
                    "索引已生效，任务待恢复。" + Environment.NewLine +
                    serviceStatus.LastError + Environment.NewLine +
                    "Preserve the generation and complete this command; do not rebuild.",
                    MessageType.Error);
                if (GUILayout.Button("Complete Published Command", GUILayout.Height(26f)))
                {
                    RunAction(() =>
                    {
                        UnityResDBProjectServiceSupervisor.RecoverPublishedCommand();
                        actionMessage =
                            "Published command completion requested; no rebuild was started.";
                    });
                }
            }

            var pauseReason = bindingReason ??
                (serviceStatus == null ? "Pause requires an available matching Service status." :
                 serviceStatus.Paused ? "Indexing is already paused." :
                 runControlRequest != null ? "A run-control request is already queued." : null);
            if (DrawActionButton("Pause", pauseReason, 26f))
            {
                Enqueue(UnityResDBExternalCommandKind.Pause);
            }
            var resumeReason = bindingReason ??
                (serviceStatus == null ? "Resume requires an available matching Service status." :
                 !serviceStatus.Paused ? "Indexing is not paused; Resume does not clear Stop." :
                 runControlRequest != null ? "A run-control request is already queued." : null);
            if (DrawActionButton("Resume", resumeReason, 26f))
            {
                Enqueue(UnityResDBExternalCommandKind.Resume);
            }
            var cancelReason = UnityResDBProjectPresentation.CancelReason(
                HasFormalConfiguration(), IsObservedRunning(), indexRequest != null,
                indexClaim != null, HasPublishedCommandCompletionFailure(), cancelRequest != null);
            if (DrawActionButton("Cancel", cancelReason, 30f))
            {
                Enqueue(UnityResDBExternalCommandKind.Cancel);
            }
            if (cancelRequest != null)
            {
                EditorGUILayout.HelpBox("取消请求已提交；等待终态确认。Submission does not prove cancellation completed.", MessageType.Info);
            }
        }

        private bool IsObservedRunning()
        {
            return serviceStatus != null &&
                (serviceStatus.ServiceState == "running" || serviceStatus.ServiceState == "draining");
        }

        private void DrawObservationRecovery()
        {
            DrawSectionTitle("Observation Recovery");
            DrawValue("Service readiness", UnityResDBProjectPresentation.Service(
                UnityResDBProjectServiceSupervisor.State,
                UnityResDBProjectServiceSupervisor.LastError, HasFormalConfiguration()));
            DrawValue("Callback observation", observationProducerState == "gap"
                ? "Unavailable; continuity was lost"
                : observationProducerState == "starting"
                    ? "Starting; waiting for heartbeat confirmation"
                    : observationProducerState == "observing"
                        ? "Observing; query freshness must still be checked"
                        : observationProducerState == "closing"
                            ? "Closing; observation unavailable"
                            : "Unavailable / not observed");
            if (observationRecoveryPending)
                EditorGUILayout.HelpBox("Observation recovery submitted; waiting for Service and Editor confirmation. No Full Rebuild is started automatically.", MessageType.Info);
            if (!string.IsNullOrEmpty(observationRecoverySummary))
                DrawValue("Last recovery", observationRecoverySummary);
            DrawDisabledReason(observationRecoveryError, MessageType.Warning);

            var reason = !HasFormalConfiguration()
                ? "Initialize a valid formal project binding first."
                : configuration.CaptureEnabled != true ? "Enable formal capture before requesting observation recovery."
                : EditorApplication.isCompiling || EditorApplication.isUpdating ? "Wait for Unity compilation and import to finish."
                : !string.IsNullOrEmpty(observationRecoveryError) ? "Resolve the observation read error before requesting recovery."
                : observationRecoveryPending ? "An observation recovery is already pending."
                : indexRequest != null || indexClaim != null || IsObservedRunning() ? "Wait for the active or queued index operation to finish."
                : executionProfileRequest != null || executionProfileClaim != null ? "Wait for the Build Profile change to finish."
                : runControlRequest != null || cancelRequest != null ? "Wait for pending control requests to finish."
                : serviceStatus == null || !string.IsNullOrEmpty(statusError) ||
                    !UnityResDBProjectServiceSupervisor.State.StartsWith("Service ready", StringComparison.Ordinal)
                    ? "An available matching Service must be ready before recovery."
                : observationProducerState != "gap" && observationProducerState != "observing"
                    ? "Recovery requires an existing observing or unavailable observation session."
                : null;
            if (DrawActionButton("Re-establish Observation", reason, 26f) &&
                EditorUtility.DisplayDialog("Re-establish Observation",
                    "Start a new observation session while preserving the current Base and prior evidence?" +
                    Environment.NewLine + Environment.NewLine +
                    "The existing Base remains readable. Recovery does not make it fresh and does not start an index." +
                    Environment.NewLine +
                    "After observation is confirmed, submit Full Rebuild separately to establish a new baseline.",
                    "Request Recovery", "Cancel"))
            {
                var expectedEpoch = observationProducerEpoch;
                RunAction(() =>
                {
                    UnityResDBFormalObservationCapture.RequestRecovery(
                        controlStore.Paths, configuration, expectedEpoch);
                    actionMessage = "Observation recovery requested. Wait for confirmation, then submit Full Rebuild separately; no index was started.";
                });
            }
            EditorGUILayout.HelpBox("Service Ready and callback observation do not prove freshness. A new observation session requires its own Full Rebuild baseline.", MessageType.Info);
        }

        private void RefreshObservationRecovery()
        {
            observationProducerEpoch = null;
            observationProducerState = null;
            observationRecoverySummary = null;
            observationRecoveryError = null;
            observationRecoveryPending = false;
            if (!HasFormalConfiguration()) return;
            try
            {
                var journal = new UnityResDBFormalObservationJournal(controlStore.Paths.ResDbRoot,
                    configuration.ProjectId, configuration.InstanceId, configuration.ConfigurationHash);
                var producer = journal.ReadProducer();
                observationProducerEpoch = UnityResDBFormalObservationJournal.S(producer, "producer_epoch");
                observationProducerState = UnityResDBFormalObservationJournal.S(producer, "state");
                var recovery = new UnityResDBFormalObservationRecovery(journal);
                observationRecoveryPending = File.Exists(recovery.RequestPath) || File.Exists(recovery.ClaimPath);
                var result = recovery.ObserveResult();
                if (result == null) return;
                var outcome = UnityResDBFormalObservationJournal.S(result, "outcome");
                var reason = UnityResDBFormalObservationJournal.S(result, "reason");
                var newEpoch = result.TryGetValue("new_producer_epoch", out var value) ? value as string : null;
                var appliesToCurrent = UnityResDBFormalObservationJournal.S(result, "config_hash") == configuration.ConfigurationHash &&
                    (newEpoch == observationProducerEpoch ||
                    UnityResDBFormalObservationJournal.S(result, "producer_epoch") == observationProducerEpoch);
                observationRecoverySummary = (appliesToCurrent ? string.Empty : "Earlier session: ") +
                    (outcome == "baseline_required"
                        ? "Observation re-established; a separate Full baseline was required at completion."
                        : outcome + ": " + reason);
            }
            catch (Exception exception) when (
                exception is IOException || exception is UnauthorizedAccessException ||
                exception is InvalidDataException || exception is ArgumentException ||
                exception is InvalidOperationException || exception is System.Text.DecoderFallbackException ||
                exception is OverflowException)
            {
                observationRecoveryError = exception.Message;
            }
        }

        private void DrawOperationProgress()
        {
            if (serviceStatus == null)
            {
                DrawValue("Phase / progress", "Unavailable: no matching Service status observation");
                return;
            }
            var pending = indexClaim ?? indexRequest;
            if (pending != null && pending.CommandId != serviceStatus.CommandId)
            {
                DrawValue("Phase / progress", "Unavailable: status is not attributed to the pending command");
                return;
            }
            DrawValue("Observed phase", serviceStatus.WorkerPhase);
            var text = UnityResDBProjectPresentation.Progress(serviceStatus);
            if (serviceStatus.TotalRecords > 0)
            {
                EditorGUI.ProgressBar(EditorGUILayout.GetControlRect(false, 20f),
                    Mathf.Clamp01((float)((double)serviceStatus.ProcessedRecords / serviceStatus.TotalRecords)), text);
            }
            else
            {
                EditorGUILayout.LabelField(text, EditorStyles.wordWrappedLabel);
            }
            DrawValue("Status observed at", serviceStatus.UpdatedUtc);
            DrawDisabledReason(serviceStatus.LastError, MessageType.Error);
        }

        private void DrawStatus()
        {
            DrawSectionTitle("Project Service Status");
            DrawValue("Configuration", GetConfigurationState());
            if (!string.IsNullOrEmpty(configurationError))
            {
                EditorGUILayout.HelpBox(configurationError, MessageType.Error);
            }

            if (!string.IsNullOrEmpty(statusError))
            {
                EditorGUILayout.HelpBox(statusError, MessageType.Error);
                return;
            }

            if (serviceStatus == null)
            {
                DrawValue("Service", "Unavailable");
                DrawValue("Worker", "None");
                DrawValue("Automatic start", "Not eligible");
                return;
            }

            DrawValue("Service", serviceStatus.ServiceState);
            DrawValue("Worker", serviceStatus.WorkerPhase);
            DrawValue("Updated", serviceStatus.UpdatedUtc);
            DrawValue("Paused", serviceStatus.Paused ? "Yes" : "No");
            DrawValue("Dirty", serviceStatus.Dirty ? "Yes" : "No");
            DrawValue(
                "Automatic start",
                serviceStatus.FirstFullComplete ? "Eligible" : "Not eligible");
            DrawValue(
                "Generation",
                string.IsNullOrEmpty(serviceStatus.ActiveGeneration)
                    ? "None"
                    : serviceStatus.ActiveGeneration);
            if (serviceStatus.StatusSchema ==
                UnityResDBExternalControlProtocol.StatusSchemaV2)
            {
                DrawValue("Coverage policy", serviceStatus.CoveragePolicy);
                DrawValue("Unity updates", serviceStatus.UnityUpdateState);
                DrawValue(
                    "Unity watermark",
                    serviceStatus.UnityObservedWatermark.HasValue
                        ? serviceStatus.UnityAppliedWatermark.Value.ToString(
                            CultureInfo.InvariantCulture) + " / " +
                          serviceStatus.UnityObservedWatermark.Value.ToString(
                            CultureInfo.InvariantCulture)
                        : "Unavailable");
                if (serviceStatus.UnityUpdateState == "pending")
                {
                    EditorGUILayout.HelpBox(
                        "The published baseline remains readable while durable Unity import " +
                        "updates are pending.",
                        MessageType.Warning);
                }
                else if (serviceStatus.UnityUpdateState == "unavailable")
                {
                    EditorGUILayout.HelpBox(
                        "Unity import update freshness is unavailable; latest-known-import " +
                        "claims are disabled.",
                        MessageType.Error);
                }

                if (serviceStatus.ConflictedMetaSkippedCount > 0)
                {
                    EditorGUILayout.HelpBox(
                        "Completed with conflicts: " +
                        serviceStatus.ConflictedMetaSkippedCount.ToString(
                            CultureInfo.InvariantCulture) +
                        " resources are excluded from relation coverage.",
                        MessageType.Warning);
                    foreach (var path in serviceStatus.ConflictedMetaPaths)
                    {
                        DrawValue("Excluded conflict", path);
                    }
                    if (serviceStatus.ConflictedMetaPathsTruncated)
                    {
                        DrawValue("Conflict paths", "Bounded list truncated");
                    }
                }
            }

            EditorGUILayout.Space(8f);
            DrawOperationProgress();
            EditorGUILayout.Space(4f);

            DrawValue("Index request", indexRequest == null ? "None" : indexRequest.CommandId);
            DrawValue("Index claim", indexClaim == null ? "None" : indexClaim.CommandId);
            DrawValue("Command ID", serviceStatus.CommandId ?? "Unavailable");
            DrawValue("Publication", serviceStatus.CommandPublication ?? "Unavailable");
            DrawValue("Convergence", serviceStatus.CommandCompletion ?? "Unavailable");
            DrawValue("Command generation", serviceStatus.CommandGeneration ?? "Unavailable");
            DrawValue("Run control", runControlRequest == null ? "None" :
                UnityResDBExternalCommand.KindToString(runControlRequest.Kind));

            DrawValue("Assets", serviceStatus.AssetCount.ToString(CultureInfo.InvariantCulture));
            DrawValue("Edges", serviceStatus.EdgeCount.ToString(CultureInfo.InvariantCulture));
            DrawValue(
                "Service uptime",
                FormatMilliseconds(serviceStatus.ElapsedMilliseconds));
            DrawValue("CPU", FormatMilliseconds(serviceStatus.CpuMilliseconds));
            DrawValue("Working set", EditorUtility.FormatBytes(serviceStatus.WorkingSetBytes));
            DrawValue("Database", EditorUtility.FormatBytes(serviceStatus.DatabaseBytes));
            if (!string.IsNullOrEmpty(serviceStatus.LastError))
            {
                EditorGUILayout.HelpBox(serviceStatus.LastError, MessageType.Error);
            }
        }

        private void DrawMcp()
        {
            DrawSectionTitle("Codex MCP");
            DrawValue("Project configuration", configuration == null ? "Missing" : "Present");
            DrawValue("Runtime", projectRuntime == null ? "Unavailable" : "Validated");
            DrawValue("Project Service", UnityResDBProjectServiceSupervisor.State);
            DrawValue(
                "Registration",
                mcpRegistration == null
                    ? "Unavailable"
                    : FormatMcpState(mcpRegistration.State));
            DrawValue("Scope", "Project-local");
            DrawValue("Index authority", "Read-only");
            if (mcpRegistration != null)
            {
                DrawValue("Repository", mcpRegistration.RepositoryRoot);
                DrawValue("Config", mcpRegistration.ConfigurationPath);
            }

            if (!string.IsNullOrEmpty(runtimeError))
            {
                EditorGUILayout.HelpBox(runtimeError, MessageType.Warning);
            }

            if (!string.IsNullOrEmpty(UnityResDBProjectServiceSupervisor.LastError))
            {
                EditorGUILayout.HelpBox(
                    UnityResDBProjectServiceSupervisor.LastError,
                    MessageType.Warning);
            }

            if (!string.IsNullOrEmpty(mcpError))
            {
                EditorGUILayout.HelpBox(mcpError, MessageType.Error);
            }
            else if (mcpRegistration != null &&
                mcpRegistration.State != UnityResDBCodexMcpRegistrationState.Configured)
            {
                EditorGUILayout.HelpBox(mcpRegistration.Message, MessageType.Info);
            }

            EditorGUILayout.Space(10f);
            var canMutate = configuration != null && projectRuntime != null &&
                mcpRegistration != null && string.IsNullOrEmpty(mcpError);
            using (new EditorGUILayout.HorizontalScope())
            {
                using (new EditorGUI.DisabledScope(
                    !canMutate ||
                    mcpRegistration.State != UnityResDBCodexMcpRegistrationState.Missing))
                {
                    if (GUILayout.Button("Configure", GUILayout.Height(28f)))
                    {
                        RunAction(() =>
                        {
                            mcpStore.Configure();
                            actionMessage =
                                "Project Codex MCP configured. Start a new Codex task to load it.";
                        });
                    }
                }

                using (new EditorGUI.DisabledScope(mcpRegistration == null))
                {
                    if (GUILayout.Button("Validate", GUILayout.Height(28f)))
                    {
                        RunAction(() =>
                        {
                            var validation = mcpStore.Inspect();
                            if (validation.State !=
                                UnityResDBCodexMcpRegistrationState.Configured)
                            {
                                throw new InvalidDataException(validation.Message);
                            }

                            actionMessage = "Project Codex MCP registration is valid.";
                        });
                    }
                }

                using (new EditorGUI.DisabledScope(
                    !canMutate ||
                    mcpRegistration.State !=
                    UnityResDBCodexMcpRegistrationState.RepairRequired))
                {
                    if (GUILayout.Button("Repair", GUILayout.Height(28f)))
                    {
                        RunAction(() =>
                        {
                            mcpStore.Repair();
                            actionMessage =
                                "Project Codex MCP repaired. Start a new Codex task to load it.";
                        });
                    }
                }

                using (new EditorGUI.DisabledScope(
                    mcpRegistration == null ||
                    !mcpRegistration.HasServerBlock ||
                    mcpRegistration.State == UnityResDBCodexMcpRegistrationState.Conflict))
                {
                    if (GUILayout.Button("Remove", GUILayout.Height(28f)) &&
                        EditorUtility.DisplayDialog(
                            "Remove Unity ResDB MCP",
                            "Remove only the project-level mcp_servers.unity_resdb block?",
                            "Remove",
                            "Cancel"))
                    {
                        RunAction(() =>
                        {
                            mcpStore.Remove();
                            actionMessage =
                                "Project Codex MCP removed. Existing tasks keep their current process.";
                        });
                    }
                }
            }
            DrawDisabledReason(!canMutate
                ? "Configure / Repair: initialize the project, validate Runtime and resolve registration errors first."
                : "Configure requires Missing; Repair requires Repair required. Current: " + FormatMcpState(mcpRegistration.State));
            if (mcpRegistration == null)
            {
                DrawDisabledReason("Validate / Remove: no readable registration observation.");
            }
            else if (!mcpRegistration.HasServerBlock ||
                mcpRegistration.State == UnityResDBCodexMcpRegistrationState.Conflict)
            {
                DrawDisabledReason("Remove: requires an owned server block without a registration conflict.");
            }
        }

        private void DrawQuery()
        {
            DrawSectionTitle("Published resource Base");
            EditorGUILayout.HelpBox("Read published Material / Animation Base and stored one-hop references. Empty reverse results only describe the reported coverage; they do not prove a resource is unused.", MessageType.Info);
            DrawValue("Status", queryState);
            using (new EditorGUI.DisabledScope(queryTask != null))
            {
                EditorGUI.BeginChangeCheck();
                queryMode = EditorGUILayout.Popup("Query", queryMode, QueryModes);
                if (queryMode == 0)
                {
                    queryStatusOnly = EditorGUILayout.Toggle("Status only", queryStatusOnly);
                    if (!queryStatusOnly) queryMembers = EditorGUILayout.TextField("Resource GUID", queryMembers ?? string.Empty);
                }
                else if (queryMode == 1)
                {
                    querySearch = EditorGUILayout.TextField("Path fragment", querySearch ?? string.Empty);
                    queryTypeFilter = EditorGUILayout.Popup("Resource type", queryTypeFilter, new[] { "All supported", "Material", "Animation" });
                }
                else queryMembers = EditorGUILayout.TextField(queryMode == 2 ? "Source GUID" : "Target GUID", queryMembers ?? string.Empty);
                if (queryMode != 0) queryLimit = EditorGUILayout.IntField("Page size (1-200)", queryLimit);
                queryRequireFresh = EditorGUILayout.Toggle("Require fresh", queryRequireFresh);
                if (EditorGUI.EndChangeCheck()) ClearQueryPagination();
            }
            using (new EditorGUI.DisabledScope(!HasFormalConfiguration() || queryTask != null))
                if (GUILayout.Button(queryMode == 0 ? "Read Base" : "Read first page", GUILayout.Height(30f))) StartQuery();
            using (new EditorGUI.DisabledScope(!HasFormalConfiguration() || queryTask != null || queryMode == 0 || queryNextCursor == null))
                if (GUILayout.Button("Next page")) StartQuery(true);
            using (new EditorGUI.DisabledScope(queryTask == null || queryCancellation == null))
                if (GUILayout.Button("Cancel")) { ClearQueryPagination(); queryCancellation.Cancel(); }
            if (!string.IsNullOrEmpty(queryError)) EditorGUILayout.HelpBox(queryError, MessageType.Error);
            if (queryObservationSummary != null) EditorGUILayout.HelpBox(queryObservationSummary, MessageType.Info);
            if (queryResult != null) EditorGUILayout.TextArea(queryResult, GUILayout.MinHeight(180f));
        }

        private void ClearQueryPagination()
        {
            queryNextCursor = null;
            queryGeneration = null;
        }

        private void StartQuery(bool nextPage = false)
        {
            try
            {
                var cursor = nextPage ? queryNextCursor : null;
                var generation = nextPage ? queryGeneration : null;
                if (nextPage && (queryMode == 0 || cursor == null || generation == null))
                    throw new InvalidDataException("No matching next page is available.");
                if (!nextPage) ClearQueryPagination();
                queryRequestedCursor = cursor;
                queryCancellation = new CancellationTokenSource();
                queryPendingPage = queryMode != 0;
                if (queryPendingPage)
                {
                    var operation = queryMode == 1 ? "search_base" : queryMode == 2 ? "base_dependencies" : "base_references";
                    queryTask = UnityResDBFormalBaseQueryRunner.StartPage(controlStore.Paths.ProjectRoot, configuration,
                        operation, queryMode == 1 ? querySearch : null,
                        queryMode != 1 || queryTypeFilter == 0 ? null : queryTypeFilter == 1 ? "Material" : "Animation",
                        queryMode == 1 ? null : queryMembers, queryLimit, cursor, queryRequireFresh,
                        queryCancellation.Token, expectedGeneration: generation);
                }
                else queryTask = UnityResDBFormalBaseQueryRunner.Start(controlStore.Paths.ProjectRoot,
                    configuration, queryStatusOnly ? null : queryMembers, queryRequireFresh, queryCancellation.Token);
                queryBindingRecordSha256 = configuration.RecordSha256;
                queryResult = null; queryObservationSummary = null; queryError = null; queryState = "Reading published Base";
            }
            catch (Exception error)
            {
                ClearQueryPagination();
                queryCancellation?.Dispose(); queryCancellation = null; queryTask = null;
                queryState = "Rejected"; queryError = error.Message;
            }
        }

        private void ObserveQueryCompletion()
        {
            if (queryTask == null || !queryTask.IsCompleted) return;
            var completed = queryTask; queryTask = null;
            try
            {
                var result = completed.GetAwaiter().GetResult();
                if (!controlStore.TryReadConfiguration(out var current, out _) || current == null ||
                    current.RecordSha256 != queryBindingRecordSha256)
                {
                    ClearQueryPagination(); queryResult = null; queryState = "Discarded";
                    queryError = "The project binding changed."; return;
                }
                var root = UnityResDBJson.RequireObject(UnityResDBJson.Parse(Encoding.UTF8.GetBytes(result)), "Base");
                var observed = UnityResDBJson.RequireObject(root["result"], "Base");
                var data = UnityResDBJson.RequireObject(observed["data"], "Base");
                var proof = UnityResDBJson.RequireObject(observed["freshness"], "Base");
                queryObservationSummary = "Live observation: " + UnityResDBJson.RequireString(proof, "state", "Base") +
                    " (" + UnityResDBJson.RequireString(proof, "reason", "Base") + ")\nBasis: " +
                    UnityResDBJson.RequireString(proof, "basis", "Base") + "\nObserved / applied: " +
                    (proof["observed_watermark"]?.ToString() ?? "unknown") + " / " +
                    (proof["applied_watermark"]?.ToString() ?? "unknown") +
                    "\nStored coverage watermark: not_observed (static generation metadata).";
                if (queryPendingPage)
                {
                    var page = data;
                    queryGeneration = UnityResDBJson.RequireString(page, "generation", "Base");
                    queryNextCursor = page["next_cursor"] as string;
                    if (queryNextCursor != null && queryNextCursor == queryRequestedCursor)
                        throw new InvalidDataException("The service repeated the page cursor.");
                }
                queryResult = result; queryState = "Completed"; queryError = null;
            }
            catch (OperationCanceledException) { ClearQueryPagination(); queryState = "Cancelled"; queryError = null; }
            catch (Exception error) { ClearQueryPagination(); queryResult = null; queryObservationSummary = null; queryState = "Failed"; queryError = error.Message; }
            finally
            {
                queryCancellation?.Dispose(); queryCancellation = null; queryBindingRecordSha256 = null;
                queryRequestedCursor = null;
            }
        }

        private void InvalidateQueryEvidence()
        {
            ClearQueryPagination();
            queryResult = null;
            queryObservationSummary = null;
            queryBindingRecordSha256 = null;
            if (queryTask == null || queryCancellation == null)
            {
                queryState = "Idle";
                queryError = null;
                return;
            }
            var task = queryTask;
            var cancellation = queryCancellation;
            queryTask = null;
            queryCancellation = null;
            cancellation.Cancel();
            task.ContinueWith(completed =>
            {
                if (completed.IsFaulted)
                {
                    var ignored = completed.Exception;
                }
                cancellation.Dispose();
            }, TaskScheduler.Default);
            queryState = "Discarded";
            queryError = null;
        }

        private void RefreshParallelSettings()
        {
            if (parallelSettingsStore == null)
            {
                return;
            }

            parallelSettingsRepairProjectId = null;
            if (configuration == null)
            {
                parallelSettingsProjectId = null;
                parallelSettingsActive = null;
                parallelSettingsDraft = null;
                parallelSettingsDraftDirty = false;
                parallelSettingsValidation = null;
                parallelSettingsError = configurationError ??
                    "Initialize the project before configuring large-file processing.";
                return;
            }

            try
            {
                var trackedSettings = UnityResDBSettings.LoadWithoutAssetDatabase(
                    controlStore.Paths.ProjectRoot);
                var identityBinding = UnityResDBParallelSettingsIdentityBinding.Create(
                    configuration.ProjectId,
                    trackedSettings.ProjectId);
                var projectChanged = !string.Equals(
                    parallelSettingsProjectId,
                    identityBinding.CanonicalProjectId,
                    StringComparison.Ordinal);
                parallelSettingsProjectId = identityBinding.CanonicalProjectId;
                if (projectChanged)
                {
                    parallelSettingsActive = null;
                    parallelSettingsDraft = null;
                    parallelSettingsDraftDirty = false;
                }

                if (!parallelSettingsStore.TryLoad(
                        parallelSettingsProjectId,
                        out var active,
                        out var error))
                {
                    parallelSettingsActive = null;
                    parallelSettingsDraft = null;
                    parallelSettingsDraftDirty = false;
                    parallelSettingsValidation = null;
                    parallelSettingsError = error;
                    if (identityBinding.HasKnownGeneratedMismatch &&
                        parallelSettingsStore.CanRepairKnownGeneratedIdentity(
                            identityBinding.CanonicalProjectId,
                            identityBinding.KnownGeneratedProjectId))
                    {
                        parallelSettingsRepairProjectId =
                            identityBinding.KnownGeneratedProjectId;
                    }

                    return;
                }

                parallelSettingsError = null;
                if (parallelSettingsDraft == null || !parallelSettingsDraftDirty)
                {
                    parallelSettingsDraft = UnityResDBParallelSettingsDraft.FromSnapshot(active);
                    parallelSettingsDraftDirty = false;
                }

                parallelSettingsActive = active;
                parallelSettingsValidation = parallelSettingsDraft == null
                    ? null
                    : parallelSettingsDraft.Validate();
            }
            catch (Exception exception) when (IsParallelSettingsFailure(exception))
            {
                parallelSettingsActive = null;
                parallelSettingsDraft = null;
                parallelSettingsDraftDirty = false;
                parallelSettingsValidation = null;
                parallelSettingsError =
                    "Large-file settings could not be loaded." + System.Environment.NewLine +
                    exception.Message;
            }
        }

        private void RefreshExecutionProfile()
        {
            activeExecutionProfile = null;
            executionProfileRequest = null;
            executionProfileClaim = null;
            executionProfileAck = null;
            executionProfileError = null;
            if (executionProfileStore == null)
            {
                executionProfileError = "Build profile store is unavailable.";
                return;
            }

            try
            {
                activeExecutionProfile = executionProfileStore.ObserveActive();
                if (selectedExecutionProfileIndex < 0)
                {
                    var profiles = UnityResDBProductionExecutionProfileRegistry.Profiles;
                    selectedExecutionProfileIndex = 0;
                    for (var index = 0; index < profiles.Count; index++)
                    {
                        if (profiles[index].Target.Matches(activeExecutionProfile))
                        {
                            selectedExecutionProfileIndex = index;
                            break;
                        }
                    }
                }

                if (configuration == null)
                {
                    return;
                }

                if (controlStore.TryReadProfileActivationRequest(
                        out var request,
                        out var requestProfileError))
                {
                    if (request.Matches(configuration))
                    {
                        executionProfileRequest = request;
                    }
                    else
                    {
                        requestProfileError =
                            "Queued build profile change does not match the active project configuration.";
                    }
                }

                if (controlStore.TryReadProfileActivationClaim(
                        out var claim,
                        out var claimProfileError))
                {
                    if (claim.Matches(configuration))
                    {
                        executionProfileClaim = claim;
                    }
                    else
                    {
                        claimProfileError =
                            "Applying build profile change does not match the active project configuration.";
                    }
                }

                if (controlStore.TryReadProfileActivationAck(
                        out var ack,
                        out var ackProfileError))
                {
                    if (ack.Matches(configuration))
                    {
                        executionProfileAck = ack;
                    }
                    else
                    {
                        ackProfileError =
                            "Build profile acknowledgement does not match the active project configuration.";
                    }
                }

                executionProfileError = JoinErrors(
                    requestProfileError,
                    claimProfileError,
                    ackProfileError);
            }
            catch (Exception exception) when (IsExecutionProfileFailure(exception))
            {
                activeExecutionProfile = null;
                executionProfileRequest = null;
                executionProfileClaim = null;
                executionProfileAck = null;
                executionProfileError =
                    "Build profile state could not be loaded." + System.Environment.NewLine +
                    exception.Message;
            }
        }

        private void UpdateParallelSettingsDraftState()
        {
            if (parallelSettingsDraft == null)
            {
                parallelSettingsDraftDirty = false;
                parallelSettingsValidation = null;
                return;
            }

            parallelSettingsValidation = parallelSettingsDraft.Validate();
            if (!parallelSettingsValidation.IsValid || parallelSettingsActive == null ||
                string.IsNullOrEmpty(parallelSettingsProjectId))
            {
                parallelSettingsDraftDirty = true;
                return;
            }

            try
            {
                var candidateHash = UnityResDBParallelSettingsContract.ComputeConfigurationHash(
                    parallelSettingsProjectId,
                    parallelSettingsDraft.Mode,
                    UnityResDBParallelSettingsContract.MiBToBytes(
                        parallelSettingsDraft.ActivationThresholdMiB,
                        "activation threshold"),
                    UnityResDBParallelSettingsContract.MiBToBytes(
                        parallelSettingsDraft.TargetRangeMiB,
                        "target range"),
                    parallelSettingsDraft.DeadlineMilliseconds);
                parallelSettingsDraftDirty = !string.Equals(
                    candidateHash,
                    parallelSettingsActive.ConfigurationHash,
                    StringComparison.Ordinal);
            }
            catch (Exception exception) when (exception is InvalidDataException ||
                                               exception is OverflowException)
            {
                parallelSettingsDraftDirty = true;
            }
        }

        private void ApplyParallelSettings()
        {
            if (parallelSettingsStore == null || parallelSettingsDraft == null ||
                parallelSettingsActive == null || parallelSettingsValidation == null ||
                !parallelSettingsValidation.IsValid)
            {
                return;
            }

            var candidate = parallelSettingsDraft.Clone();
            RunAction(() =>
            {
                var result = parallelSettingsStore.Apply(
                    parallelSettingsProjectId,
                    candidate,
                    DateTime.UtcNow);
                parallelSettingsActive = result.Active;
                if (result.Receipt.Accepted)
                {
                    parallelSettingsDraft =
                        UnityResDBParallelSettingsDraft.FromSnapshot(result.Active);
                    parallelSettingsDraftDirty = false;
                    parallelSettingsValidation = parallelSettingsDraft.Validate();
                    actionMessage = result.Receipt.Decision == "unchanged"
                        ? "Large-file settings are unchanged."
                        : "Large-file settings applied for later attempts.";
                    return;
                }

                // Keep the invalid draft visible while the active profile remains intact.
                parallelSettingsDraft = candidate;
                parallelSettingsDraftDirty = true;
                parallelSettingsValidation = candidate.Validate();
                actionFailed = true;
                actionMessage = result.Receipt.ErrorMessage;
            });
        }

        private void ResetParallelSettingsDraft()
        {
            parallelSettingsDraft = UnityResDBParallelSettingsDraft.CreateDefault();
            UpdateParallelSettingsDraftState();
            actionFailed = false;
            actionMessage = "Draft reset to the reviewed default.";
            Repaint();
        }

        private void RepairParallelSettingsIdentity()
        {
            if (parallelSettingsStore == null ||
                string.IsNullOrEmpty(parallelSettingsProjectId) ||
                string.IsNullOrEmpty(parallelSettingsRepairProjectId))
            {
                return;
            }

            var knownGeneratedProjectId = parallelSettingsRepairProjectId;
            RunAction(() =>
            {
                parallelSettingsStore.RepairKnownGeneratedIdentity(
                    parallelSettingsProjectId,
                    knownGeneratedProjectId,
                    DateTime.UtcNow);
                actionMessage =
                    "Large-file settings repaired for the initialized project.";
            });
        }

        private void Enqueue(
            UnityResDBExternalCommandKind kind,
            long stopBudgetMilliseconds = 0)
        {
            RunAction(() =>
            {
                var command = controlStore.Enqueue(
                    kind,
                    Application.unityVersion,
                    DateTime.UtcNow,
                    stopBudgetMilliseconds);
                actionMessage = UnityResDBExternalCommand.KindToString(command.Kind) +
                    " request queued.";
            });
        }

        private bool TryGetFullRebuildStopBudget(out long milliseconds)
        {
            milliseconds = 0;
            if (!decimal.TryParse(
                    fullRebuildStopBudgetSeconds,
                    NumberStyles.Number,
                    CultureInfo.InvariantCulture,
                    out var seconds) || seconds <= 0)
            {
                return false;
            }
            if (seconds > int.MaxValue / 1000m)
            {
                return false;
            }
            var raw = decimal.Ceiling(seconds * 1000m);
            milliseconds = (long)raw;
            return true;
        }

        private void RunAction(Action action)
        {
            try
            {
                actionFailed = false;
                action();
            }
            catch (Exception exception) when (
                exception is IOException ||
                exception is UnauthorizedAccessException ||
                exception is InvalidDataException ||
                exception is InvalidOperationException ||
                exception is ArgumentException ||
                exception is System.Text.DecoderFallbackException ||
                exception is OverflowException)
            {
                actionFailed = true;
                actionMessage = exception.Message;
            }

            RefreshState();
            Repaint();
        }

        private static bool IsParallelSettingsFailure(Exception exception)
        {
            return exception is IOException ||
                exception is UnauthorizedAccessException ||
                exception is InvalidDataException ||
                exception is ArgumentException ||
                exception is System.Text.DecoderFallbackException ||
                exception is OverflowException;
        }

        private static bool IsExecutionProfileFailure(Exception exception)
        {
            return exception is IOException ||
                exception is UnauthorizedAccessException ||
                exception is InvalidDataException ||
                exception is ArgumentException ||
                exception is System.Text.DecoderFallbackException ||
                exception is OverflowException;
        }

        private void RefreshState()
        {
            if (controlStore == null)
            {
                return;
            }

            UnityResDBProjectRuntime.TryResolve(
                controlStore.Paths.ProjectRoot,
                out projectRuntime,
                out runtimeError);
            try
            {
                mcpRegistration = mcpStore == null ? null : mcpStore.Inspect();
                mcpError = null;
            }
            catch (Exception exception) when (
                exception is IOException ||
                exception is UnauthorizedAccessException ||
                exception is InvalidDataException ||
                exception is ArgumentException ||
                exception is System.Text.DecoderFallbackException ||
                exception is OverflowException)
            {
                mcpRegistration = null;
                mcpError = exception.Message;
            }

            controlStore.TryReadConfiguration(out configuration, out configurationError);
            if (configuration != null && !configuration.MatchesProject(
                    controlStore.Paths.ProjectRoot,
                    Application.unityVersion))
            {
                configurationError = "Project configuration does not match this project, package, or Unity version.";
                configuration = null;
            }
            else if (configuration != null && configuration.IsFormalBinding &&
                !TryValidateFormalConfiguration(configuration, out var bindingError))
            {
                configurationError = bindingError;
            }

            RefreshParallelSettings();
            RefreshExecutionProfile();
            RefreshObservationRecovery();

            if (configuration == null)
            {
                serviceStatus = null;
                indexRequest = null;
                indexClaim = null;
                runControlRequest = null;
                cancelRequest = null;
                statusError = null;
                requestError = null;
                nextRefreshAt = EditorApplication.timeSinceStartup + RefreshIntervalSeconds;
                return;
            }

            controlStore.TryReadStatus(out serviceStatus, out statusError);
            controlStore.TryReadCommand(
                UnityResDBExternalCommandSlot.Index,
                out indexRequest,
                out var indexError);
            controlStore.TryReadClaim(
                UnityResDBExternalCommandSlot.Index,
                out indexClaim,
                out var indexClaimError);
            controlStore.TryReadCommand(
                UnityResDBExternalCommandSlot.RunControl,
                out runControlRequest,
                out var runError);
            controlStore.TryReadCommand(
                UnityResDBExternalCommandSlot.Cancel,
                out cancelRequest,
                out var cancelError);
            requestError = JoinErrors(
                JoinErrors(indexError, indexClaimError),
                runError,
                cancelError);

            if (serviceStatus != null && !serviceStatus.Matches(configuration))
            {
                statusError = "Project Service status does not match the active project configuration.";
                serviceStatus = null;
            }

            ValidatePending(indexRequest, "index request");
            ValidatePending(indexClaim, "index claim");
            ValidatePending(runControlRequest, "run-control request");
            ValidatePending(cancelRequest, "cancel request");

            nextRefreshAt = EditorApplication.timeSinceStartup + RefreshIntervalSeconds;
        }

        private bool HasPublishedCommandCompletionFailure()
        {
            return serviceStatus != null &&
                serviceStatus.HasPublishedCommandCompletionFailure;
        }

        private bool TryValidateFormalConfiguration(
            UnityResDBExternalProjectConfiguration candidate,
            out string error)
        {
            try
            {
                var settings = UnityResDBProjectBindingSettings.Load(
                    controlStore.Paths.ProjectRoot);
                settings.RequireFormalProducerProtocol();
                if (!candidate.MatchesSettings(
                        settings.ProjectId,
                        settings.InstanceId,
                        settings.SettingsHash,
                        settings.Roots,
                        settings.Excludes))
                {
                    error = "Formal project binding does not match authoritative settings.";
                    return false;
                }

                error = null;
                return true;
            }
            catch (Exception exception) when (
                exception is ArgumentException ||
                exception is IOException ||
                exception is UnauthorizedAccessException ||
                exception is InvalidDataException ||
                exception is System.Text.DecoderFallbackException ||
                exception is OverflowException)
            {
                error = "Authoritative Unity ResDB settings are unavailable or invalid." +
                    System.Environment.NewLine + exception.Message;
                return false;
            }
        }

        private void ValidatePending(UnityResDBExternalCommand command, string description)
        {
            if (command != null && !command.Matches(configuration))
            {
                requestError = JoinErrors(
                    requestError,
                    "Pending " + description + " does not match the active project configuration.");
            }
        }

        private void DrawControlErrors()
        {
            if (!string.IsNullOrEmpty(configurationError))
            {
                EditorGUILayout.HelpBox(configurationError, MessageType.Error);
            }

            if (!string.IsNullOrEmpty(statusError))
            {
                EditorGUILayout.HelpBox(statusError, MessageType.Error);
            }

            if (!string.IsNullOrEmpty(requestError))
            {
                EditorGUILayout.HelpBox(requestError, MessageType.Error);
            }
        }

        private void DrawActionMessage()
        {
            if (string.IsNullOrEmpty(actionMessage))
            {
                return;
            }

            EditorGUILayout.Space(12f);
            EditorGUILayout.HelpBox(
                actionMessage,
                actionFailed ? MessageType.Error : MessageType.Info);
        }

        private string GetConfigurationState()
        {
            if (!string.IsNullOrEmpty(configurationError))
            {
                return "Invalid";
            }

            if (configuration == null)
            {
                return "Not initialized";
            }

            if (!configuration.IsFormalBinding)
            {
                return "Legacy binding; initialization required";
            }

            return configuration.CaptureEnabled == true
                ? "Initialized"
                : "Initialized; capture disabled";
        }

        private bool HasFormalConfiguration()
        {
            return configuration != null &&
                configuration.IsFormalBinding &&
                string.IsNullOrEmpty(configurationError);
        }

        private static void DrawSectionTitle(string value)
        {
            EditorGUILayout.LabelField(value, EditorStyles.boldLabel);
            EditorGUILayout.Space(5f);
        }

        private static bool DrawActionButton(string label, string disabledReason, float height)
        {
            bool pressed;
            using (new EditorGUI.DisabledScope(!string.IsNullOrEmpty(disabledReason)))
            {
                pressed = GUILayout.Button(label, GUILayout.Height(height));
            }
            DrawDisabledReason(disabledReason);
            return pressed;
        }

        private static void DrawDisabledReason(string reason, MessageType type = MessageType.Info)
        {
            if (!string.IsNullOrEmpty(reason)) EditorGUILayout.HelpBox(reason, type);
        }

        private static void DrawValue(string label, string value)
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                EditorGUILayout.LabelField(label, GUILayout.Width(145f));
                EditorGUILayout.SelectableLabel(
                    value ?? string.Empty,
                    EditorStyles.wordWrappedLabel,
                    GUILayout.Height(Math.Max(EditorGUIUtility.singleLineHeight,
                        EditorStyles.wordWrappedLabel.CalcHeight(new GUIContent(value ?? string.Empty),
                            Math.Max(160f, EditorGUIUtility.currentViewWidth - 185f)))));
            }
        }

        private static string FormatParallelSettingsSource(string source)
        {
            return source == UnityResDBParallelSettingsContract.ReviewedDefaultSource
                ? "Reviewed default"
                : "Project override";
        }

        private static string FormatReviewedDefault()
        {
            return UnityResDBParallelSettingsContract.ModeToString(
                       UnityResDBLargeFileProcessingMode.Automatic) + " / " +
                UnityResDBParallelSettingsContract.PreviewActivationThresholdMiB.ToString(
                    CultureInfo.InvariantCulture) + " MiB / " +
                UnityResDBParallelSettingsContract.PreviewTargetRangeMiB.ToString(
                    CultureInfo.InvariantCulture) + " MiB / " +
                UnityResDBParallelSettingsContract.PreviewDeadlineMilliseconds.ToString(
                    CultureInfo.InvariantCulture) + " ms";
        }

        private static string FormatMiB(long bytes)
        {
            return (bytes / UnityResDBParallelSettingsContract.BytesPerMiB).ToString(
                CultureInfo.InvariantCulture) + " MiB";
        }

        private static string FormatMilliseconds(long value)
        {
            return TimeSpan.FromMilliseconds(value).ToString("c", CultureInfo.InvariantCulture);
        }

        private static string FormatMcpState(UnityResDBCodexMcpRegistrationState value)
        {
            switch (value)
            {
                case UnityResDBCodexMcpRegistrationState.Missing: return "Not configured";
                case UnityResDBCodexMcpRegistrationState.Configured: return "Configured";
                case UnityResDBCodexMcpRegistrationState.RepairRequired: return "Repair required";
                case UnityResDBCodexMcpRegistrationState.Conflict: return "Conflict";
                default: throw new ArgumentOutOfRangeException(nameof(value));
            }
        }

        private string MakeProjectRelative(string path)
        {
            var projectRoot = controlStore.Paths.ProjectRoot.TrimEnd(
                Path.DirectorySeparatorChar,
                Path.AltDirectorySeparatorChar);
            var fullPath = Path.GetFullPath(path);
            if (fullPath.StartsWith(
                    projectRoot + Path.DirectorySeparatorChar,
                    StringComparison.OrdinalIgnoreCase))
            {
                return fullPath.Substring(projectRoot.Length + 1).Replace('\\', '/');
            }

            return "Unavailable";
        }

        private static string JoinErrors(params string[] errors)
        {
            string result = null;
            foreach (var error in errors)
            {
                if (string.IsNullOrEmpty(error))
                {
                    continue;
                }

                result = result == null ? error : result + System.Environment.NewLine + error;
            }

            return result;
        }
    }
}
