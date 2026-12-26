using Godot;
using OpenPKO.Client.UI.Theming;

namespace OpenPKO.Client.Features.Maps.Views;

public static class MapMarkerStyle
{
    public static readonly StringName Layer = "MapMarkerLayer";

    public static readonly StringName PlayerName = "player";

    public static readonly StringName CameraConeName = "camera_cone";

    public static readonly StringName OutlineName = "outline";

    public static readonly StringName PartyName = "party";

    public static readonly StringName OtherPlayerName = "other_player";

    public static readonly StringName MonsterName = "monster";

    public static readonly StringName PetName = "pet";

    public static readonly StringName ResourceName = "resource";

    public static readonly StringName SameSideName = "side_same";

    public static readonly StringName EnemySideName = "side_enemy";

    public static readonly StringName WalkTargetName = "walk_target";

    public static readonly StringName QuestName = "quest";

    public static readonly StringName NpcBackgroundName = "npc_background";

    public static readonly StringName NpcRingName = "npc_ring";

    public static readonly StringName NpcGenericName = "npc_generic";

    private static readonly StringName ControlType = "Control";

    public static void Build(Theme theme, ThemeContext context)
    {
        theme.SetTypeVariation(Layer, ControlType);
        theme.SetColor(PlayerName, Layer, context.Get(ThemeRegistry.MapMarkerPlayer));
        theme.SetColor(CameraConeName, Layer, context.Get(ThemeRegistry.MapMarkerCameraCone));
        theme.SetColor(OutlineName, Layer, context.Get(ThemeRegistry.MapMarkerOutline));
        theme.SetColor(PartyName, Layer, context.Get(ThemeRegistry.MapMarkerParty));
        theme.SetColor(OtherPlayerName, Layer, context.Get(ThemeRegistry.MapMarkerOtherPlayer));
        theme.SetColor(MonsterName, Layer, context.Get(ThemeRegistry.MapMarkerMonster));
        theme.SetColor(PetName, Layer, context.Get(ThemeRegistry.MapMarkerPet));
        theme.SetColor(ResourceName, Layer, context.Get(ThemeRegistry.MapMarkerResource));
        theme.SetColor(SameSideName, Layer, context.Get(ThemeRegistry.MapMarkerSideSame));
        theme.SetColor(EnemySideName, Layer, context.Get(ThemeRegistry.MapMarkerSideEnemy));
        theme.SetColor(WalkTargetName, Layer, context.Get(ThemeRegistry.MapMarkerWalkTarget));
        theme.SetColor(QuestName, Layer, context.Get(ThemeRegistry.MapMarkerQuest));
        theme.SetColor(NpcBackgroundName, Layer, context.Get(ThemeRegistry.MapMarkerNpcBackground));
        theme.SetColor(NpcRingName, Layer, context.Get(ThemeRegistry.MapMarkerNpcRing));
        theme.SetColor(NpcGenericName, Layer, context.Get(ThemeRegistry.MapMarkerNpcGeneric));
    }
}
