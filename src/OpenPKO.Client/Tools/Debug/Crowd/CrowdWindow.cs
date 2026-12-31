using System;
using Godot;

namespace OpenPKO.Client.Tools.Debug.Crowd;

public partial class CrowdWindow : DebugWindow
{
    private const int MaxCount = 5000;

    private const int MaxPercent = 100;

    private const double MaxRadius = 200;

    private static readonly CrowdSettings Defaults = new CrowdSettings();

    private readonly SpinBox _count = new SpinBox { MinValue = 1, MaxValue = MaxCount, Value = Defaults.Count };

    private readonly SpinBox _seed = new SpinBox { MinValue = 0, MaxValue = int.MaxValue, Value = Defaults.Seed };

    private readonly OptionButton _area = new OptionButton();

    private readonly SpinBox _circleRadius = new SpinBox
    {
        MinValue = 1, MaxValue = MaxRadius, Value = Defaults.CircleRadius, Format = "%s m"
    };

    private readonly SpinBox _walkerPercent = new SpinBox
    {
        MinValue = 0, MaxValue = MaxPercent, Value = Defaults.WalkerPercent, Format = "%s %%"
    };

    private readonly CheckBox _hasEffects = new CheckBox { ButtonPressed = Defaults.HasEffects };

    private readonly Button _spawn = new Button { Text = "Spawn" };

    private readonly Button _despawn = new Button { Text = "Despawn" };

    private readonly Button _runBenchmark = new Button { Text = "Run benchmark" };

    private readonly TextEdit _results = new TextEdit
    {
        Editable = false,
        WrapMode = TextEdit.LineWrappingMode.Boundary,
        SizeFlagsVertical = Control.SizeFlags.ExpandFill
    };

    public CrowdWindow()
    {
        Name = nameof(CrowdWindow);
        Title = "Crowd";

        foreach (var area in Enum.GetValues<CrowdArea>())
        {
            _area.AddItem(area.ToString(), (int)area);
        }

        _area.Selected = (int)Defaults.Area;
        _area.ItemSelected += _ => EnableRadiusForArea();

        EnableRadiusForArea();

        _spawn.Pressed += () => SpawnRequested?.Invoke();
        _despawn.Pressed += () => DespawnRequested?.Invoke();
        _runBenchmark.Pressed += () => BenchmarkRequested?.Invoke();

        var settings = new GridContainer { Columns = 2 };

        AddSetting(settings, "Count", _count);
        AddSetting(settings, "Seed", _seed);
        AddSetting(settings, "Area", _area);
        AddSetting(settings, "Circle radius", _circleRadius);
        AddSetting(settings, "Walkers", _walkerPercent);
        AddSetting(settings, "Effects", _hasEffects);

        var buttons = new HBoxContainer();

        buttons.AddChild(_spawn);
        buttons.AddChild(_despawn);
        buttons.AddChild(_runBenchmark);

        var layout = new VBoxContainer();

        layout.AddChild(settings);
        layout.AddChild(buttons);
        layout.AddChild(_results);

        AddContent(layout);
    }

    public event Action? SpawnRequested;

    public event Action? DespawnRequested;

    public event Action? BenchmarkRequested;

    public CrowdSettings Settings => new CrowdSettings((int)_count.Value, (int)_seed.Value,
        (CrowdArea)_area.GetSelectedId(), (float)_circleRadius.Value, (int)_walkerPercent.Value,
        _hasEffects.ButtonPressed);

    public void ClearRows()
    {
        _results.Text = string.Empty;
    }

    public void ShowRow(string row)
    {
        _results.Text += row + "\n";
    }

    public void SetBusy(bool isBusy)
    {
        _spawn.Disabled = isBusy;
        _despawn.Disabled = isBusy;
        _runBenchmark.Disabled = isBusy;
    }

    private static void AddSetting(GridContainer settings, string name, Control control)
    {
        control.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;

        settings.AddChild(new Label { Text = name });
        settings.AddChild(control);
    }

    private void EnableRadiusForArea()
    {
        _circleRadius.Editable = (CrowdArea)_area.GetSelectedId() == CrowdArea.Circle;
    }
}
