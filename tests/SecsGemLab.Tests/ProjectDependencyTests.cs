using System.Xml.Linq;

namespace SecsGemLab.Tests;

/// <summary>
/// Guards the dependency rules of the solution (specs/openspec change 01).
/// </summary>
public sealed class ProjectDependencyTests
{
    [Fact]
    public void Core_HasNoIoOrFrameworkDependencies()
    {
        var items = ReferencesOf("src/SecsGemLab.Core/SecsGemLab.Core.csproj");

        Assert.DoesNotContain(items, i => i.Contains("Secs4Net", StringComparison.Ordinal));
        Assert.DoesNotContain(items, i => i.Contains("AspNetCore", StringComparison.Ordinal));
        Assert.DoesNotContain(items, i => i.Contains("Components", StringComparison.Ordinal));
        Assert.DoesNotContain(items, i => i.Contains("SecsGemLab.Hsms", StringComparison.Ordinal));
    }

    [Fact]
    public void Web_DoesNotReferenceHsmsOrSecs4Net()
    {
        var items = ReferencesOf("src/SecsGemLab.Web/SecsGemLab.Web.csproj");

        Assert.DoesNotContain(items, i => i.Contains("SecsGemLab.Hsms", StringComparison.Ordinal));
        Assert.DoesNotContain(items, i => i.Contains("Secs4Net", StringComparison.Ordinal));
    }

    [Fact]
    public void Contracts_HasNoDependencies()
    {
        Assert.Empty(ReferencesOf("src/SecsGemLab.Contracts/SecsGemLab.Contracts.csproj"));
    }

    [Theory]
    [InlineData("src/SecsGemLab.Core/SecsGemLab.Core.csproj")]
    [InlineData("src/SecsGemLab.Contracts/SecsGemLab.Contracts.csproj")]
    [InlineData("src/SecsGemLab.Hsms/SecsGemLab.Hsms.csproj")]
    [InlineData("src/SecsGemLab.Simulator/SecsGemLab.Simulator.csproj")]
    [InlineData("src/SecsGemLab.Server/SecsGemLab.Server.csproj")]
    [InlineData("src/SecsGemLab.Web/SecsGemLab.Web.csproj")]
    [InlineData("src/SecsGemLab.Console/SecsGemLab.Console.csproj")]
    public void Project_TargetsNet8(string relativePath)
    {
        var target = XDocument.Load(RepositoryRoot.Combine(relativePath))
            .Descendants("TargetFramework")
            .Single()
            .Value;

        Assert.Equal("net8.0", target);
    }

    private static List<string> ReferencesOf(string relativePath)
    {
        var document = XDocument.Load(RepositoryRoot.Combine(relativePath));

        return document
            .Descendants()
            .Where(e => e.Name.LocalName is "PackageReference" or "ProjectReference")
            .Select(e => (string?)e.Attribute("Include") ?? string.Empty)
            .ToList();
    }
}
