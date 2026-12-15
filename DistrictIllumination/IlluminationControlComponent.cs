using Timberborn.BaseComponentSystem;
using Timberborn.Persistence;
using Timberborn.WorldPersistence;
using UnityEngine;

namespace DistrictIllumination;

public class IlluminationControlComponent : BaseComponent, IPersistentEntity
{
    public Color DistrictColour { get; set; } = Color.black;

    public IlluminationControlComponent()
    {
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