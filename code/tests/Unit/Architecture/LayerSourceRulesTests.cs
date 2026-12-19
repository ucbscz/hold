using System.Text.RegularExpressions;
using FluentAssertions;
using UCB_Hold.Server.Modules.Usuarios.Domain;

namespace UCB_Hold.Tests.Unit.Architecture;

[TestFixture]
internal class LayerSourceRulesTests
{
    private const int MaxFileLines = 150;

    private static readonly Regex Persistence = new(
        @"\.Infrastructure\b|Shared\.Persistence\b|Microsoft\.EntityFrameworkCore\b|\bApplicationDbContext\b"
    );

    private static readonly Regex DomainOrPersistence = new(
        @"\.Infrastructure\b|\.Domain\b|Shared\.Persistence\b|Microsoft\.EntityFrameworkCore\b"
    );

    [Test]
    public void Application_DoesNotDependOnPersistence() =>
        Violations(ServerSource.LayerFiles("Application"), Persistence).Should().BeEmpty();

    private static readonly Regex WebFramework = new(
        @"Microsoft\.AspNetCore\b|\bI?HttpContext(Accessor)?\b|\bHttp(Request|Response)\b|\bIFormFile\b|\bIActionResult\b"
    );

    [Test]
    public void ApplicationAndDomain_DoNotDependOnWebFramework() =>
        Violations(ServerSource.LayerFiles("Application").Concat(ServerSource.LayerFiles("Domain")), WebFramework)
            .Should()
            .BeEmpty();

    [Test]
    public void Api_DependsOnlyOnApplication() =>
        Violations(ServerSource.LayerFiles("Api"), DomainOrPersistence).Should().BeEmpty();

    [Test]
    public void Infrastructure_DoesNotRunApplicationServices()
    {
        var services = typeof(Usuario).Assembly.GetTypes()
            .Where(type => type.Namespace?.EndsWith(".Application", StringComparison.Ordinal) == true)
            .Where(type => type is { IsClass: true, IsAbstract: false })
            .Select(type => type.Name)
            .Where(name => Regex.IsMatch(name, "(Service|Processor|Policy)$"))
            .ToList();
        var uses = new Regex($@"\b({string.Join("|", services)})\b");

        Violations(ServerSource.LayerFiles("Infrastructure"), uses).Should().BeEmpty();
    }

    [Test]
    public void Infrastructure_ReturnsDataInsteadOfOutcomes() =>
        Violations(ServerSource.LayerFiles("Infrastructure").Concat(ServerSource.Files(Path.Combine(ServerSource.Root, "Shared", "Persistence"))), new Regex(@"\bArdalis\.Result\b|\bResult(<|\.)"))
            .Should()
            .BeEmpty();

    [Test]
    public void ProductionCode_HasNoTestOnlyDatabaseBranches() =>
        Violations(ServerSource.Files(ServerSource.Root), new Regex(@"\bIs(Relational|InMemory)\(")).Should().BeEmpty();

    [Test]
    public void SourceFiles_AreShort() =>
        ServerSource.Files(ServerSource.Root)
            .Select(file => (file, lines: File.ReadAllLines(file).Length))
            .Where(entry => entry.lines > MaxFileLines)
            .Select(entry => $"{ServerSource.Relative(entry.file)} ({entry.lines})")
            .Should()
            .BeEmpty();

    private static List<string> Violations(IEnumerable<string> files, Regex forbidden) =>
        files
            .SelectMany(file => File.ReadAllLines(file)
                .Where(line => !line.TrimStart().StartsWith("namespace", StringComparison.Ordinal))
                .Where(line => forbidden.IsMatch(line))
                .Select(line => $"{ServerSource.Relative(file)}: {line.Trim()}"))
            .ToList();
}
