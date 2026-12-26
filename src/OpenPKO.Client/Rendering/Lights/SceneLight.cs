using System;
using Godot;
using OpenPKO.Contracts;
using OpenPKO.Contracts.Assets.Models;
using OpenPKO.Contracts.Tables.World;

namespace OpenPKO.Client.Rendering.Lights;

public partial class SceneLight : OmniLight3D
{
    private PointLightKey[] _keys = [];

    private float _colorScale;

    private double _frame;

    public static SceneLight Create(PointLightEntry pointLight, float colorScale)
    {
        var light = new SceneLight
        {
            OmniAttenuation = 0, _keys = CloseLoop(pointLight.Animation ?? []), _colorScale = colorScale,
        };

        light.SetLight(ToColor(pointLight.Color), pointLight.Range);
        light.SetProcess(light._keys.Length > 1);

        if (light._keys.Length > 1)
        {
            light._Process(0);
        }

        return light;
    }

    private static PointLightKey[] CloseLoop(PointLightKey[] keys)
    {
        if (keys.Length < 2 || (keys[^1].Color.Equals(keys[0].Color) && keys[^1].Range == keys[0].Range))
        {
            return keys;
        }

        var closing = new PointLightKey
        {
            Frame = keys[^1].Frame * 2 - keys[^2].Frame, Color = keys[0].Color, Range = keys[0].Range,
        };

        return [..keys, closing];
    }

    public override void _Process(double delta)
    {
        _frame = (_frame + delta * AnimationRate.FramesPerSecond) % _keys[^1].Frame;

        var next = Array.FindIndex(_keys, key => key.Frame > _frame);
        var from = _keys[next - 1];
        var to = _keys[next];
        var weight = (float)((_frame - from.Frame) / (to.Frame - from.Frame));

        SetLight(ToColor(from.Color).Lerp(ToColor(to.Color), weight), Mathf.Lerp(from.Range, to.Range, weight));
    }

    private void SetLight(Color color, float range)
    {
        LightColor = color * _colorScale;
        OmniRange = range;
    }

    private static Color ToColor(Rgb color)
    {
        return Color.Color8(color.R, color.G, color.B);
    }
}
