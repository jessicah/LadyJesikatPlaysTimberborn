using Bindito.Core;
using Timberborn.EnterableSystem;
using Timberborn.EntityPanelSystem;
using Timberborn.GameDistricts;
using Timberborn.ModManagerScene;
using Timberborn.TemplateInstantiation;
using UnityEngine;

namespace DistrictIllumination;

internal class HarmonyStartup : IModStarter
{
    private Harmony? Instance { get; set; }

    public void StartMod(IModEnvironment environment)
    {
        Instance = new Harmony(nameof(DistrictIllumination));

        Instance.PatchAll();
    }
}

[Context("Game")]
public class TimberbornStartup : Configurator
{
    public override void Configure()
    {
        Debug.LogWarning("DistrictIllumination::TimberbornStartup::Configure()");
        base.Bind<IlluminationControlComponent>().AsTransient();
        base.Bind<DistrictCenterViewFragment>().AsSingleton();
        base.MultiBind<TemplateModule>().ToProvider(ProvideTemplateModule).AsSingleton();
        base.MultiBind<EntityPanelModule>().ToProvider<EntityPanelModuleProvider>().AsSingleton();
    }

    public static TemplateModule ProvideTemplateModule()
    {
        Debug.LogWarning("DistrictIllumination::TimberbornStartup::ProvideTemplateModule()");
        TemplateModule.Builder builder = new();
        builder.AddDecorator<DistrictCenter, IlluminationControlComponent>();
        return builder.Build();
    }

    private class EntityPanelModuleProvider : IProvider<EntityPanelModule>
    {
        private readonly DistrictCenterViewFragment _viewFragment;

        public EntityPanelModuleProvider(DistrictCenterViewFragment viewFragment)
        {
            Debug.LogWarning("DistrictIllumination::TimberbornStartup::EntityPanelProvider::ctor()");
            _viewFragment = viewFragment;
        }

        public EntityPanelModule Get()
        {
            Debug.LogWarning("DistrictIllumination::TimberbornStartup::EntityPanelProvider::Get()");
            var builder = new EntityPanelModule.Builder();

            builder.AddBottomFragment(_viewFragment, 100);

            return builder.Build();
        }
    }
}