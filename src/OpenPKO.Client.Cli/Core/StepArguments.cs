using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Numerics;

namespace OpenPKO.Client.Cli.Core;

public class StepArguments(IReadOnlyList<string> values)
{
    private const double MaximumSeconds = 24 * 60 * 60;

    private const int MaximumBagSlot = short.MaxValue;

    private const string EmptyBagSlot = "-";

    private const int MaximumSkillId = short.MaxValue;

    public string ReadText(int index)
    {
        return values[index];
    }

    public float ReadMeters(int index)
    {
        if (float.TryParse(values[index], NumberStyles.Float, CultureInfo.InvariantCulture, out var meters) &&
            float.IsFinite(meters))
        {
            return meters;
        }

        throw new StepFailedException($"'{values[index]}' is not a number of meters");
    }

    public int ReadWholeMeters(int index)
    {
        if (int.TryParse(values[index], NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var meters))
        {
            return meters;
        }

        throw new StepFailedException($"'{values[index]}' is not a whole number of meters");
    }

    public Vector2? FindPoint(int index)
    {
        var parts = values[index].Split(',');

        return parts.Length == 2 &&
            float.TryParse(parts[0], NumberStyles.Float, CultureInfo.InvariantCulture, out var x) &&
            float.TryParse(parts[1], NumberStyles.Float, CultureInfo.InvariantCulture, out var y) &&
            float.IsFinite(x) && float.IsFinite(y)
                ? new Vector2(x, y)
                : null;
    }

    public int ReadBagSlot(int index)
    {
        if (int.TryParse(values[index], NumberStyles.None, CultureInfo.InvariantCulture, out var bagSlot) &&
            bagSlot <= MaximumBagSlot)
        {
            return bagSlot;
        }

        throw new StepFailedException($"'{values[index]}' is not a bag slot from 0 to {MaximumBagSlot}");
    }

    public IReadOnlyList<int?> ReadBagSlotList(int index)
    {
        return values[index].Split(',').Select(text => text == EmptyBagSlot
            ? (int?)null
            : int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out var bagSlot) &&
              bagSlot <= MaximumBagSlot
                ? bagSlot
                : throw new StepFailedException(
                    $"'{text}' is not a bag slot from 0 to {MaximumBagSlot} or {EmptyBagSlot} for an empty slot"))
            .ToArray();
    }

    public int ReadSkillId(int index)
    {
        if (int.TryParse(values[index], NumberStyles.None, CultureInfo.InvariantCulture, out var skillId) &&
            skillId is > 0 and <= MaximumSkillId)
        {
            return skillId;
        }

        throw new StepFailedException($"'{values[index]}' is not a skill id from 1 to {MaximumSkillId}");
    }

    public int ReadNumber(int index, int maximum, string name)
    {
        if (int.TryParse(values[index], NumberStyles.None, CultureInfo.InvariantCulture, out var number) &&
            number <= maximum)
        {
            return number;
        }

        throw new StepFailedException($"'{values[index]}' is not a {name} from 0 to {maximum}");
    }

    public uint ReadBitField(int index)
    {
        var text = values[index];
        var isHex = text.StartsWith("0x", StringComparison.OrdinalIgnoreCase);

        if (uint.TryParse(isHex ? text[2..] : text, isHex ? NumberStyles.AllowHexSpecifier : NumberStyles.None,
                CultureInfo.InvariantCulture, out var bits))
        {
            return bits;
        }

        throw new StepFailedException($"'{text}' is not a bit field such as 33 or 0x21");
    }

    public TimeSpan ReadSeconds(int index)
    {
        if (double.TryParse(values[index], NumberStyles.Float, CultureInfo.InvariantCulture, out var seconds) &&
            seconds is >= 0 and <= MaximumSeconds)
        {
            return TimeSpan.FromSeconds(seconds);
        }

        throw new StepFailedException($"'{values[index]}' is not a number of seconds");
    }

    public TimeSpan ReadTimeLimit(int index)
    {
        if (index >= values.Count)
        {
            return ScenarioSession.DefaultTimeLimit;
        }

        var timeLimit = ReadSeconds(index);

        return timeLimit > TimeSpan.Zero
            ? timeLimit
            : throw new StepFailedException($"the time limit must be more than 0 seconds, got '{values[index]}'");
    }

    public Type ReadEventType(int index)
    {
        return ServerEventType.Find(values[index]) ??
               throw new StepFailedException($"no server event is named {values[index]}");
    }
}
