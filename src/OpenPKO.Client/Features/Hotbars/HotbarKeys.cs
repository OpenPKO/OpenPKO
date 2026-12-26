using System.Linq;
using Godot;

namespace OpenPKO.Client.Features.Hotbars;

public static class HotbarKeys
{
    private static readonly StringName PageTurnAction = "hotbar_page_next";

    private static readonly StringName[] MainBarActions = Enumerable.Range(1, Hotbar.PageSize)
        .Select(number => new StringName($"hotbar_{number}"))
        .ToArray();

    private static readonly StringName[] SecondBarActions = Enumerable.Range(1, Hotbar.PageSize)
        .Select(number => new StringName($"second_hotbar_{number}"))
        .ToArray();

    public static bool IsPageTurn(InputEvent inputEvent)
    {
        return inputEvent.IsActionPressed(PageTurnAction);
    }

    public static int? FindSlot(InputEvent inputEvent, Hotbar bar)
    {
        for (var position = 0; position < Hotbar.PageSize; position++)
        {
            if (inputEvent.IsActionPressed(MainBarActions[position]))
            {
                return bar.ToMainBarIndex(position);
            }

            if (inputEvent.IsActionPressed(SecondBarActions[position]))
            {
                return bar.ToSecondBarIndex(position);
            }
        }

        return null;
    }
}
