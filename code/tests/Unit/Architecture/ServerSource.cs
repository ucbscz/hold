namespace UCB_Hold.Tests.Unit.Architecture;

internal static class ServerSource
{
    public static string Root { get; } = Find();

    public static string Modules => Path.Combine(Root, "Modules");

    public static IEnumerable<string> Files(string directory) =>
        Directory.GetFiles(directory, "*.cs", SearchOption.AllDirectories);

    public static IEnumerable<string> LayerFiles(string layer) =>
        Directory.GetDirectories(Modules)
            .Select(module => Path.Combine(module, layer))
            .Where(Directory.Exists)
            .SelectMany(Files);

    public static string Relative(string file) => Path.GetRelativePath(Root, file);

    private static string Find()
    {
        var directory = new DirectoryInfo(TestContext.CurrentContext.TestDirectory);
        while (directory != null)
        {
            var candidate = Path.Combine(directory.FullName, "server", "src");
            if (Directory.Exists(Path.Combine(candidate, "Modules")))
                return candidate;
            directory = directory.Parent;
        }

        throw new DirectoryNotFoundException("server/src");
    }
}
