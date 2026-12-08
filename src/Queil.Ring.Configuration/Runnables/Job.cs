// ReSharper disable CollectionNeverUpdated.Global

namespace Queil.Ring.Configuration.Runnables;

public class Job : RunnableConfigBase, IUseWorkingDir
{
    public string Command { get; init; } = string.Empty;
    public List<string> Args { get; } = [];
    public override string UniqueId => Id ?? Command;
    public string? WorkingDir { get; set; }

    public override string TypeId => nameof(Job).ToLowerInvariant();
}
