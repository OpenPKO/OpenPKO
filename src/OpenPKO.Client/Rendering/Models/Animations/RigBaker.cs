using System;
using System.Collections.Generic;
using Godot;
using OpenPKO.Contracts.Assets.Models;
using OpenPKO.Contracts.Tables.Rigs;
using OpenPKO.Logging;

namespace OpenPKO.Client.Rendering.Models.Animations;

public static class RigBaker
{
    private const float FrameRounding = 0.001f;

    private const int TexelsPerBind = 3;

    private const int ChannelsPerTexel = 4;

    private const int RestRow = 0;

    private const int RestRowCount = 1;

    public static RigFrames Bake(RigSkeleton skeleton, IReadOnlyList<RigSkeleton.Bind> binds,
        IReadOnlyDictionary<string, Animation> clips, IReadOnlyDictionary<string, RigClip> rigClips)
    {
        var dummies = FindDummyBinds(skeleton, binds);
        var dummyRows = new Dictionary<int, Transform3D[]>();
        var bakedClips = new Dictionary<string, BakedClip>();
        var rowCount = RestRowCount;

        foreach (var (name, animation) in clips)
        {
            var length = (float)animation.Length;
            var clip = new BakedClip(rowCount, CountFrames(length), length);

            bakedClips[name] = clip;
            rowCount += clip.FrameCount;
        }

        foreach (var dummy in dummies)
        {
            dummyRows.TryAdd(dummy.Bind, new Transform3D[rowCount]);
        }

        var width = binds.Count * TexelsPerBind;
        var texels = new Half[rowCount * width * ChannelsPerTexel];
        var pose = new Pose(skeleton.Bones);
        var restBounds = MeasureJoints(pose.ComposeRest());
        var bounds = restBounds;

        WriteRow(texels, width, RestRow, pose.ComposeRest(), binds, dummyRows);

        foreach (var (name, animation) in clips)
        {
            var clip = bakedClips[name];
            var tracks = ReadTracks(animation, skeleton);
            var rigClip = rigClips.GetValueOrDefault(name);

            for (var frame = 0; frame < clip.FrameCount; frame++)
            {
                var time = ToTime(clip, frame);
                var globals = pose.Sample(animation, tracks, rigClip?.ToSourceTime(time, clip.Length) ?? time);

                bounds = bounds.Merge(MeasureJoints(globals));

                WriteRow(texels, width, clip.FirstRow + frame, globals, binds, dummyRows);
            }
        }

        var bakedDummies = new Dictionary<uint, BakedDummy>();

        foreach (var dummy in dummies)
        {
            bakedDummies[dummy.Id] = new BakedDummy(dummy.Bind, dummy.Offset,
                binds[dummy.Bind].Pose.AffineInverse() * dummy.Offset, dummyRows[dummy.Bind]);
        }

        return new RigFrames(width, rowCount, texels, bakedClips, bakedDummies, restBounds, bounds);
    }

    internal static int CountFrames(float length)
    {
        return length > 0f ? Math.Max(1, Mathf.CeilToInt(length * AnimationRate.FramesPerSecond - FrameRounding)) + 1 : 1;
    }

    private static double ToTime(BakedClip clip, int frame)
    {
        return clip.FrameCount > 1 ? (double)clip.Length * frame / (clip.FrameCount - 1) : 0.0;
    }

    private static List<DummyBind> FindDummyBinds(RigSkeleton skeleton, IReadOnlyList<RigSkeleton.Bind> binds)
    {
        var dummies = new List<DummyBind>();

        foreach (var dummy in skeleton.Dummies)
        {
            var bind = FindBind(binds, dummy.Bone);

            if (bind < 0)
            {
                Log.Warning($"dummy {dummy.Id} is on bone {skeleton.Bones[dummy.Bone].Name}, which the skin does not " +
                            "bind, and is not baked");

                continue;
            }

            dummies.Add(new DummyBind(dummy.Id, bind, dummy.Offset));
        }

        return dummies;
    }

    private static int FindBind(IReadOnlyList<RigSkeleton.Bind> binds, int bone)
    {
        for (var bind = 0; bind < binds.Count; bind++)
        {
            if (binds[bind].Bone == bone)
            {
                return bind;
            }
        }

        return -1;
    }

    private static List<Track> ReadTracks(Animation animation, RigSkeleton skeleton)
    {
        var tracks = new List<Track>();

        for (var track = 0; track < animation.GetTrackCount(); track++)
        {
            var type = animation.TrackGetType(track);
            var path = animation.TrackGetPath(track);

            if (type is not (Animation.TrackType.Position3D or Animation.TrackType.Rotation3D
                    or Animation.TrackType.Scale3D)
                || !animation.TrackIsEnabled(track)
                || path.GetSubNameCount() == 0)
            {
                continue;
            }

            var bone = skeleton.FindBone(path.GetSubName(0).ToString());

            if (bone >= 0)
            {
                tracks.Add(new Track(track, type, bone));
            }
        }

        return tracks;
    }

    private static Aabb MeasureJoints(Transform3D[] globals)
    {
        var bounds = new Aabb(globals[0].Origin, Vector3.Zero);

        foreach (var global in globals)
        {
            bounds = bounds.Expand(global.Origin);
        }

        return bounds;
    }

    private static void WriteRow(Half[] data, int width, int row, Transform3D[] globals,
        IReadOnlyList<RigSkeleton.Bind> binds, Dictionary<int, Transform3D[]> dummyRows)
    {
        for (var bind = 0; bind < binds.Count; bind++)
        {
            var matrix = binds[bind].Bone < 0 ? Transform3D.Identity : globals[binds[bind].Bone] * binds[bind].Pose;

            Write(data, (row * width + bind * TexelsPerBind) * ChannelsPerTexel, matrix);

            if (dummyRows.TryGetValue(bind, out var rows))
            {
                rows[row] = matrix;
            }
        }
    }

    internal static void Write(Half[] data, int offset, Transform3D matrix)
    {
        var basis = matrix.Basis;
        var origin = matrix.Origin;

        data[offset] = (Half)basis.Row0.X;
        data[offset + 1] = (Half)basis.Row0.Y;
        data[offset + 2] = (Half)basis.Row0.Z;
        data[offset + 3] = (Half)origin.X;
        data[offset + 4] = (Half)basis.Row1.X;
        data[offset + 5] = (Half)basis.Row1.Y;
        data[offset + 6] = (Half)basis.Row1.Z;
        data[offset + 7] = (Half)origin.Y;
        data[offset + 8] = (Half)basis.Row2.X;
        data[offset + 9] = (Half)basis.Row2.Y;
        data[offset + 10] = (Half)basis.Row2.Z;
        data[offset + 11] = (Half)origin.Z;
    }

    private record DummyBind(uint Id, int Bind, Transform3D Offset);

    private record Track(int Index, Animation.TrackType Type, int Bone);

    private class Pose
    {
        private readonly IReadOnlyList<RigSkeleton.Bone> _bones;

        private readonly int[] _order;

        private readonly Vector3[] _positions;

        private readonly Quaternion[] _rotations;

        private readonly Vector3[] _scales;

        private readonly Transform3D[] _globals;

        public Pose(IReadOnlyList<RigSkeleton.Bone> bones)
        {
            _bones = bones;
            _order = OrderParentsFirst(bones);
            _positions = new Vector3[bones.Count];
            _rotations = new Quaternion[bones.Count];
            _scales = new Vector3[bones.Count];
            _globals = new Transform3D[bones.Count];
        }

        public Transform3D[] ComposeRest()
        {
            Reset();

            return Compose();
        }

        public Transform3D[] Sample(Animation animation, List<Track> tracks, double time)
        {
            Reset();

            foreach (var track in tracks)
            {
                switch (track.Type)
                {
                    case Animation.TrackType.Position3D:
                        _positions[track.Bone] = animation.PositionTrackInterpolate(track.Index, time);

                        break;
                    case Animation.TrackType.Rotation3D:
                        _rotations[track.Bone] = animation.RotationTrackInterpolate(track.Index, time);

                        break;
                    case Animation.TrackType.Scale3D:
                        _scales[track.Bone] = animation.ScaleTrackInterpolate(track.Index, time);

                        break;
                }
            }

            return Compose();
        }

        private static int[] OrderParentsFirst(IReadOnlyList<RigSkeleton.Bone> bones)
        {
            var order = new List<int>(bones.Count);
            var placed = new bool[bones.Count];

            while (order.Count < bones.Count)
            {
                var count = order.Count;

                for (var bone = 0; bone < bones.Count; bone++)
                {
                    if (!placed[bone] && (bones[bone].Parent < 0 || placed[bones[bone].Parent]))
                    {
                        placed[bone] = true;
                        order.Add(bone);
                    }
                }

                if (order.Count == count)
                {
                    throw new InvalidOperationException("the skeleton has a bone whose parents form a loop");
                }
            }

            return order.ToArray();
        }

        private void Reset()
        {
            for (var bone = 0; bone < _bones.Count; bone++)
            {
                _positions[bone] = _bones[bone].Position;
                _rotations[bone] = _bones[bone].Rotation;
                _scales[bone] = _bones[bone].Scale;
            }
        }

        private Transform3D[] Compose()
        {
            foreach (var bone in _order)
            {
                var local = new Transform3D(new Basis(_rotations[bone]) * Basis.FromScale(_scales[bone]),
                    _positions[bone]);
                var parent = _bones[bone].Parent;

                _globals[bone] = parent < 0 ? local : _globals[parent] * local;
            }

            return _globals;
        }
    }
}
