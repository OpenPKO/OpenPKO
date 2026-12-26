using System;
using Godot;

namespace OpenPKO.Client.EngineTests.Test.Features.Characters;

internal static class SkinningShader
{
    private const int TexelsPerBind = 3;

    private const float LoopedFramesPerSecond = 30f;

    private const float LoopedPhaseRange = 100f;

    private static readonly StringName BoneFrames = "bone_frames";

    private static readonly StringName ClipA = "clip_a";

    private static readonly StringName ClipB = "clip_b";

    private static readonly StringName Fade = "fade";

    private static readonly StringName RigidBind = "rigid_bind";

    private static readonly StringName[] RigidRows = ["rigid_row0", "rigid_row1", "rigid_row2"];

    public static Transform3D PoseRigid(MeshInstance3D mesh, double time)
    {
        var image = ((ShaderMaterial)mesh.GetActiveMaterial(0)).GetShaderParameter(BoneFrames).As<Texture2D>()
            .GetImage();
        var bind = mesh.GetInstanceShaderParameter(RigidBind).AsInt32();
        var rigid = ToTransform(mesh.GetInstanceShaderParameter(RigidRows[0]).AsVector4(),
            mesh.GetInstanceShaderParameter(RigidRows[1]).AsVector4(),
            mesh.GetInstanceShaderParameter(RigidRows[2]).AsVector4());

        return SamplePose(mesh, image, bind, time) * rigid;
    }

    public static Transform3D PoseLooped(Image image, int bind, Vector3 origin, double time)
    {
        var count = image.GetPixel(bind * TexelsPerBind, 0).R;

        return SampleClip(image, new Vector4(1f, count, -MeasurePhase(origin), LoopedFramesPerSecond), true, bind, time);
    }

    public static float MeasurePhase(Vector3 origin)
    {
        var hash = BitConverter.SingleToUInt32Bits(origin.X) * 0x9E3779B1u
                   ^ BitConverter.SingleToUInt32Bits(origin.Z) * 0x85EBCA77u;

        hash ^= hash >> 16;
        hash *= 0x7FEB352Du;
        hash ^= hash >> 15;

        return (hash >> 8) / 16777216f * LoopedPhaseRange;
    }

    private static Transform3D SamplePose(MeshInstance3D mesh, Image image, int bind, double time)
    {
        var fade = mesh.GetInstanceShaderParameter(Fade).AsVector4();
        var pose = SampleClip(image, mesh.GetInstanceShaderParameter(ClipA).AsVector4(), fade.Z > 0.5f, bind, time);

        if (fade.Y <= 0f)
        {
            return pose;
        }

        var weight = Mathf.Clamp((float)((time - fade.X) / fade.Y), 0f, 1f);

        return Mix(pose, SampleClip(image, mesh.GetInstanceShaderParameter(ClipB).AsVector4(), fade.W > 0.5f, bind,
            time), weight);
    }

    private static Transform3D SampleClip(Image image, Vector4 clip, bool loops, int bind, double time)
    {
        var last = clip.Y - 1f;
        var frame = (float)(Mathf.Max(time - clip.Z, 0.0) * clip.W);

        frame = loops && last > 0f ? Mathf.PosMod(frame, last) : Mathf.Min(frame, last);

        var first = Mathf.Floor(frame);

        return Mix(ReadFrame(image, (int)(clip.X + first), bind),
            ReadFrame(image, (int)(clip.X + Mathf.Min(first + 1f, last)), bind), frame - first);
    }

    private static Transform3D ReadFrame(Image image, int row, int bind)
    {
        var x = bind * TexelsPerBind;

        return ToTransform(ToVector(image.GetPixel(x, row)), ToVector(image.GetPixel(x + 1, row)),
            ToVector(image.GetPixel(x + 2, row)));
    }

    private static Transform3D Mix(Transform3D from, Transform3D to, float weight)
    {
        return new Transform3D(
            from.Basis.Column0.Lerp(to.Basis.Column0, weight),
            from.Basis.Column1.Lerp(to.Basis.Column1, weight),
            from.Basis.Column2.Lerp(to.Basis.Column2, weight),
            from.Origin.Lerp(to.Origin, weight));
    }

    private static Vector4 ToVector(Color texel)
    {
        return new Vector4(texel.R, texel.G, texel.B, texel.A);
    }

    private static Transform3D ToTransform(Vector4 row0, Vector4 row1, Vector4 row2)
    {
        return new Transform3D(
            new Vector3(row0.X, row1.X, row2.X),
            new Vector3(row0.Y, row1.Y, row2.Y),
            new Vector3(row0.Z, row1.Z, row2.Z),
            new Vector3(row0.W, row1.W, row2.W));
    }
}
