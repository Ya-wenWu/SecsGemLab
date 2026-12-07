using System.Reflection;

namespace SecsGemLab.IntegrationTests;

/// <summary>
/// Placeholder suite for end-to-end tests (change 08). Today it only proves the project graph is wired.
/// </summary>
public sealed class ServerWiringTests
{
    [Theory]
    [InlineData("SecsGemLab.Core")]
    [InlineData("SecsGemLab.Hsms")]
    [InlineData("SecsGemLab.Simulator")]
    [InlineData("SecsGemLab.Server")]
    public void RuntimeAssembly_CanBeLoaded(string assemblyName)
    {
        var assembly = Assembly.Load(assemblyName);

        Assert.Equal(assemblyName, assembly.GetName().Name);
    }
}
