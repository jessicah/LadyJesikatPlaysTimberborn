using Bindito.Core;
using Timberborn.BlueprintSystem;

namespace MultiFactionsOfMadness;

[Context("Game"), Context("MainMenu"), Context("MapEditor")]
public class MultiFactionsOfMadnessConfigurator : Configurator
{
    public override void Configure()
    {
        base.Bind<MultiFactionSpecService>().AsSingleton();
        base.Bind<MultiFactionService>().AsSingleton();
    }
}

// This is too early in the game...
#if false
[Context("Bootstrapper")]
public class BootstrapConfigurator : Configurator
{
    public override void Configure()
    {
        base.Bind<ModifiedSpecService>().AsSingleton().AsExported();
    }
}
#endif