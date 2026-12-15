using Timberborn.ModManagerScene;

namespace CharacterBatchControl;

internal class HarmonyStartup : IModStarter
{
    private Harmony? Instance { get; set; }

    public void StartMod(IModEnvironment environment)
    {
        Instance = new Harmony(nameof(CharacterBatchControl));

        Instance.PatchAll();
    }
}
