using Bindito.Core;
using System;
using System.Collections.Generic;
using System.Linq;
using Timberborn.BaseComponentSystem;
using Timberborn.Common;
using Timberborn.CoreUI;
using Timberborn.EntityPanelSystem;
using Timberborn.EntitySystem;
using Timberborn.GameDistricts;
using Timberborn.Illumination;
using Timberborn.IlluminationUI;
using Timberborn.Localization;
using Timberborn.ModManagerScene;
using Timberborn.Persistence;
using Timberborn.TemplateInstantiation;
using Timberborn.TubeSystem;
using Timberborn.WorkSystemUI;
using Timberborn.WorldPersistence;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.UIElements;

namespace MultiFactionsOfMadness;

[HarmonyPatch]
public static class TubeIllumination
{
    private static void UpdateIlluminatorInternal(TubeIlluminator __instance)
    {
        if (__instance._tube.HasAnyVisitor && !__instance._tube.HasBotVisitor)
        {
            var totalBeavers = __instance._tube._beaverVisitors.Count;
            var index = UnityEngine.Random.RandomRangeInt(0, totalBeavers);

            var citizen = __instance._tube._beaverVisitors.ElementAt(index).GetComponent<Citizen>();

            if (citizen.AssignedDistrict.TryGetComponent<IlluminationControlComponent>(out var illuminationControl))
            {
                __instance._illuminatorColorizer.SetColor(illuminationControl.DistrictColour);

                return;
            }
#if false
            foreach (var beaver in __instance._tube._beaverVisitors)
            {
                var citizen = beaver.GetComponent<Citizen>();

                if (citizen.AssignedDistrict.TryGetComponent<IlluminationControlComponent>(out var illuminationControl))
                {
                    __instance._illuminatorColorizer.SetColor(illuminationControl.DistrictColour);

                    return;
                }
                var districtName = citizen.AssignedDistrict.DistrictName;

                if (districtName.Equals("Whitechapel", System.StringComparison.OrdinalIgnoreCase))
                {
                    // Got a whitechapel beaver
                    __instance._illuminatorColorizer.SetColor(new Color(1, 1, 1));
                }
                else if (districtName.Equals("Emberdale", System.StringComparison.OrdinalIgnoreCase))
                {
                    __instance._illuminatorColorizer.SetColor(new Color(1, 0, 0));
                }
            }
#endif
        }
    }

    [HarmonyPatch(typeof(TubeIlluminator), nameof(TubeIlluminator.UpdateIlluminator), []), HarmonyPostfix]
    public static void UpdateIlluminatorPostfix(TubeIlluminator __instance)
    {
        UpdateIlluminatorInternal(__instance);
    }

    [HarmonyPatch(typeof(WorkplaceIlluminator), nameof(WorkplaceIlluminator.UpdateIllumination)), HarmonyPostfix]
    public static void UpdateIlluminationPostfix(WorkplaceIlluminator __instance, bool forceUpdate)
    {
        // Successfully illuminates workplaces...
        __instance._illuminatorToggle._illuminator.SetColor(100, new Color(0, 1, 0));

        foreach (var worker in __instance._workplace.AssignedWorkers)
        {
            try
            {
                var citizen = worker.GetComponent<Citizen>();

                if (citizen != null)
                {
                    var districtName = citizen.AssignedDistrict.DistrictName;

                    Debug.LogWarning($"worker in {__instance._workplace.Name} belongs to {districtName}");

                    if (citizen.AssignedDistrict.TryGetComponent<IlluminationControlComponent>(out var illuminationControl))
                    {
                        if (illuminationControl.DistrictColour != new Color(0, 0, 0))
                        {
                            __instance._illuminatorToggle._illuminator.SetColor(100, illuminationControl.DistrictColour);
                        }
                    }
                }
            }
            catch
            {

            }
        }
    }
}

[Context("Game")]
public class IlluminationConfigurator : Configurator
{
    public override void Configure()
    {
        base.Bind<IlluminationControlComponent>().AsTransient();
        base.Bind<DistrictCenterViewFragment>().AsSingleton();
        base.MultiBind<TemplateModule>().ToProvider(new Func<TemplateModule>(ProvideTemplateModule)).AsSingleton();
        base.MultiBind<EntityPanelModule>().ToProvider<EntityPanelModuleProvider>().AsSingleton();
    }

    public static TemplateModule ProvideTemplateModule()
    {
        TemplateModule.Builder builder = new();
        builder.AddDecorator<DistrictCenter, IlluminationControlComponent>();
        //builder.AddDecorator<DistrictCenter, CustomizableIlluminator>();
        return builder.Build();
    }

    private class EntityPanelModuleProvider : IProvider<EntityPanelModule>
    {
        private readonly DistrictCenterViewFragment _viewFragment;

        public EntityPanelModuleProvider(DistrictCenterViewFragment viewFragment)
        {
            _viewFragment = viewFragment;
        }

        public EntityPanelModule Get()
        {
            var builder = new EntityPanelModule.Builder();

            builder.AddTopFragment(_viewFragment, 0);

            return builder.Build();
        }
    }
}

public class IlluminationControlComponent : BaseComponent, IAwakableComponent, IPersistentEntity
{
    public DistrictCenter DistrictCenter { get; private set; }

    public Color DistrictColour { get; set; }

    public IlluminationControlComponent()
    {
        
    }

    public void Awake()
    {
        DistrictCenter = base.GetComponent<DistrictCenter>();
    }

    public void Save(IEntitySaver entitySaver)
    {
        IObjectSaver component = entitySaver.GetComponent(DistrictColourSetterKey);
        component.Set(ColourKey, DistrictColour);
    }

    public void Load(IEntityLoader entityLoader)
    {
        if (!entityLoader.TryGetComponent(DistrictColourSetterKey, out var loader))
        {
            return;
        }

        if (!loader.Has<Color>(ColourKey))
        {
            return;
        }

        DistrictColour = loader.Get(ColourKey);
    }

    public static readonly ComponentKey DistrictColourSetterKey = new ComponentKey("DistrictCenterIlluminationControl");
    public static readonly PropertyKey<Color> ColourKey = new PropertyKey<Color>("DistrictColour");
}

public class DistrictCenterViewFragment : IEntityPanelFragment
{
    public DistrictCenterViewFragment(ILoc loc, VisualElementLoader elementLoader)
    {
        // For localization
        _loc = loc;
        _elementLoader = elementLoader;
    }

    private VisualElement InitializeIlluminationPanel()
    {
        this._illuminator = _elementLoader.LoadVisualElement("Game/EntityPanel/CustomizableIlluminatorFragment");
        this._illuminator.ToggleDisplayStyle(false);
        this._rgbTextField = _illuminator.Q<TextField>("Rgb");
        this._rgbTextField.RegisterValueChangedCallback<string>(new EventCallback<ChangeEvent<string>>(OnRgbValueChanged));
        this._rgbTextField.isDelayed = true;
        return this._illuminator;
    }

    public VisualElement InitializeFragment()
    {
        InitializeIlluminationPanel();

        _root = new NineSliceVisualElement
        {
            name = "DistrictCenterIlluminationFragment"
        };

        _root.AddToClassList("entity-sub-panel", "bg-sub-box--green");

        _root.Add(this._illuminator);

        return _root;
    }

    public void ShowFragment(BaseComponent entity)
    {
        _illuminationControl = entity.GetComponent<IlluminationControlComponent>();

        UpdateFragment();
    }

    public void ClearFragment()
    {
        _illuminationControl = null;

        _illuminator.ToggleDisplayStyle(false);
        _root.ToggleDisplayStyle(false);
    }

    public void UpdateFragment()
    {
#if false
        if (_illuminationControl != null && _illuminationControl.DistrictCenter.DistrictName.Contains("Broken", StringComparison.OrdinalIgnoreCase))
        {
            if (_text != null)
            {
                _text.text = "Broken Cart Colour";
            }

        }
#endif
        if (_illuminationControl == null || _rgbTextField == null)
            return;

        if (_cachedColor.HasValue == false || _cachedColor.Value != _illuminationControl.DistrictColour)
        {
            _rgbTextField.SetValueWithoutNotify(ColorUtility.ToHtmlStringRGB(_illuminationControl.DistrictColour));
            _cachedColor = _illuminationControl.DistrictColour;
        }

        _illuminator.ToggleDisplayStyle(true);
        _root.ToggleDisplayStyle(true);
    }

    private void OnRgbValueChanged(ChangeEvent<string> changeEvent)
    {
        if (_illuminationControl == null)
            return;

        Color color;
        if (ColorUtility.TryParseHtmlString("#" + changeEvent.newValue, out color) || ColorUtility.TryParseHtmlString(changeEvent.newValue, out color))
        {
            _illuminationControl.DistrictColour = color;
        }

        _rgbTextField!.SetValueWithoutNotify(ColorUtility.ToHtmlStringRGB(color).ToLowerInvariant());
    }

    private ILoc _loc;

    private VisualElementLoader _elementLoader;

    private VisualElement? _root;

    private VisualElement? _illuminator;

    private Label? _text;

    private TextField? _rgbTextField;

    private IlluminationControlComponent? _illuminationControl;

    private Color? _cachedColor;
}
