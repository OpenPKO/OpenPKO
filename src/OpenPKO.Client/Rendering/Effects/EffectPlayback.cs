using System.Collections.Generic;
using Godot;

namespace OpenPKO.Client.Rendering.Effects;

public abstract class EffectPlayback
{
    public abstract bool Step(float delta, in Transform3D emitter, in Basis board, IRandomSource random,
        ITerrain? terrain);

    public virtual void MoveHits(List<HitEffectEvent> hits)
    {
    }

    public virtual void AddShownStrips(List<StripPlayback> strips)
    {
    }

    public virtual void AddShownDecals(List<EffectDecal> decals)
    {
    }

    public abstract void MergeBounds();

    public abstract void Release();
}
