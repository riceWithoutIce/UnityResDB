using System.Diagnostics;
using System.Text;
using System.Text.Json;
using Rice.UnityResDB.ProjectService;

namespace Rice.UnityResDB.Sidecar.Tests;

internal static class RepresentativeCliFocusedTests
{
    private const int MaximumProcessOutputBytes = 16 * 1024;
    private const int ProcessTimeoutMilliseconds = 30_000;

    public static int Run(string sidecarExecutable)
    {
        if (!File.Exists(sidecarExecutable) ||
            !string.Equals(
                Path.GetFileName(sidecarExecutable),
                "UnityResDB.Sidecar.exe",
                StringComparison.Ordinal))
        {
            Console.Error.WriteLine("Focused representative CLI requires a published Sidecar.");
            return 1;
        }

        using var fixture = SyntheticProjectFixture.Create();
        var tests = new List<FocusedResult>
        {
            RunOne("representative_route_preserves_raw_tail_and_exit_code", RawTailAndExitCode),
            RunOne("representative_help_has_exact_production_allowlist", () =>
                HelpHasExactAllowlist(sidecarExecutable)),
            RunOne("representative_prepare_accepts_repeated_options", () =>
                PrepareAcceptsRepeatedOptions(sidecarExecutable, fixture.Root)),
            RunOne("representative_failures_are_sanitized", () =>
                FailuresAreSanitized(sidecarExecutable, fixture.Root)),
            RunOne("representative_non_allowlisted_command_is_rejected", () =>
                NonAllowlistedCommandIsRejected(sidecarExecutable))
        };

        foreach (var result in tests)
        {
            Console.WriteLine(
                (result.Passed ? "PASS " : "FAIL ") + result.Name + " " +
                result.ElapsedMilliseconds.ToString("F1") + " ms");
        }

        var failed = tests.Where(value => !value.Passed).ToArray();
        Console.WriteLine(
            "FOCUSED REPRESENTATIVE CLI RESULT total=" + tests.Count +
            " passed=" + (tests.Count - failed.Length) +
            " failed=" + failed.Length);
        foreach (var failure in failed)
        {
            Console.Error.WriteLine(failure.Name + ": " + failure.Error);
        }

        return failed.Length == 0 ? 0 : 1;
    }

    private static FocusedResult RunOne(string name, Action action)
    {
        var timer = Stopwatch.StartNew();
        try
        {
            action();
            return new FocusedResult(name, true, timer.Elapsed.TotalMilliseconds, null);
        }
        catch (Exception exception)
        {
            return new FocusedResult(
                name,
                false,
                timer.Elapsed.TotalMilliseconds,
                exception.ToString().ReplaceLineEndings(" "));
        }
    }

    private static void RawTailAndExitCode()
    {
        var cases = new[]
        {
            (
                RepresentativeProjectCommandDispatcher.PrepareManifestCommand,
                new[]
                {
                    "--root", "Assets/Second", "--exclude", "Assets/Second/Generated",
                    "--root", "Assets/First", "--exclude", "Assets/First/Temp"
                },
                0),
            (
                RepresentativeProjectCommandDispatcher.ComposeEntryCommand,
                new[] { "--request", "request.json" },
                1),
            (
                RepresentativeProjectCommandDispatcher.PreflightCommand,
                new[] { "--evidence", "entry.json" },
                2)
        };

        foreach (var testCase in cases)
        {
            var calls = 0;
            string? observedCommand = null;
            string[]? observedTail = null;
            var routed = Rice.UnityResDB.Sidecar.Program.TryRunRepresentativeCommand(
                new[] { testCase.Item1 }.Concat(testCase.Item2).ToArray(),
                (command, tail) =>
                {
                    calls++;
                    observedCommand = command;
                    observedTail = tail;
                    return testCase.Item3;
                },
                out var exitCode);
            AssertEx.True(routed);
            AssertEx.Equal(1, calls);
            AssertEx.Equal(testCase.Item1, observedCommand);
            AssertEx.SequenceEqual(testCase.Item2, observedTail ?? Array.Empty<string>());
            AssertEx.Equal(testCase.Item3, exitCode);
        }
    }

    private static void HelpHasExactAllowlist(string sidecarExecutable)
    {
        var result = RunProcess(sidecarExecutable, "--help");
        AssertEx.Equal(0, result.ExitCode);
        AssertEx.Equal(string.Empty, result.StandardError);
        var representativeLines = result.StandardOutput
            .Split(new[] { "\r\n", "\n" }, StringSplitOptions.RemoveEmptyEntries)
            .Select(value => value.Trim())
            .Where(value => value.StartsWith("representative-", StringComparison.Ordinal))
            .ToArray();
        AssertEx.Equal(3, representativeLines.Length);
        AssertEx.SequenceEqual(
            new[]
            {
                RepresentativeProjectCommandDispatcher.PrepareManifestCommand,
                RepresentativeProjectCommandDispatcher.ComposeEntryCommand,
                RepresentativeProjectCommandDispatcher.PreflightCommand
            },
            representativeLines.Select(value => value.Split(' ', 2)[0]));
        AssertEx.False(result.StandardOutput.Contains("focused-", StringComparison.Ordinal));
    }

    private static void PrepareAcceptsRepeatedOptions(
        string sidecarExecutable,
        string projectRoot)
    {
        Directory.CreateDirectory(Path.Combine(projectRoot, "Assets", "First"));
        Directory.CreateDirectory(Path.Combine(projectRoot, "Assets", "Second"));
        var captureRoot = Path.Combine(
            projectRoot,
            "Library",
            "ResDB",
            "reports",
            "representative-project-entry-v1",
            "sidecar-routing");
        var output = Path.Combine(captureRoot, "dataset");
        var result = RunProcess(
            sidecarExecutable,
            RepresentativeProjectCommandDispatcher.PrepareManifestCommand,
            "--project-root", projectRoot,
            "--output", output,
            "--root", "Assets/Second",
            "--exclude", "Assets/Second/Generated",
            "--root", "Assets/First",
            "--exclude", "Assets/First/Temp");
        AssertEx.Equal(0, result.ExitCode);
        AssertEx.Equal("Representative dataset capture: published.", result.StandardOutput.Trim());
        AssertEx.Equal(string.Empty, result.StandardError);
        AssertSanitized(result, projectRoot);

        var manifestPath = Path.Combine(output, "manifest.json");
        var recordsPath = Path.Combine(output, "records-by-path.jsonl");
        AssertEx.True(File.Exists(manifestPath));
        AssertEx.True(File.Exists(recordsPath));
        using var manifest = JsonDocument.Parse(File.ReadAllBytes(manifestPath));
        var scope = manifest.RootElement.GetProperty("scope");
        AssertEx.SequenceEqual(
            new[] { "Assets/First", "Assets/Second" },
            scope.GetProperty("logical_roots").EnumerateArray()
                .Select(value => value.GetString() ?? string.Empty));
        AssertEx.SequenceEqual(
            new[] { "Assets/First/Temp", "Assets/Second/Generated" },
            scope.GetProperty("excludes").EnumerateArray()
                .Select(value => value.GetString() ?? string.Empty));
    }

    private static void FailuresAreSanitized(string sidecarExecutable, string projectRoot)
    {
        var captureRoot = Path.Combine(
            projectRoot,
            "Library",
            "ResDB",
            "reports",
            "representative-project-entry-v1",
            "sidecar-failures");
        Directory.CreateDirectory(captureRoot);

        var composition = RunProcess(
            sidecarExecutable,
            RepresentativeProjectCommandDispatcher.ComposeEntryCommand,
            "--project-root", projectRoot,
            "--dataset", Path.Combine(captureRoot, "dataset"),
            "--request", Path.Combine(captureRoot, "composition-request.json"),
            "--entry", Path.Combine(captureRoot, "entry.json"));
        AssertEx.Equal(1, composition.ExitCode);
        AssertEx.Equal(string.Empty, composition.StandardOutput);
        AssertEx.Equal(
            "Representative entry composition failed: " +
            "representative_entry_composition_input_missing.",
            composition.StandardError.Trim());
        AssertSanitized(composition, projectRoot);
        AssertEx.False(File.Exists(Path.Combine(captureRoot, "entry.json")));

        var preflight = RunProcess(
            sidecarExecutable,
            RepresentativeProjectCommandDispatcher.PreflightCommand,
            "--project-root", projectRoot,
            "--evidence", Path.Combine(captureRoot, "missing-entry.json"),
            "--report", Path.Combine(captureRoot, "result.json"));
        AssertEx.Equal(1, preflight.ExitCode);
        AssertEx.Equal(string.Empty, preflight.StandardOutput);
        AssertEx.Equal(
            "Representative entry preflight failed: representative_entry_evidence_missing.",
            preflight.StandardError.Trim());
        AssertSanitized(preflight, projectRoot);
        AssertEx.False(File.Exists(Path.Combine(captureRoot, "result.json")));
    }

    private static void NonAllowlistedCommandIsRejected(string sidecarExecutable)
    {
        var dispatchCount = 0;
        var routed = Rice.UnityResDB.Sidecar.Program.TryRunRepresentativeCommand(
            new[] { "focused-timing" },
            (_, _) =>
            {
                dispatchCount++;
                return 0;
            },
            out var routedExitCode);
        AssertEx.False(routed);
        AssertEx.Equal(0, dispatchCount);
        AssertEx.Equal(0, routedExitCode);

        var result = RunProcess(sidecarExecutable, "focused-timing");
        AssertEx.Equal(1, result.ExitCode);
        AssertEx.Equal(string.Empty, result.StandardOutput);
        AssertEx.Equal(
            "ArgumentException: Unknown command: focused-timing",
            result.StandardError.Trim());
    }

    private static void AssertSanitized(ProcessResult result, string projectRoot)
    {
        var combined = result.StandardOutput + result.StandardError;
        AssertEx.False(combined.Contains(projectRoot, StringComparison.OrdinalIgnoreCase));
        AssertEx.True(Encoding.UTF8.GetByteCount(combined) <= MaximumProcessOutputBytes);
    }

    private static ProcessResult RunProcess(string executable, params string[] arguments)
    {
        var startInfo = new ProcessStartInfo
        {
            FileName = executable,
            WorkingDirectory = Path.GetDirectoryName(executable),
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardError = true,
            RedirectStandardOutput = true
        };
        foreach (var argument in arguments)
        {
            startInfo.ArgumentList.Add(argument);
        }

        using var process = Process.Start(startInfo) ??
            throw new InvalidOperationException("Published Sidecar did not start.");
        var output = process.StandardOutput.ReadToEndAsync();
        var error = process.StandardError.ReadToEndAsync();
        if (!process.WaitForExit(ProcessTimeoutMilliseconds))
        {
            process.Kill(entireProcessTree: true);
            process.WaitForExit();
            throw new TimeoutException("Published Sidecar exceeded the focused command timeout.");
        }

        Task.WhenAll(output, error).GetAwaiter().GetResult();
        var result = new ProcessResult(process.ExitCode, output.Result, error.Result);
        if (Encoding.UTF8.GetByteCount(result.StandardOutput) > MaximumProcessOutputBytes ||
            Encoding.UTF8.GetByteCount(result.StandardError) > MaximumProcessOutputBytes)
        {
            throw new InvalidDataException("Published Sidecar output exceeded the focused bound.");
        }

        return result;
    }

    private sealed record FocusedResult(
        string Name,
        bool Passed,
        double ElapsedMilliseconds,
        string? Error);

    private sealed record ProcessResult(
        int ExitCode,
        string StandardOutput,
        string StandardError);
}
