using Xunit;

namespace StorybookFarm.Tests.Gorge;

/// <summary>Whole days and whole maps keep every core busy. They run alone, so the server's timing tests get the machine they expect.</summary>
[CollectionDefinition(Name, DisableParallelization = true)]
public class GorgeHeavy { public const string Name = "Gorge heavy"; }
