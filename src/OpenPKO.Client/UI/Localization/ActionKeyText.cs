using System.Collections.Generic;
using System.Linq;
using System.Text;
using Godot;

namespace OpenPKO.Client.UI.Localization;

public class ActionKeyText(Localizer localizer)
{
    private const string ChordTextKey = "input.chord";

    private const string KeyTextKeyPrefix = "input.key.";

    private const string OptionTextKey = "input.key.option";

    private const string MacOsName = "macOS";

    public string Format(StringName action)
    {
        if (InputMap.ActionGetEvents(action).OfType<InputEventKey>().FirstOrDefault() is not { } keyEvent)
        {
            return "";
        }

        var text = FormatKey(keyEvent.Keycode != Key.None
            ? keyEvent.Keycode
            : DisplayServer.KeyboardGetKeycodeFromPhysical(keyEvent.PhysicalKeycode));

        foreach (var modifier in ListModifiers(keyEvent).Reverse())
        {
            text = localizer.Text(ChordTextKey, new Dictionary<string, object>
            {
                ["modifier"] = FormatKey(modifier),
                ["key"] = text,
            });
        }

        return text;
    }

    private static IEnumerable<Key> ListModifiers(InputEventKey keyEvent)
    {
        if (keyEvent.CtrlPressed)
        {
            yield return Key.Ctrl;
        }

        if (keyEvent.ShiftPressed)
        {
            yield return Key.Shift;
        }

        if (keyEvent.AltPressed)
        {
            yield return Key.Alt;
        }

        if (keyEvent.MetaPressed)
        {
            yield return Key.Meta;
        }
    }

    private string FormatKey(Key keycode)
    {
        if (keycode == Key.Alt && OS.GetName() == MacOsName)
        {
            return localizer.Text(OptionTextKey);
        }

        if (keycode < Key.Special && Rune.IsValid((int)keycode) && new Rune((int)keycode) is var character &&
            !Rune.IsControl(character) && !Rune.IsWhiteSpace(character))
        {
            return character.ToString();
        }

        return localizer.Text(KeyTextKeyPrefix + keycode.ToString().ToLowerInvariant());
    }
}
