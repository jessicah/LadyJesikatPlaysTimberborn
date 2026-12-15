using Timberborn.BaseComponentSystem;
using Timberborn.CoreUI;
using Timberborn.EntityPanelSystem;
using Timberborn.Localization;
using UnityEngine;
using UnityEngine.UIElements;

namespace DistrictIllumination;

public class DistrictCenterViewFragment : IEntityPanelFragment
{
    public DistrictCenterViewFragment(ILoc loc, VisualElementLoader elementLoader)
    {
        // For localization
        _loc = loc;
        _elementLoader = elementLoader;

        Debug.LogWarning("Created new DistrictIllumination.DistrictCenterViewFragment");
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
        {
            return;
        }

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
