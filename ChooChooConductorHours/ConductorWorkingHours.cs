using Bindito.Core;
using ChooChoo.Conductors;
using System;
using Timberborn.BaseComponentSystem;
using Timberborn.CoreUI;
using Timberborn.InputSystemUI;
using Timberborn.Localization;
using Timberborn.Persistence;
using Timberborn.SingletonSystem;
using Timberborn.TemplateInstantiation;
using Timberborn.TickSystem;
using Timberborn.TimeSystem;
using Timberborn.TooltipSystem;
using Timberborn.UIFormatters;
using Timberborn.UILayoutSystem;
using Timberborn.WorldPersistence;
using UnityEngine;
using UnityEngine.UIElements;

namespace ChooChooConductorHours;

// Based on `WorkerWorkingHours`, but allows a different configuration to normal workers
public class ConductorWorkingHours(ConductorWorkingHoursManager workingHoursManager) : BaseComponent
{
    public bool AreWorkingHours => workingHoursManager.AreWorkingHours;
}

public class ConductorWorkingHoursManager(ISingletonLoader singletonLoader, IDayNightCycle dayNightCycle, EventBus eventBus) : ISaveableSingleton, ILoadableSingleton, ITickableSingleton
{
    public float EndHours { get; private set; }

    public bool AreWorkingHours
    {
        get
        {
            float hoursPassedToday = dayNightCycle.HoursPassedToday;
            return this._workedPartOfDay > 0f && hoursPassedToday >= this._startHours && hoursPassedToday < this.EndHours;
        }
    }

    public float WorkedPartOfDay
    {
        get
        {
            return this._workedPartOfDay;
        }
        set
        {
            this._workedPartOfDay = value;
            this.EndHours = this._startHours + this._workedPartOfDay * 24f;
            eventBus.Post(new ConductorWorkingHoursChangedEvent());
        }
    }

    public void Load()
    {
        if (singletonLoader.TryGetSingleton(ConductorWorkingHoursManager.ConductorWorkingHoursManagerKey, out IObjectLoader objectLoader))
        {
            ValueTuple<float, float> valueTuple = dayNightCycle.BoundsInHours(TimeOfDay.Daytime);
            this._startHours = valueTuple.Item1;
            this.WorkedPartOfDay = objectLoader.Get(ConductorWorkingHoursManager.ConductorWorkedPartOfDayKey);
        }
        else
        {
            ValueTuple<float, float> valueTuple = dayNightCycle.BoundsInHours(TimeOfDay.Daytime);
            this._startHours = valueTuple.Item1;
            this.EndHours = valueTuple.Item2;
            float num = this.EndHours - this._startHours;
            this.WorkedPartOfDay = num / 24f;
        }
        this._wereWorkingHours = this.AreWorkingHours;
    }

    public void Save(ISingletonSaver singletonSaver)
    {
        singletonSaver.GetSingleton(ConductorWorkingHoursManager.ConductorWorkingHoursManagerKey).Set(ConductorWorkingHoursManager.ConductorWorkedPartOfDayKey, this._workedPartOfDay);
    }

    public void Tick()
    {
        bool areWorkingHours = this.AreWorkingHours;
        if (this._wereWorkingHours != areWorkingHours)
        {
            eventBus.Post(new ConductorWorkingHoursTransitionedEvent());
        }
        this._wereWorkingHours = areWorkingHours;
    }

    private static readonly SingletonKey ConductorWorkingHoursManagerKey = new("ConductorWorkingHoursManager");

    private static readonly PropertyKey<float> ConductorWorkedPartOfDayKey = new("ConductorWorkedPartOfDay");

    private float _startHours;

    private float _workedPartOfDay;

    private bool _wereWorkingHours;
}

public class ConductorWorkingHoursChangedEvent { }

public class ConductorWorkingHoursTransitionedEvent { }

public class ConductorWorkingHoursPanel : ILoadableSingleton
{
    private static readonly string WorkingHoursTooltipLocKey = "Work.WorkingHoursTooltip";

    private static readonly string IncreaseHoursKey = "IncreaseWorkingHours";

    private static readonly string DecreaseHoursKey = "DecreaseWorkingHours";

    private static readonly string HighlightClass = "highlight";

    private readonly UILayout _uiLayout;

    private readonly VisualElementLoader _visualElementLoader;

    private readonly ConductorWorkingHoursManager _workingHoursManager;

    private readonly ILoc _loc;

    private readonly ITooltipRegistrar _tooltipRegistrar;

    private readonly BindableButtonFactory _bindableButtonFactory;

    private readonly EventBus _eventBus;

    private BindableButton? _increaseHoursButton;

    private BindableButton? _decreaseHoursButton;

    private Label? _title;

    private int _hours;

    private VisualElement? _root;

    private VisualElement? _workingHoursPanel;

    private readonly Phrase _titlePhrase = Phrase.New().FormatHours<int>("F0");

    public ConductorWorkingHoursPanel(UILayout uiLayout, VisualElementLoader loader, ConductorWorkingHoursManager manager, ILoc loc, ITooltipRegistrar tooltipRegistrar, BindableButtonFactory buttonFactory, EventBus eventBus)
    {
        Debug.LogWarning("Initializing Conductor Working Hours Panel");

        _uiLayout = uiLayout;
        _visualElementLoader = loader;
        _workingHoursManager = manager;
        _loc = loc;
        _tooltipRegistrar = tooltipRegistrar;
        _bindableButtonFactory = buttonFactory;
        _eventBus = eventBus;
    }

    public void Load()
    {
        Debug.LogWarning("Loading Conductor Working Hours Panel");

        _root = _visualElementLoader.LoadVisualElement("Game/WorkingHoursPanel");
        _workingHoursPanel = _root.Q<VisualElement>("WorkingHours");
        _tooltipRegistrar.RegisterLocalizable(_root, WorkingHoursTooltipLocKey);
        _increaseHoursButton = _bindableButtonFactory.CreateAndBind(_root.Q<Button>("Plus"), IncreaseHoursKey, IncreaseHours);
        _decreaseHoursButton = _bindableButtonFactory.CreateAndBind(_root.Q<Button>("Minus"), DecreaseHoursKey, DecreaseHours);
        _title = _root.Q<Label>("Text");
        _hours = Mathf.CeilToInt(_workingHoursManager.WorkedPartOfDay * 24f);
        UpdateTitle();
        _eventBus.Register(this);
    }

    [OnEvent]
    public void OnShowPrimaryUI(ShowPrimaryUIEvent _)
    {
        Debug.LogWarning("Showing Conductor Working Hours Panel");

        // Order of elements if we can change the number of rows... just not sure that's possible
        // 10 | 6 | 2 | maxValue
        //    | 7 | 3 | maxValue
        //    | 8 | 4 | maxValue
        //    | 9 | 5 | maxValue

        // but for now, place it under the district drop down? and what happened to 8?
        //  9 | 5 | 2 | maxValue
        // 10 | 6 | 3 | maxValue
        //    | 7 | 4 | maxValue

        // a value of 10 places the item underneath the district drop down
        _uiLayout.AddTopRight(_root, 10);
    }

    public void TogglePanelHighlight(bool state)
    {
        _workingHoursPanel?.EnableInClassList(HighlightClass, state);
    }

    private void IncreaseHours()
    {
        _hours = Math.Min(24, _hours + 1);
        _decreaseHoursButton?.Enable();
        if (_hours == 24)
        {
            _increaseHoursButton?.Disable();
        }
        OnHoursChanged();
    }

    private void DecreaseHours()
    {
        _hours = Math.Max(0, _hours - 1);
        _increaseHoursButton?.Enable();
        if (_hours == 0)
        {
            _decreaseHoursButton?.Disable();
        }
        OnHoursChanged();
    }

    private void OnHoursChanged()
    {
        _workingHoursManager.WorkedPartOfDay = (float)_hours / 24f;
        UpdateTitle();
    }

    private void UpdateTitle()
    {
        _title?.text = _loc.T(_titlePhrase, _hours);
    }
}
