// ReSharper disable CollectionNeverUpdated.Global

namespace Queil.Ring.Configuration.Runnables;

public class Proc : RunnableConfigBase, IUseWorkingDir, IHttpHealthCheck
{
    public string Command { get; init; } = string.Empty;
    public List<string> Args { get; } = [];
    public override string UniqueId => Id ?? Command;
    public string? WorkingDir { get; set; }
    public string? HealthUrl { get; init; }
    public int HealthTimeout { get; init; } = 60;

    public override string TypeId => nameof(Proc).ToLowerInvariant();
}
