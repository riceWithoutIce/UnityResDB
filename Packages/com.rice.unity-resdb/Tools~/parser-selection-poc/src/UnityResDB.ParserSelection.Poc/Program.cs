namespace Rice.UnityResDB.ParserSelection;

internal static class Program
{
    public static int Main(string[] args)
    {
        try
        {
            if (args.Length > 0 && string.Equals(args[0], "--mode", StringComparison.Ordinal))
            {
                if (args.Length < 2)
                {
                    throw new ArgumentException("--mode requires a value.");
                }

                var modeArguments = args.Skip(2).ToArray();
                return args[1] switch
                {
                    "real-sample-create" => new RealSampleRunner().Create(
                        RealSampleCreateOptions.Parse(modeArguments)),
                    "real-sample-verify" => new RealSampleRunner().Verify(
                        RealSampleVerifyOptions.Parse(modeArguments)),
                    "real-sample-compare" => new RealSampleRunner().Compare(
                        RealSampleCompareOptions.Parse(modeArguments)),
                    "parser-worker" => new ParserWorkerRunner().Run(
                        ParserWorkerOptions.Parse(modeArguments)),
                    _ => throw new ArgumentException($"Unknown mode: {args[1]}")
                };
            }

            var options = PocOptions.Parse(args);
            return new DiscoveryRunner().Run(options);
        }
        catch (Exception exception)
        {
            Console.Error.WriteLine(exception.ToString());
            return 2;
        }
    }
}
