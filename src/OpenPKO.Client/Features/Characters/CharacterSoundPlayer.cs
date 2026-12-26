using Godot;
using OpenPKO.Client.Features.World;
using OpenPKO.Contracts.Tables.Characters;
using OpenPKO.Contracts.Tables.Rigs;

namespace OpenPKO.Client.Features.Characters;

public class CharacterSoundPlayer(CharacterSounds sounds, PositionalSound positionalSound)
{
    private const double BreathGapSeconds = 8;

    private double _nextFootstepTime;

    private double _nextBreathTime;

    public void PlayAnimationEventSound(string animationEvent, Vector2 mapPoint)
    {
        switch (animationEvent)
        {
            case AnimationEvent.Footstep:
                PlayFootstep(mapPoint);

                break;
            case AnimationEvent.Breath:
                PlayBreath(mapPoint);

                break;
        }
    }

    public void PlayBreath(Vector2 mapPoint)
    {
        var now = ReadSeconds();

        if (now >= _nextBreathTime && positionalSound.Play(sounds.BreathPath, mapPoint) > 0)
        {
            _nextBreathTime = now + BreathGapSeconds;
        }
    }

    public void PlayDeath(Vector2 mapPoint)
    {
        positionalSound.Play(sounds.DeathPath, mapPoint);
    }

    private void PlayFootstep(Vector2 mapPoint)
    {
        var now = ReadSeconds();

        if (now >= _nextFootstepTime)
        {
            _nextFootstepTime = now + positionalSound.Play(sounds.FootstepPath, mapPoint);
        }
    }

    private static double ReadSeconds()
    {
        return Time.GetTicksMsec() / 1000.0;
    }
}
