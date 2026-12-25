namespace StorybookFarm.Server;

public static class Program
{
    public static Task Main(string[] args) => args.Contains("--gorge")
        ? Gorge.GorgeApp.RunAsync(args.Where(a => a != "--gorge").ToArray()) // the gorge game's shared farms
        : AppHost.RunAsync(args);
}
