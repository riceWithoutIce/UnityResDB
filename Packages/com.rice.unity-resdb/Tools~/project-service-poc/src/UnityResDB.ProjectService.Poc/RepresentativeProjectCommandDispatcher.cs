namespace Rice.UnityResDB.ProjectService;

public static class RepresentativeProjectCommandDispatcher
{
    public const string PrepareManifestCommand = "representative-prepare-manifest";
    public const string ComposeEntryCommand = "representative-compose-entry";
    public const string PreflightCommand = "representative-preflight";

    public static bool IsSupportedCommand(string? command)
    {
        return command is PrepareManifestCommand or ComposeEntryCommand or PreflightCommand;
    }

    public static int Run(string command, string[] rawArguments)
    {
        ArgumentNullException.ThrowIfNull(rawArguments);
        return command switch
        {
            PrepareManifestCommand => RunManifestPreparation(rawArguments),
            ComposeEntryCommand => RunEntryComposition(rawArguments),
            PreflightCommand => RunPreflight(rawArguments),
            _ => throw new ArgumentException("Unsupported representative command.", nameof(command))
        };
    }

    private static int RunManifestPreparation(string[] rawArguments)
    {
        return RunManifestPreparation(
            rawArguments,
            SystemIndexJobMonotonicClock.Instance,
            new SystemRepresentativeCaptureDeadline(),
            static (options, token, cancellation) =>
                new RepresentativeDatasetPreparer().PrepareAsync(options, token, cancellation));
    }

    internal static int RunManifestPreparation(
        string[] rawArguments,
        IIndexJobMonotonicClock clock,
        IRepresentativeCaptureDeadline deadline,
        Func<
            RepresentativeDatasetPrepareOptions,
            CancellationToken,
            RepresentativeCaptureCancellationState,
            Task<RepresentativeDatasetPrepareResult>> prepare)
    {
        ArgumentNullException.ThrowIfNull(rawArguments);
        ArgumentNullException.ThrowIfNull(clock);
        ArgumentNullException.ThrowIfNull(deadline);
        ArgumentNullException.ThrowIfNull(prepare);
        using var cancellation = new CancellationTokenSource();
        using var linkedCancellation = CancellationTokenSource.CreateLinkedTokenSource(
            cancellation.Token,
            deadline.Token);
        var cancellationState = new RepresentativeCaptureCancellationState(clock);
        using var deadlineRegistration = deadline.Token.Register(
            static state => ((RepresentativeCaptureCancellationState)state!).Request(
                RepresentativeCaptureContract.DeadlineCancellation),
            cancellationState);
        ConsoleCancelEventHandler cancelHandler = (_, eventArgs) =>
        {
            eventArgs.Cancel = true;
            cancellationState.Request(RepresentativeCaptureContract.UserCancellation);
            cancellation.Cancel();
        };
        Console.CancelKeyPress += cancelHandler;
        try
        {
            var options = RepresentativeDatasetPrepareOptions.Parse(rawArguments);
            _ = prepare(options, linkedCancellation.Token, cancellationState)
                .GetAwaiter()
                .GetResult();
            Console.WriteLine("Representative dataset capture: published.");
            return 0;
        }
        catch (OperationCanceledException)
        {
            Console.Error.WriteLine("Representative dataset capture failed: cancelled.");
            return 1;
        }
        catch (ProjectServiceContractException exception)
        {
            Console.Error.WriteLine(
                "Representative dataset capture failed: " + exception.Code + ".");
            return 1;
        }
        catch (ArgumentException)
        {
            Console.Error.WriteLine(
                "Representative dataset capture failed: invalid_arguments.");
            return 1;
        }
        catch (Exception)
        {
            Console.Error.WriteLine(
                "Representative dataset capture failed: unexpected_failure.");
            return 1;
        }
        finally
        {
            Console.CancelKeyPress -= cancelHandler;
            deadline.Dispose();
        }
    }

    private static int RunEntryComposition(string[] rawArguments)
    {
        try
        {
            var options = RepresentativeEntryComposeOptions.Parse(rawArguments);
            _ = RepresentativeProjectEntryComposer.Compose(options);
            Console.WriteLine("Representative entry composition: published.");
            return 0;
        }
        catch (ProjectServiceContractException exception)
        {
            Console.Error.WriteLine(
                "Representative entry composition failed: " + exception.Code + ".");
            return 1;
        }
        catch (ArgumentException)
        {
            Console.Error.WriteLine(
                "Representative entry composition failed: invalid_arguments.");
            return 1;
        }
        catch (Exception)
        {
            Console.Error.WriteLine(
                "Representative entry composition failed: unexpected_failure.");
            return 1;
        }
    }

    private static int RunPreflight(string[] rawArguments)
    {
        try
        {
            var options = RepresentativePreflightOptions.Parse(rawArguments);
            var result = RepresentativeProjectEntryHarness.Run(
                options.ProjectRoot,
                options.EvidencePath,
                options.ReportPath);
            Console.WriteLine(
                $"Representative entry decision: {result.Decision}; " +
                $"reasons={string.Join(',', result.ReasonCodes)}");
            return result.Ready ? 0 : 2;
        }
        catch (ProjectServiceContractException exception)
        {
            Console.Error.WriteLine(
                "Representative entry preflight failed: " + exception.Code + ".");
            return 1;
        }
        catch (ArgumentException)
        {
            Console.Error.WriteLine(
                "Representative entry preflight failed: invalid_arguments.");
            return 1;
        }
        catch (Exception)
        {
            Console.Error.WriteLine(
                "Representative entry preflight failed: unexpected_failure.");
            return 1;
        }
    }
}
