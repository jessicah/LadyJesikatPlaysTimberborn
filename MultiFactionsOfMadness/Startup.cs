using Bindito.Core;
using Timberborn.ModManagerScene;

namespace MultiFactionsOfMadness;

internal class Startup : IModStarter
{
    private Harmony? Instance { get; set; }

    public void StartMod(IModEnvironment environment)
    {
        Instance = new Harmony(nameof(MultiFactionsOfMadness));

        Instance.PatchAll();
    }
}

[Context("Game")]
internal class GameContextStartup : Configurator
{
    public override void Configure()
    {
        
    }
}