namespace Rice.UnityResDB.StableReader;

internal static class Program
{
    public static async Task<int> Main(string[] args)
    {
        try
        {
            var options = PocOptions.Parse(args);
            return await new DiscoveryRunner().RunAsync(options).ConfigureAwait(false);
        }
        catch (Exception exception)
        {
            Console.Error.WriteLine(exception.ToString());
            return 2;
        }
    }
}
