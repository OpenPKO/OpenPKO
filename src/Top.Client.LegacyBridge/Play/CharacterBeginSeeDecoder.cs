using System;
using Top.Client.LegacyBridge.Quests;
using Top.Client.Messages;
using Top.Client.Messages.Play.Data;
using Top.Client.Messages.Play.Events;
using Top.Legacy.Protocol.Messages.Play;
using Top.Legacy.Protocol.Packets;

namespace Top.Client.LegacyBridge.Play
{
    public static class CharacterBeginSeeDecoder
    {
        public static IServerEvent Decode(PacketReader packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            var appeared = CharacterBeginSee.Read(packet);
            var character = CharacterStateMapper.ToCharacterState(appeared.Actor, appeared.Attributes) with
            {
                NpcType = appeared.NpcShow.NpcType,
                QuestMark = NpcQuestMarkMapper.ToQuestMark(appeared.NpcShow.NpcState),
            };

            return new CharacterAppearedEvent(
                appeared switch
                {
                    { Seat: { } seat } => character with
                    {
                        IsResting = RestPoseMapper.IsResting(seat.Pose), Angle = seat.Angle
                    },
                    { Lean: { State: LeanNotice.LeaningState } lean } => character with
                    {
                        Posture = PostureMapper.ToPosture(lean.Pose, lean.Angle, lean.Position, lean.Height)
                    },
                    _ => character,
                },
                (SeeType)appeared.SeeType,
                SceneEventMapper.ToSceneEvent(appeared.Actor.Event))
            {
                SkillStates = SkillStateMapper.ToSkillStates(appeared.ServerTime, appeared.SkillStates),
            };
        }
    }
}
