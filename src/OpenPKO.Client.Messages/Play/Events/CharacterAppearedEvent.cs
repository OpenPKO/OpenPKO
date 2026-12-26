using System;
using System.Collections.Generic;
using OpenPKO.Client.Messages.Play.Data;

namespace OpenPKO.Client.Messages.Play.Events
{
    public class CharacterAppearedEvent : IServerEvent
    {
        public CharacterAppearedEvent(CharacterState character, SeeType seeType, SceneEvent? sceneEvent)
        {
            Character = character ?? throw new ArgumentNullException(nameof(character));
            SeeType = seeType;
            SceneEvent = sceneEvent;
        }

        public CharacterState Character { get; }

        public SeeType SeeType { get; }

        public SceneEvent? SceneEvent { get; }

        public IReadOnlyList<CharacterSkillState> SkillStates { get; init; } = [];
    }
}
