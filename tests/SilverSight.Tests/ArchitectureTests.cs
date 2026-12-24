using System.Reflection;
using SilverSight.Sim.Core;

namespace SilverSight.Tests;

/// <summary>Guards the project boundaries described in CLAUDE.md.</summary>
public sealed class ArchitectureTests
{
    [Fact]
    public void Sim_ReferencesNothingThatDrawsPlaysOrReadsDevices()
    {
        string[] banned = ["MonoGame", "SharpDX", "SilverSight.Engine", "System.Windows.Forms", "System.Drawing"];

        IEnumerable<string> references = typeof(FixedTimestep).Assembly
            .GetReferencedAssemblies()
            .Select((AssemblyName reference) => reference.Name ?? string.Empty);

        Assert.DoesNotContain(references, name => banned.Any(prefix => name.StartsWith(prefix, StringComparison.Ordinal)));
    }
}
