using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using OpenPKO.Client.Rendering.Effects;

namespace OpenPKO.Client.Tools.Debug.Effects;

public partial class EffectViewerWindow : DebugWindow
{
    private readonly LineEdit _filter = new LineEdit
    {
        PlaceholderText = "Filter",
        ClearButtonEnabled = true,
        SizeFlagsHorizontal = Control.SizeFlags.ExpandFill
    };

    private readonly ItemList _names = new ItemList { SizeFlagsVertical = Control.SizeFlags.ExpandFill };

    private readonly OptionButton _dummies = new OptionButton();

    private readonly CheckBox _onWeapon = new CheckBox { Text = "On the right-hand weapon" };

    private readonly Button _play = new Button { Text = "Play" };

    private readonly Button _stop = new Button { Text = "Stop" };

    private readonly Label _status = new Label { AutowrapMode = TextServer.AutowrapMode.WordSmart };

    private readonly Label _counters = new Label();

    private readonly List<ListedEffect> _shownEffects = [];

    private IReadOnlyList<ListedEffect> _allEffects = [];

    private EffectRenderer? _renderer;

    public EffectViewerWindow()
    {
        Name = nameof(EffectViewerWindow);
        Title = "Effect viewer";

        _filter.TextChanged += SetNames;
        _names.ItemActivated += index => RequestPlay((int)index);
        _play.Pressed += PlaySelected;
        _stop.Pressed += () => StopRequested?.Invoke();

        var buttons = new HBoxContainer();

        buttons.AddChild(_play);
        buttons.AddChild(_stop);

        var layout = new VBoxContainer();

        layout.AddChild(_filter);
        layout.AddChild(_names);
        layout.AddChild(_dummies);
        layout.AddChild(_onWeapon);
        layout.AddChild(buttons);
        layout.AddChild(_status);
        layout.AddChild(_counters);

        AddContent(layout);
    }

    public event Action<ListedEffect>? PlayRequested;

    public event Action? StopRequested;

    public uint? SelectedDummyId => _dummies.Selected > 0 ? (uint)_dummies.GetSelectedId() : null;

    public bool IsOnWeapon => _onWeapon.ButtonPressed;

    public void Setup(IReadOnlyList<ListedEffect> effects, EffectRenderer renderer, IEnumerable<uint> dummyIds)
    {
        _allEffects = effects;
        _renderer = renderer;

        _dummies.Clear();
        _dummies.AddItem("No dummy");

        foreach (var dummyId in dummyIds.Order())
        {
            _dummies.AddItem($"Dummy {dummyId}", (int)dummyId);
        }

        SetNames(_filter.Text);
    }

    public void SetStatus(string status)
    {
        _status.Text = status;
    }

    public override void _Process(double delta)
    {
        if (_renderer == null)
        {
            return;
        }

        _counters.Text = $"Instances {_renderer.Manager.InstanceCount}, draws {_renderer.DrawCount}, "
                         + $"decals {_renderer.Manager.Decals.Count}, "
                         + $"simulation {_renderer.SimulationTime.TotalMilliseconds:0.000} ms";
    }

    private void SetNames(string filter)
    {
        _names.Clear();
        _shownEffects.Clear();

        foreach (var effect in _allEffects)
        {
            if (effect.Path.Contains(filter, StringComparison.OrdinalIgnoreCase))
            {
                _names.AddItem(effect.Path);
                _shownEffects.Add(effect);
            }
        }
    }

    private void PlaySelected()
    {
        var selected = _names.GetSelectedItems();

        if (selected.Length > 0)
        {
            RequestPlay(selected[0]);
        }
    }

    private void RequestPlay(int index)
    {
        PlayRequested?.Invoke(_shownEffects[index]);
    }
}
