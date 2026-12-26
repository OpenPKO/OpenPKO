using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using OpenPKO.Client.Core;
using OpenPKO.Client.Features.Lobby.Create.Widgets;
using OpenPKO.Client.Features.MainMenu;
using OpenPKO.Client.Messages;
using OpenPKO.Client.Messages.Account.Events;
using OpenPKO.Client.Messages.Events;
using OpenPKO.Client.UI;
using OpenPKO.Client.UI.Localization;
using OpenPKO.Client.UI.Popups;
using OpenPKO.Logging;

namespace OpenPKO.Client.Features.Lobby.Create;

public partial class CharacterCreationScreen : Screen
{
    private const double FadeSeconds = 0.3;

    private const float LightLevel = 0.45f;

    private const float TurnStepDegrees = 45f;

    private const float DragDegreesPerPixel = 0.6f;

    private const int FirstClassLevel = 10;

    private const int AdvancedClassLevel = 40;

    private static readonly Dictionary<CharacterNameResult, string> NameResultKeys = new()
    {
        [CharacterNameResult.Empty] = "lobby.creation.name-too-short",
        [CharacterNameResult.TooShort] = "lobby.creation.name-too-short",
        [CharacterNameResult.TooLong] = "lobby.creation.name-too-long",
        [CharacterNameResult.NotLettersOrDigits] = "lobby.creation.name-not-letters-or-digits",
    };

    private readonly List<CityArea> _cityAreas = [];

    private IServerConnection _connection = null!;

    private Localizer _localizer = null!;

    private IReadOnlyList<string> _startingCharacterNames = [];

    private IReadOnlyDictionary<int, string> _jobNames = new Dictionary<int, string>();

    private Tween? _fade;

    private bool _isDragging;

    [Export] public Control Dim { get; set; } = null!;

    [Export] public Control MenuScrim { get; set; } = null!;

    [Export] public Control Intro { get; set; } = null!;

    [Export] public Container CharacterRows { get; set; } = null!;

    [Export] public PackedScene CharacterRowScene { get; set; } = null!;

    [Export] public Button IntroExitButton { get; set; } = null!;

    [Export] public Button StartButton { get; set; } = null!;

    [Export] public StepBlock Block { get; set; } = null!;

    [Export] public Label BlockTitle { get; set; } = null!;

    [Export] public Control PickPage { get; set; } = null!;

    [Export] public Button PickExitButton { get; set; } = null!;

    [Export] public Control PathsPage { get; set; } = null!;

    [Export] public ClassTree ClassTree { get; set; } = null!;

    [Export] public Button PathsCancelButton { get; set; } = null!;

    [Export] public Button ContinueButton { get; set; } = null!;

    [Export] public Control LookPage { get; set; } = null!;

    [Export] public LineEdit NameEdit { get; set; } = null!;

    [Export] public Stepper HairStepper { get; set; } = null!;

    [Export] public Stepper FaceStepper { get; set; } = null!;

    [Export] public Button LookBackButton { get; set; } = null!;

    [Export] public Button ChooseCityButton { get; set; } = null!;

    [Export] public Control CityPage { get; set; } = null!;

    [Export] public Button CityBackButton { get; set; } = null!;

    [Export] public Control ConfirmPage { get; set; } = null!;

    [Export] public RichTextLabel StartQuestion { get; set; } = null!;

    [Export] public Button ConfirmCancelButton { get; set; } = null!;

    [Export] public Button ConfirmButton { get; set; } = null!;

    [Export] public Control CreatingPage { get; set; } = null!;

    [Export] public Label CreatingLabel { get; set; } = null!;

    [Export] public Control TurnControls { get; set; } = null!;

    [Export] public Button TurnLeftButton { get; set; } = null!;

    [Export] public Button TurnRightButton { get; set; } = null!;

    [Export] public Button FaceFrontButton { get; set; } = null!;

    [Export] public Label TurnInfoLabel { get; set; } = null!;

    [Export] public Label TurnDetailLabel { get; set; } = null!;

    [Export] public Panel ModelPanel { get; set; } = null!;

    [Export] public SubViewportContainer DragArea { get; set; } = null!;

    [Export] public SubViewport ModelViewport { get; set; } = null!;

    [Export] public Node3D ModelStand { get; set; } = null!;

    [Export] public Camera3D ModelCamera { get; set; } = null!;

    [Export] public Control CityMap { get; set; } = null!;

    [Export] public Control CharacterAreaLayer { get; set; } = null!;

    [Export] public PackedScene CharacterAreaScene { get; set; } = null!;

    [Export] public Toast Toast { get; set; } = null!;

    [Export] public MessagePopup MessagePopup { get; set; } = null!;

    [Signal]
    public delegate void StepShownEventHandler();

    [Signal]
    public delegate void LookChangedEventHandler();

    [Signal]
    public delegate void CharacterCreatedEventHandler();

    public CharacterCreationFlow Flow { get; } = new();

    public IReadOnlyList<StartingCharacter> Characters { get; } = StartingCharacterList.Characters;

    public List<CharacterArea> CharacterAreas { get; } = [];

    public List<CharacterDescriptionRow> CharacterDescriptionRows { get; } = [];

    public int ChosenCharacterIndex => Flow.StartingCharacter is { } look
        ? Characters.ToList().FindIndex(character => character.Look == look)
        : -1;

    protected override Control? NavigationStart => Flow.Step switch
    {
        CreationStep.Intro => StartButton,
        CreationStep.Pick => CharacterAreas.FirstOrDefault(),
        CreationStep.Paths => ContinueButton,
        CreationStep.Look => NameEdit,
        CreationStep.City => _cityAreas.FirstOrDefault()?.HitBox,
        CreationStep.Confirm => ConfirmButton,
        _ => null,
    };

    public void Setup(IServerConnection connection, Localizer localizer, IReadOnlyList<string> startingCharacterNames,
        IReadOnlyDictionary<int, string> jobNames)
    {
        _connection = connection;
        _localizer = localizer;
        _startingCharacterNames = startingCharacterNames;
        _jobNames = jobNames;

        BuildCharacterRows();
        BuildCharacterAreas();
        BuildCityAreas();

        StartButton.Pressed += Flow.StartJourney;
        StartButton.Pressed += ShowStep;
        IntroExitButton.Pressed += GoBack;
        PickExitButton.Pressed += Close;
        PathsCancelButton.Pressed += GoBack;
        ContinueButton.Pressed += Continue;
        LookBackButton.Pressed += GoBack;
        ChooseCityButton.Pressed += ChooseCity;
        CityBackButton.Pressed += GoBack;
        ConfirmCancelButton.Pressed += GoBack;
        ConfirmButton.Pressed += Confirm;

        NameEdit.MaxLength = CharacterCreationFlow.LongestNameLength;
        NameEdit.TextChanged += ChangeName;
        NameEdit.TextSubmitted += _ => ChooseCity();
        HairStepper.Stepped += StepHair;
        FaceStepper.Stepped += StepFace;

        TurnLeftButton.Pressed += () => Turn(-TurnStepDegrees);
        TurnRightButton.Pressed += () => Turn(TurnStepDegrees);
        FaceFrontButton.Pressed += FaceFront;
        DragArea.GuiInput += DragModel;

        Block.CancelRequested += GoBack;
        Block.AcceptRequested += Accept;

        Subscribe<CharacterCreatedEvent>(connection, CompleteCreation);
        Subscribe<CreateCharacterFailedEvent>(connection, ReportCreationFailure);
        Subscribe<DisconnectedEvent>(connection, _ => MessagePopup.Hide());

        ShowStep();
    }

    public void PickCharacter(int characterIndex)
    {
        if (Flow.Step != CreationStep.Pick || characterIndex < 0 || characterIndex >= Characters.Count)
        {
            return;
        }

        Flow.PickCharacter(Characters[characterIndex].Look);

        ShowStep();
    }

    private void BuildCharacterRows()
    {
        for (var index = 0; index < Characters.Count; index++)
        {
            var row = CharacterRowScene.Instantiate<CharacterDescriptionRow>();
            var key = Characters[index].TextKey;

            CharacterRows.AddChild(row);
            CharacterDescriptionRows.Add(row);
            row.SetCharacter(StartingCharacterName(index),
                _localizer.Text($"lobby.creation.character.{key}.blurb"));
        }
    }

    private void BuildCharacterAreas()
    {
        for (var index = 0; index < Characters.Count; index++)
        {
            var characterIndex = index;
            var area = CharacterAreaScene.Instantiate<CharacterArea>();

            area.Pressed += () => PickCharacter(characterIndex);
            CharacterAreaLayer.AddChild(area);
            CharacterAreas.Add(area);
        }
    }

    private void BuildCityAreas()
    {
        foreach (var city in StartingCityList.Cities)
        {
            var area = new CityArea { MouseFilter = MouseFilterEnum.Ignore };

            CityMap.AddChild(area);
            area.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
            area.ShowCity(CityName(city), city, StartingCityList.MapSize);
            area.Chosen += () => SelectCity(city);
            area.PointedChanged += ShowCities;

            _cityAreas.Add(area);
        }
    }

    private void ShowStep()
    {
        var step = Flow.Step;

        if (step == CreationStep.Closed)
        {
            Close();

            return;
        }

        var isBlockStep = step is not (CreationStep.Intro or CreationStep.Created);

        Intro.Visible = step == CreationStep.Intro;
        Block.Visible = isBlockStep;
        TurnControls.Visible = step == CreationStep.Look;
        ModelPanel.Visible = step == CreationStep.Look;
        DragArea.Visible = step == CreationStep.Look;
        ModelViewport.RenderTargetUpdateMode = step == CreationStep.Look
            ? SubViewport.UpdateMode.Always
            : SubViewport.UpdateMode.Disabled;
        CityMap.Visible = step is CreationStep.City or CreationStep.Confirm;
        CharacterAreaLayer.Visible = step == CreationStep.Pick;

        ShowCities();
        ShowBlock(step);
        Fade(step);

        if (GetViewport().GuiGetFocusOwner() is { } focused && !focused.IsVisibleInTree())
        {
            focused.ReleaseFocus();
        }

        EmitSignal(SignalName.StepShown);
    }

    private void ShowBlock(CreationStep step)
    {
        var page = step switch
        {
            CreationStep.Paths => PathsPage,
            CreationStep.Look => LookPage,
            CreationStep.City => CityPage,
            CreationStep.Confirm => ConfirmPage,
            CreationStep.Creating => CreatingPage,
            _ => PickPage,
        };

        Block.Subtitle.Visible = false;
        BlockTitle.Visible = true;

        var characterIndex = ChosenCharacterIndex;
        var startingCharacterName = characterIndex >= 0 ? StartingCharacterName(characterIndex) : string.Empty;

        switch (step)
        {
            case CreationStep.Paths:
                _localizer.Bind(BlockTitle, Label.PropertyName.Text, "lobby.creation.paths-title",
                    () => new Dictionary<string, object> { ["character"] = startingCharacterName });
                ShowClassTree(Characters[characterIndex]);
                break;
            case CreationStep.Look:
                BlockTitle.Text = startingCharacterName;
                Block.ShowSubtitle(_localizer, $"lobby.creation.character.{Characters[characterIndex].TextKey}.lore");
                ShowLook();
                break;
            case CreationStep.City:
                _localizer.Bind(BlockTitle, Label.PropertyName.Text, "lobby.creation.city-title");
                ShowCityText(PointedCity());
                break;
            case CreationStep.Confirm when Flow.City is { } city:
                _localizer.Bind(BlockTitle, Label.PropertyName.Text, "lobby.creation.city-title");
                Block.ShowSubtitle(_localizer, $"lobby.creation.city.{city.TextKey}.text");
                ShowStartQuestion(city);
                break;
            case CreationStep.Creating when Flow.City is { } city:
                BlockTitle.Visible = false;
                _localizer.Bind(CreatingLabel, Label.PropertyName.Text, "lobby.creation.setting-sail",
                    () => new Dictionary<string, object> { ["city"] = CityName(city) });
                break;
            default:
                BlockTitle.Visible = false;
                break;
        }

        Block.ShowPage(page, slides: false);
    }

    private void ShowClassTree(StartingCharacter character)
    {
        ClassTree.ShowTree(
            new ClassTreeText(JobName(StartingCharacterList.NewbieJobId), LevelText(StartingCharacterList.StartLevel), LevelText(FirstClassLevel),
                LevelText(AdvancedClassLevel)),
            character.Branches
                .Select(branch => new ClassTreeBranch(JobName(branch.JobId),
                    branch.AdvancedJobIds.Select(JobName).ToList()))
                .ToList());
    }

    private void ShowLook()
    {
        if (Flow.StartingCharacter is not { } character)
        {
            return;
        }

        if (NameEdit.Text != Flow.CharacterName)
        {
            NameEdit.Text = Flow.CharacterName;
        }

        ChooseCityButton.Disabled = string.IsNullOrWhiteSpace(Flow.CharacterName);

        HairStepper.ShowValue(_localizer.Text("lobby.creation.hairstyle-value", new Dictionary<string, object>
        {
            ["index"] = Flow.HairIndex + 1, ["count"] = character.HairCount,
        }));
        FaceStepper.ShowValue(_localizer.Text("lobby.creation.face-value", new Dictionary<string, object>
        {
            ["index"] = Flow.FaceIndex + 1, ["count"] = character.FaceCount,
        }));
        TurnInfoLabel.Text = _localizer.Text("lobby.creation.turn-info", new Dictionary<string, object>
        {
            ["hair"] = Flow.HairIndex + 1, ["face"] = Flow.FaceIndex + 1,
        });
        TurnDetailLabel.Text = _localizer.Text("lobby.creation.turn-detail", new Dictionary<string, object>
        {
            ["degrees"] = Mathf.RoundToInt(Flow.TurnDegrees) % 360,
        });
    }

    private void ShowStartQuestion(StartingCity city)
    {
        var nameColor = StartQuestion.GetThemeColor(CharacterCreationStyle.NameColorName).ToHtml(false);
        var text = _localizer.Text("lobby.creation.start-question", new Dictionary<string, object>
        {
            ["name"] = $"[b][color=#{nameColor}]{Flow.CharacterName}[/color][/b]",
            ["city"] = $"[b][color=#{nameColor}]{CityName(city)}[/color][/b]",
        });

        StartQuestion.Text = $"[right]{text}[/right]";
    }

    private void ShowCities()
    {
        var isChoosing = Flow.Step == CreationStep.City;
        var zoomed = isChoosing ? PointedCity() : Flow.City;

        for (var index = 0; index < _cityAreas.Count; index++)
        {
            _cityAreas[index].AllowChoice(isChoosing);
            _cityAreas[index].Zoom(StartingCityList.Cities[index] == zoomed);
        }

        if (isChoosing)
        {
            ShowCityText(zoomed);
        }
    }

    private void ShowCityText(StartingCity? city)
    {
        var shown = city ?? StartingCityList.DefaultCity;

        Block.ShowSubtitle(_localizer, $"lobby.creation.city.{shown.TextKey}.text");
    }

    private StartingCity? PointedCity()
    {
        var pointed = _cityAreas.FindIndex(area => area.IsPointed);

        return pointed >= 0 ? StartingCityList.Cities[pointed] : null;
    }

    private void Fade(CreationStep step)
    {
        var dim = step switch
        {
            CreationStep.Intro => 1f,
            CreationStep.Pick => 0f,
            _ => LightLevel,
        };
        var scrim = step switch
        {
            CreationStep.Intro => 0f,
            CreationStep.Pick => LightLevel,
            _ => 1f,
        };

        _fade?.Kill();
        _fade = CreateTween().SetParallel();
        _fade.TweenProperty(Dim, "modulate:a", dim, FadeSeconds);
        _fade.TweenProperty(MenuScrim, "modulate:a", scrim, FadeSeconds);
    }

    private void Continue()
    {
        if (Flow.Step != CreationStep.Paths)
        {
            return;
        }

        Flow.Continue();

        ShowStep();
        EmitSignal(SignalName.LookChanged);
    }

    private void ChangeName(string text)
    {
        Flow.ChangeName(text);

        ChooseCityButton.Disabled = string.IsNullOrWhiteSpace(text);
    }

    private void ChooseCity()
    {
        if (Flow.Step != CreationStep.Look || ChooseCityButton.Disabled)
        {
            return;
        }

        var result = Flow.ChooseCity();

        if (result != CharacterNameResult.Valid)
        {
            Toast.ShowMessage(_localizer.Text(NameResultKeys[result]));

            return;
        }

        GetViewport().GuiReleaseFocus();

        ShowStep();
    }

    private void SelectCity(StartingCity city)
    {
        if (Flow.Step != CreationStep.City)
        {
            return;
        }

        Flow.SelectCity(city);

        ShowStep();
    }

    private void Confirm()
    {
        if (Flow.Step != CreationStep.Confirm)
        {
            return;
        }

        var command = Flow.Create();

        ShowStep();

        _connection.Send(command);
    }

    private void Accept()
    {
        if (Flow.Step == CreationStep.Look)
        {
            ChooseCity();
        }
    }

    private void StepHair(int step)
    {
        ChangeLook(() => Flow.StepHair(step));
    }

    private void StepFace(int step)
    {
        ChangeLook(() => Flow.StepFace(step));
    }

    private void Turn(float degrees)
    {
        ChangeLook(() => Flow.Turn(degrees));
    }

    private void FaceFront()
    {
        ChangeLook(Flow.FaceFront);
    }

    private void ChangeLook(Action change)
    {
        change();

        ShowLook();
        EmitSignal(SignalName.LookChanged);
    }

    private void DragModel(InputEvent inputEvent)
    {
        switch (inputEvent)
        {
            case InputEventMouseButton { ButtonIndex: MouseButton.Left } button:
                _isDragging = button.Pressed;
                DragArea.AcceptEvent();
                break;
            case InputEventMouseMotion motion when _isDragging:
                Turn(motion.Relative.X * DragDegreesPerPixel);
                DragArea.AcceptEvent();
                break;
        }
    }

    private void GoBack()
    {
        if (MessagePopup.Visible)
        {
            return;
        }

        Flow.GoBack();

        ShowStep();
    }

    private void CompleteCreation(CharacterCreatedEvent created)
    {
        if (Flow.Step != CreationStep.Creating)
        {
            return;
        }

        Flow.CompleteCreation();

        EmitSignal(SignalName.CharacterCreated);
    }

    private void ReportCreationFailure(CreateCharacterFailedEvent failed)
    {
        if (Flow.Step != CreationStep.Creating)
        {
            return;
        }

        Log.Warning($"create character failed with code {failed.Code}");

        Flow.FailCreation(failed.Code);

        ShowStep();

        MessagePopup.Open(_localizer.Text("lobby.creation.failed-title"),
            _localizer.Text(ServerErrorText.ToKey(failed.Code)));
    }

    private string StartingCharacterName(int index)
    {
        return index < _startingCharacterNames.Count ? _startingCharacterNames[index] : Characters[index].TextKey;
    }

    private string JobName(int jobId)
    {
        return _jobNames.TryGetValue(jobId, out var name) ? name : jobId.ToString();
    }

    private string LevelText(int level)
    {
        return _localizer.Text("lobby.creation.level", new Dictionary<string, object> { ["level"] = level });
    }

    private string CityName(StartingCity city)
    {
        return _localizer.Text($"lobby.creation.city.{city.TextKey}.name");
    }
}
