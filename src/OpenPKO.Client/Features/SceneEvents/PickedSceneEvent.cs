using OpenPKO.Client.UI.Cursors;
using OpenPKO.Contracts.Tables.World;

namespace OpenPKO.Client.Features.SceneEvents;

public record PickedSceneEvent(SceneEventSpot Spot, bool IsClickable)
{
    public WorldCursor Cursor => !IsClickable
        ? WorldCursor.Forbid
        : Spot.Entry.Cursor switch
        {
            SceneEventCursor.Attack => WorldCursor.Attack,
            SceneEventCursor.Skill => WorldCursor.Skill,
            SceneEventCursor.Land => WorldCursor.Land,
            SceneEventCursor.Board => WorldCursor.Board,
            SceneEventCursor.Forbid => WorldCursor.Forbid,
            SceneEventCursor.Pick => WorldCursor.Pick,
            SceneEventCursor.Camera => WorldCursor.Camera,
            SceneEventCursor.Chat => WorldCursor.Chat,
            SceneEventCursor.Player => WorldCursor.Player,
            SceneEventCursor.Hide => WorldCursor.Hide,
            SceneEventCursor.Search => WorldCursor.Search,
            SceneEventCursor.Block => WorldCursor.Block,
            SceneEventCursor.Repair => WorldCursor.Repair,
            SceneEventCursor.Feed => WorldCursor.Feed,
            _ => WorldCursor.Active,
        };
}
