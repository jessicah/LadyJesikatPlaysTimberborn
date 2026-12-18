using Bindito.Core;
using ChooChoo.Conductors;
using System;
using System.Collections.Generic;
using System.Text;
using Timberborn.ModManagerScene;
using Timberborn.TemplateInstantiation;

namespace ChooChooConductorHours;

[Context("Game")]
internal class ConductorWorkingHoursConfigurator : Configurator
{
    public override void Configure()
    {
        // Conductor Working Hours
        Bind<ConductorWorkingHours>().AsTransient();
        Bind<ConductorWorkingHoursManager>().AsSingleton();
        MultiBind<TemplateModule>().ToProvider(ProvideTemplateModule).AsSingleton();

        // Conductor Working Hours UI
        Bind<ConductorWorkingHoursPanel>().AsSingleton();
    }

    private static TemplateModule ProvideTemplateModule()
    {
        // Conductor Working Hours
        TemplateModule.Builder builder = new();
        builder.AddDecorator<TrainRideExecutor, ConductorWorkingHours>();
        return builder.Build();
    }
}

internal class HarmonyStartup : IModStarter
{
    private Harmony? Instance { get; set; }

    public void StartMod(IModEnvironment environment)
    {
        Instance = new Harmony(nameof(ChooChooConductorHours));

        Instance.PatchAll();
    }
}