using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEditor;
using UnityEditor.TestTools.TestRunner.Api;
using UnityEngine;
using RiceWithoutIce.UnityResDB.Editor;

public sealed class UnityResDBValidationWindow : EditorWindow
{
    private const double ValidationRequestPollIntervalSeconds = 1d;

    private static double nextValidationRequestPollAt;
    private Vector2 reportScroll;
    private int measurementMode;

    [MenuItem("Tools/Unity ResDB/Fixture Tests")]
    private static void Open()
    {
        var window = GetWindow<UnityResDBValidationWindow>();
        window.titleContent = new GUIContent("ResDB Tests");
        window.minSize = new Vector2(480f, 420f);
        window.Show();
    }

    [MenuItem("Tools/Unity ResDB/Run Package Tests _F8")]
    private static void RunPackageTests()
    {
        UnityResDBFixtureTestRun.Start();
    }

    [InitializeOnLoadMethod]
    private static void InstallValidationRequestPolling()
    {
        EditorApplication.update -= PollValidationRequests;
        EditorApplication.update += PollValidationRequests;
        TryRunValidationRequests();
    }

    private static void PollValidationRequests()
    {
        var now = EditorApplication.timeSinceStartup;
        if (now < nextValidationRequestPollAt)
        {
            return;
        }

        nextValidationRequestPollAt = now + ValidationRequestPollIntervalSeconds;
        TryRunValidationRequests();
    }

    private static void TryRunValidationRequests()
    {
        TryRunRequestedPackageTests();
        TryRunRequestedMeasurement();
    }

    private static void TryRunRequestedPackageTests()
    {
        var requestPath = Path.GetFullPath(Path.Combine(
            Application.dataPath,
            "../Library/ResDB/Validation/run-package-tests.request"));
        if (!File.Exists(requestPath))
        {
            return;
        }

        if (UnityResDBFixtureTestRun.Start())
        {
            File.Delete(requestPath);
        }
    }

    private static void TryRunRequestedMeasurement()
    {
        var requestPath = Path.GetFullPath(Path.Combine(
            Application.dataPath,
            "../Library/ResDB/Validation/run-measurement.request"));
        if (!File.Exists(requestPath) || UnityResDBFixtureTestRun.IsRunning ||
            UnityResDBMeasurementController.IsRunning)
        {
            return;
        }

        var requestedMode = File.ReadAllText(requestPath).Trim();
        UnityResDBMeasurementRunMode mode;
        if (string.Equals(requestedMode, "cold", StringComparison.Ordinal))
        {
            mode = UnityResDBMeasurementRunMode.Cold;
        }
        else if (string.Equals(requestedMode, "warm", StringComparison.Ordinal))
        {
            mode = UnityResDBMeasurementRunMode.Warm;
        }
        else
        {
            Debug.LogError("Unity ResDB measurement request must contain cold or warm.");
            File.Delete(requestPath);
            return;
        }

        if (UnityResDBMeasurementController.Start(mode))
        {
            File.Delete(requestPath);
        }
    }

    private void OnEnable()
    {
        UnityResDBFixtureTestRun.Changed += Repaint;
        UnityResDBMeasurementController.Changed += Repaint;
    }

    private void OnDisable()
    {
        UnityResDBFixtureTestRun.Changed -= Repaint;
        UnityResDBMeasurementController.Changed -= Repaint;
    }

    private void OnInspectorUpdate()
    {
        if (UnityResDBFixtureTestRun.IsRunning || UnityResDBMeasurementController.IsRunning)
        {
            Repaint();
        }
    }

    private void OnGUI()
    {
        EditorGUILayout.Space(8f);
        EditorGUILayout.LabelField("Package Validation", EditorStyles.boldLabel);
        EditorGUILayout.Space(4f);

        var editorBusy = EditorApplication.isCompiling ||
            EditorApplication.isUpdating ||
            EditorApplication.isPlayingOrWillChangePlaymode;
        using (new EditorGUI.DisabledScope(
            UnityResDBFixtureTestRun.IsRunning ||
            UnityResDBMeasurementController.IsRunning ||
            editorBusy))
        {
            var label = UnityResDBFixtureTestRun.IsRunning
                ? "Running..."
                : "Run Package Tests";
            if (GUILayout.Button(label, GUILayout.Height(30f)))
            {
                UnityResDBFixtureTestRun.Start();
            }
        }

        EditorGUILayout.Space(12f);
        DrawMeasurement(editorBusy);
        EditorGUILayout.Space(12f);
        DrawStatus(editorBusy);
    }

    private void DrawMeasurement(bool editorBusy)
    {
        EditorGUILayout.LabelField("Large Project Measurement", EditorStyles.boldLabel);
        EditorGUILayout.Space(4f);
        using (new EditorGUI.DisabledScope(UnityResDBMeasurementController.IsRunning))
        {
            measurementMode = GUILayout.Toolbar(
                measurementMode,
                new[] { "Cold", "Warm" });
        }

        EditorGUILayout.BeginHorizontal();
        using (new EditorGUI.DisabledScope(
            UnityResDBMeasurementController.IsRunning ||
            UnityResDBFixtureTestRun.IsRunning ||
            editorBusy))
        {
            if (GUILayout.Button("Run Measurement", GUILayout.Height(28f)))
            {
                UnityResDBMeasurementController.Start(
                    measurementMode == 0
                        ? UnityResDBMeasurementRunMode.Cold
                        : UnityResDBMeasurementRunMode.Warm);
            }
        }

        using (new EditorGUI.DisabledScope(!UnityResDBMeasurementController.IsRunning))
        {
            if (GUILayout.Button("Cancel", GUILayout.Width(90f), GUILayout.Height(28f)))
            {
                UnityResDBMeasurementController.Cancel();
            }
        }

        EditorGUILayout.EndHorizontal();
        EditorGUILayout.HelpBox(
            UnityResDBMeasurementController.LastSummary,
            MessageType.Info);
        var reportPath = UnityResDBMeasurementController.LastReportPath;
        using (new EditorGUI.DisabledScope(
            string.IsNullOrEmpty(reportPath) || !File.Exists(reportPath)))
        {
            if (GUILayout.Button("Reveal Measurement Report"))
            {
                EditorUtility.RevealInFinder(reportPath);
            }
        }
    }

    private void DrawStatus(bool editorBusy)
    {
        if (editorBusy && !UnityResDBFixtureTestRun.IsRunning)
        {
            EditorGUILayout.HelpBox(
                "Unity is compiling, importing assets, or changing Play Mode.",
                MessageType.Info);
        }
        else
        {
            var report = UnityResDBFixtureTestRun.LastReport;
            var messageType = string.IsNullOrEmpty(report)
                ? MessageType.None
                : UnityResDBFixtureTestRun.LastReportIsCurrent && report.Contains("VERDICT=PASSED")
                    ? MessageType.Info
                    : UnityResDBFixtureTestRun.LastReportIsCurrent
                        ? MessageType.Error
                        : MessageType.Warning;
            EditorGUILayout.HelpBox(UnityResDBFixtureTestRun.LastSummary, messageType);
        }

        var latestReport = UnityResDBFixtureTestRun.LastReport;
        if (string.IsNullOrEmpty(latestReport))
        {
            return;
        }

        EditorGUILayout.Space(4f);
        EditorGUILayout.LabelField("Latest Result", EditorStyles.boldLabel);
        var reportStyle = new GUIStyle(EditorStyles.textArea)
        {
            wordWrap = true
        };
        var reportWidth = Mathf.Max(200f, position.width - 36f);
        var reportHeight = reportStyle.CalcHeight(new GUIContent(latestReport), reportWidth);
        reportScroll = EditorGUILayout.BeginScrollView(
            reportScroll,
            GUILayout.MinHeight(130f),
            GUILayout.ExpandHeight(true));
        EditorGUILayout.SelectableLabel(
            latestReport,
            reportStyle,
            GUILayout.Height(Mathf.Max(130f, reportHeight)));
        EditorGUILayout.EndScrollView();

        if (GUILayout.Button("Reveal Result"))
        {
            EditorUtility.RevealInFinder(UnityResDBFixtureTestRun.ResultPath);
        }
    }
}

internal static class UnityResDBFixtureTestRun
{
    private const string TestAssembly = "RiceWithoutIce.UnityResDB.Editor.Tests";
    private const string CapacityTestAssembly =
        "RiceWithoutIce.UnityResDB.Editor.CapacityTests";
    private const int ExpectedRegularTestCount = 332;
    private const int ExpectedCapacityExclusionCount = 1;
    private const int ExpectedDiscoveredTestCount =
        ExpectedRegularTestCount + ExpectedCapacityExclusionCount;
    private const string ExpectedCapacityTest =
        "RiceWithoutIce.UnityResDB.Editor.Tests.StagedSnapshotCapacityTests." +
        "HundredThousandAssetsAndFiveHundredThousandEdgesStayBounded";
    private const string SuiteRevision = "integration-c-service-adapter-v1";

    private static string lastReport;
    private static string runStartedUtc;
    private static TestRunnerApi api;
    private static ResultCallbacks callbacks;
    private static int discoveredRegularTestCount;
    private static int discoveredCapacityTestCount;
    private static string capacityTestRunState;
    private static bool capacityCategoryPresent;

    public static event Action Changed;

    public static bool IsRunning { get; private set; }

    public static string ResultPath => Path.GetFullPath(
        Path.Combine(Application.dataPath, "../Library/ResDB/Validation/package-latest.txt"));

    public static string LastReport
    {
        get
        {
            if (lastReport == null)
            {
                lastReport = File.Exists(ResultPath) ? File.ReadAllText(ResultPath) : string.Empty;
            }

            return lastReport;
        }
    }

    public static bool LastReportIsCurrent =>
        ReadValue(LastReport, "SUITE_REVISION=") == SuiteRevision &&
        ReadValue(LastReport, "EXPECTED_TEST_COUNT=") ==
            ExpectedRegularTestCount.ToString(CultureInfo.InvariantCulture) &&
        ReadValue(LastReport, "EXPECTED_DISCOVERED_TEST_COUNT=") ==
            ExpectedDiscoveredTestCount.ToString(CultureInfo.InvariantCulture) &&
        ReadValue(LastReport, "EXPECTED_CAPACITY_EXCLUSION_COUNT=") ==
            ExpectedCapacityExclusionCount.ToString(CultureInfo.InvariantCulture);

    public static string LastSummary
    {
        get
        {
            if (IsRunning)
            {
                return "Package tests are running.";
            }

            if (string.IsNullOrEmpty(LastReport))
            {
                return "No package test result is available.";
            }

            if (!LastReportIsCurrent)
            {
                return string.Format(
                    CultureInfo.InvariantCulture,
                    "Previous result is suite {0} with {1} regular tests; the current suite is {2} with {3} regular tests plus one excluded capacity test. Run the tests again.",
                    ReadValue(LastReport, "SUITE_REVISION="),
                    ReadValue(LastReport, "EXPECTED_TEST_COUNT="),
                    SuiteRevision,
                    ExpectedRegularTestCount);
            }

            return string.Format(
                CultureInfo.InvariantCulture,
                "{0}: {1}/{2} regular tests passed, {3} failed; capacity test excluded: {4}.",
                ReadValue(LastReport, "VERDICT="),
                ReadValue(LastReport, "PASS_COUNT="),
                ReadValue(LastReport, "EXPECTED_TEST_COUNT="),
                ReadValue(LastReport, "FAIL_COUNT="),
                ReadValue(LastReport, "CAPACITY_TEST_EXCLUDED="));
        }
    }

    public static bool Start()
    {
        if (IsRunning ||
            UnityResDBMeasurementController.IsRunning ||
            EditorApplication.isCompiling ||
            EditorApplication.isUpdating ||
            EditorApplication.isPlayingOrWillChangePlaymode)
        {
            return false;
        }

        IsRunning = true;
        lastReport = string.Empty;
        runStartedUtc = FormatUtc(DateTime.UtcNow);
        discoveredRegularTestCount = 0;
        discoveredCapacityTestCount = 0;
        capacityTestRunState = string.Empty;
        capacityCategoryPresent = false;
        NotifyChanged();

        try
        {
            api = ScriptableObject.CreateInstance<TestRunnerApi>();
            api.RetrieveTestList(TestMode.EditMode, OnTestTreeRetrieved);
        }
        catch (Exception exception)
        {
            StoreRunError("RUNNER_EXCEPTION", exception.ToString());
            Debug.LogException(exception);
            CompleteRun();
        }

        return true;
    }

    private static void OnTestTreeRetrieved(ITestAdaptor root)
    {
        if (!IsRunning || api == null)
        {
            return;
        }

        try
        {
            var regularAssembly = FindTestAssembly(root, TestAssembly);
            var capacityAssembly = FindTestAssembly(root, CapacityTestAssembly);
            if (regularAssembly == null || capacityAssembly == null)
            {
                throw new InvalidOperationException(
                    "The regular and capacity test assemblies must both be discoverable.");
            }

            discoveredRegularTestCount = regularAssembly.TestCaseCount;
            var capacityTests = new List<ITestAdaptor>();
            AppendLeafTests(capacityAssembly, capacityTests);
            discoveredCapacityTestCount = capacityTests.Count;
            if (FindLeafTest(regularAssembly, ExpectedCapacityTest) != null)
            {
                throw new InvalidOperationException(
                    "The explicit capacity test must not belong to the regular assembly.");
            }

            if (capacityTests.Count != ExpectedCapacityExclusionCount ||
                !string.Equals(
                    capacityTests[0].FullName,
                    ExpectedCapacityTest,
                    StringComparison.Ordinal))
            {
                throw new InvalidOperationException(
                    "The capacity assembly must contain only the expected capacity test.");
            }

            capacityTestRunState = Convert.ToString(
                capacityTests[0].RunState,
                CultureInfo.InvariantCulture) ?? string.Empty;
            capacityCategoryPresent = Array.Exists(
                capacityTests[0].Categories ?? Array.Empty<string>(),
                category => string.Equals(category, "Capacity", StringComparison.Ordinal));
            if (!string.Equals(capacityTestRunState, "Explicit", StringComparison.Ordinal) ||
                !capacityCategoryPresent)
            {
                throw new InvalidOperationException(
                    "The capacity test must remain [Explicit][Category(\"Capacity\")].");
            }

            callbacks = new ResultCallbacks();
            api.RegisterCallbacks(callbacks);
            api.Execute(new ExecutionSettings(new Filter
            {
                testMode = TestMode.EditMode,
                assemblyNames = new[] { TestAssembly }
            }));
        }
        catch (Exception exception)
        {
            StoreRunError("DISCOVERY_EXCEPTION", exception.ToString());
            Debug.LogException(exception);
            CompleteRun();
        }
    }

    private static void ScheduleCompletion()
    {
        EditorApplication.delayCall -= CompleteRun;
        EditorApplication.delayCall += CompleteRun;
    }

    private static void CompleteRun()
    {
        EditorApplication.delayCall -= CompleteRun;
        var completedApi = api;
        var completedCallbacks = callbacks;
        api = null;
        callbacks = null;

        try
        {
            if (completedApi != null && completedCallbacks != null)
            {
                completedApi.UnregisterCallbacks(completedCallbacks);
            }
        }
        catch (Exception exception)
        {
            Debug.LogException(exception);
        }

        try
        {
            if (completedApi != null)
            {
                UnityEngine.Object.DestroyImmediate(completedApi);
            }
        }
        catch (Exception exception)
        {
            Debug.LogException(exception);
        }
        finally
        {
            IsRunning = false;
            NotifyChanged();
        }
    }

    private static void Finish(ITestResultAdaptor result)
    {
        var totalDiscoveredTestCount =
            discoveredRegularTestCount + discoveredCapacityTestCount;
        var executionResultCount = CountLeafResults(result);
        var capacityTestExcluded =
            discoveredCapacityTestCount == ExpectedCapacityExclusionCount &&
            string.Equals(capacityTestRunState, "Explicit", StringComparison.Ordinal) &&
            capacityCategoryPresent;
        var passed = totalDiscoveredTestCount == ExpectedDiscoveredTestCount &&
            discoveredRegularTestCount == ExpectedRegularTestCount &&
            executionResultCount == ExpectedRegularTestCount &&
            result.PassCount == ExpectedRegularTestCount &&
            result.FailCount == 0 &&
            result.SkipCount == 0 &&
            result.InconclusiveCount == 0 &&
            capacityTestExcluded;
        var lines = new List<string>
        {
            "VERDICT=" + (passed ? "PASSED" : "FAILED"),
            "SUITE_REVISION=" + SuiteRevision,
            "RUN_STARTED_UTC=" + (runStartedUtc ?? "unknown"),
            "RUN_FINISHED_UTC=" + FormatUtc(DateTime.UtcNow),
            "UNITY_VERSION=" + Application.unityVersion,
            "PACKAGE_VERSION=" + ReadPackageVersion(),
            "RESULT_STATE=" + result.ResultState,
            "EXPECTED_TEST_COUNT=" + ExpectedRegularTestCount,
            "EXPECTED_DISCOVERED_TEST_COUNT=" + ExpectedDiscoveredTestCount,
            "EXPECTED_CAPACITY_EXCLUSION_COUNT=" + ExpectedCapacityExclusionCount,
            "DISCOVERED_TEST_COUNT=" + totalDiscoveredTestCount,
            "REGULAR_DISCOVERED_TEST_COUNT=" + discoveredRegularTestCount,
            "EXECUTION_DISCOVERED_TEST_COUNT=" + executionResultCount,
            "CAPACITY_DISCOVERED_TEST_COUNT=" + discoveredCapacityTestCount,
            "PASS_COUNT=" + result.PassCount,
            "FAIL_COUNT=" + result.FailCount,
            "SKIP_COUNT=" + result.SkipCount,
            "INCONCLUSIVE_COUNT=" + result.InconclusiveCount,
            "CAPACITY_TEST_ASSEMBLY=" + CapacityTestAssembly,
            "CAPACITY_TEST=" + ExpectedCapacityTest,
            "CAPACITY_TEST_RUN_STATE=" + Sanitize(capacityTestRunState),
            "CAPACITY_TEST_CATEGORY_PRESENT=" +
                capacityCategoryPresent.ToString().ToLowerInvariant(),
            "CAPACITY_EXCLUSION_COUNT=" +
                (capacityTestExcluded ? 1 : 0).ToString(CultureInfo.InvariantCulture),
            "CAPACITY_TEST_RESULT_STATE=excluded_before_execution",
            "CAPACITY_TEST_EXCLUDED=" + capacityTestExcluded.ToString().ToLowerInvariant(),
            "DURATION_SECONDS=" + result.Duration.ToString("R", CultureInfo.InvariantCulture)
        };
        AppendLeafResults(result, lines);
        StoreReport(string.Join("\n", lines) + "\n");
        Debug.Log("UNITY_RESDB_PACKAGE_TESTS " + (passed ? "PASSED" : "FAILED"));
    }

    private static void StoreReport(string report)
    {
        lastReport = report;
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(ResultPath));
            File.WriteAllText(ResultPath, report);
        }
        catch (Exception exception)
        {
            lastReport = "VERDICT=ERROR\nRUNNER_EXCEPTION=" + Sanitize(exception.ToString()) + "\n";
            Debug.LogException(exception);
        }
    }

    private static void StoreRunError(string key, string value)
    {
        var totalDiscoveredTestCount =
            discoveredRegularTestCount + discoveredCapacityTestCount;
        StoreReport(string.Join("\n", new[]
        {
            "VERDICT=ERROR",
            "SUITE_REVISION=" + SuiteRevision,
            "RUN_STARTED_UTC=" + (runStartedUtc ?? "unknown"),
            "RUN_FINISHED_UTC=" + FormatUtc(DateTime.UtcNow),
            "UNITY_VERSION=" + Application.unityVersion,
            "PACKAGE_VERSION=" + ReadPackageVersion(),
            "EXPECTED_TEST_COUNT=" + ExpectedRegularTestCount,
            "EXPECTED_DISCOVERED_TEST_COUNT=" + ExpectedDiscoveredTestCount,
            "EXPECTED_CAPACITY_EXCLUSION_COUNT=" + ExpectedCapacityExclusionCount,
            "DISCOVERED_TEST_COUNT=" + totalDiscoveredTestCount,
            "REGULAR_DISCOVERED_TEST_COUNT=" + discoveredRegularTestCount,
            "CAPACITY_DISCOVERED_TEST_COUNT=" + discoveredCapacityTestCount,
            "CAPACITY_TEST_RUN_STATE=" + Sanitize(capacityTestRunState),
            "CAPACITY_TEST_CATEGORY_PRESENT=" +
                capacityCategoryPresent.ToString().ToLowerInvariant(),
            key + "=" + Sanitize(value)
        }) + "\n");
    }

    private static ITestAdaptor FindTestAssembly(ITestAdaptor node, string assemblyName)
    {
        if (node == null)
        {
            return null;
        }

        if (node.IsTestAssembly &&
            (string.Equals(node.Name, assemblyName, StringComparison.Ordinal) ||
             string.Equals(node.Name, assemblyName + ".dll", StringComparison.Ordinal) ||
             string.Equals(node.FullName, assemblyName, StringComparison.Ordinal) ||
             string.Equals(node.FullName, assemblyName + ".dll", StringComparison.Ordinal)))
        {
            return node;
        }

        if (!node.HasChildren)
        {
            return null;
        }

        foreach (var child in node.Children)
        {
            var match = FindTestAssembly(child, assemblyName);
            if (match != null)
            {
                return match;
            }
        }

        return null;
    }

    private static ITestAdaptor FindLeafTest(ITestAdaptor node, string fullName)
    {
        if (!node.HasChildren)
        {
            return string.Equals(node.FullName, fullName, StringComparison.Ordinal) ? node : null;
        }

        foreach (var child in node.Children)
        {
            var match = FindLeafTest(child, fullName);
            if (match != null)
            {
                return match;
            }
        }

        return null;
    }

    private static void AppendLeafTests(ITestAdaptor node, ICollection<ITestAdaptor> leaves)
    {
        if (!node.HasChildren)
        {
            leaves.Add(node);
            return;
        }

        foreach (var child in node.Children)
        {
            AppendLeafTests(child, leaves);
        }
    }

    private static void AppendLeafResults(ITestResultAdaptor result, ICollection<string> lines)
    {
        if (!result.HasChildren)
        {
            lines.Add(
                "TEST=" + result.FullName +
                "\tSTATE=" + result.ResultState +
                "\tDURATION_SECONDS=" +
                    result.Duration.ToString("R", CultureInfo.InvariantCulture) +
                "\tMESSAGE=" + Sanitize(result.Message) +
                "\tSTACKTRACE=" + Sanitize(result.StackTrace));
            return;
        }

        foreach (var child in result.Children)
        {
            AppendLeafResults(child, lines);
        }
    }

    private static int CountLeafResults(ITestResultAdaptor result)
    {
        if (!result.HasChildren)
        {
            return 1;
        }

        var count = 0;
        foreach (var child in result.Children)
        {
            count += CountLeafResults(child);
        }

        return count;
    }

    private static string Sanitize(string value)
    {
        return string.IsNullOrEmpty(value)
            ? string.Empty
            : value.Replace("\r", " ").Replace("\n", " ").Replace("\t", " ");
    }

    private static string ReadValue(string report, string prefix)
    {
        using (var reader = new StringReader(report))
        {
            string line;
            while ((line = reader.ReadLine()) != null)
            {
                if (line.StartsWith(prefix, StringComparison.Ordinal))
                {
                    return line.Substring(prefix.Length);
                }
            }
        }

        return "unknown";
    }

    private static string ReadPackageVersion()
    {
        try
        {
            var package = UnityEditor.PackageManager.PackageInfo.FindForAssetPath(
                "Packages/com.rice.unity-resdb/package.json");
            return package == null ? "unknown" : package.version;
        }
        catch (Exception)
        {
            return "unknown";
        }
    }

    private static string FormatUtc(DateTime value)
    {
        return value.ToUniversalTime().ToString(
            "yyyy-MM-dd'T'HH:mm:ss.fff'Z'",
            CultureInfo.InvariantCulture);
    }

    private static void NotifyChanged()
    {
        Changed?.Invoke();
    }

    private sealed class ResultCallbacks : IErrorCallbacks
    {
        public bool CompletionReceived { get; private set; }

        public void RunStarted(ITestAdaptor testsToRun)
        {
        }

        public void RunFinished(ITestResultAdaptor result)
        {
            if (CompletionReceived)
            {
                return;
            }

            CompletionReceived = true;
            try
            {
                Finish(result);
            }
            catch (Exception exception)
            {
                StoreReport(
                    "VERDICT=ERROR\nRUNNER_EXCEPTION=" +
                    Sanitize(exception.ToString()) +
                    "\n");
                Debug.LogException(exception);
            }
            finally
            {
                ScheduleCompletion();
            }
        }

        public void TestStarted(ITestAdaptor test)
        {
        }

        public void TestFinished(ITestResultAdaptor result)
        {
        }

        public void OnError(string message)
        {
            if (CompletionReceived)
            {
                return;
            }

            CompletionReceived = true;
            StoreRunError("RUNNER_ERROR", message);
            ScheduleCompletion();
        }
    }
}
