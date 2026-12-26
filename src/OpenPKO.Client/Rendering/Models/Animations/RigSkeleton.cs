using System.Collections.Generic;
using Godot;
using OpenPKO.Contracts.Assets.Models;
using OpenPKO.Logging;

namespace OpenPKO.Client.Rendering.Models.Animations;

public record RigSkeleton(IReadOnlyList<RigSkeleton.Bone> Bones, IReadOnlyList<RigSkeleton.Dummy> Dummies,
    Transform3D Transform)
{
    private const string SkeletonName = "Skeleton3D";

    private const string DummyPattern = "dummy_*";

    public static RigSkeleton? Read(Node3D rig)
    {
        if (rig.GetNodeOrNull<Skeleton3D>(SkeletonName) is not { } skeleton || skeleton.GetBoneCount() == 0)
        {
            Log.Error($"the rig {rig.Name} has no {SkeletonName} with bones under its root");

            return null;
        }

        return new RigSkeleton(ReadBones(skeleton), ReadDummies(rig, skeleton), MeasureRelative(skeleton, rig));
    }

    public IReadOnlyList<Bind> ReadBinds(Skin skin)
    {
        var binds = new List<Bind>();

        for (var bind = 0; bind < skin.GetBindCount(); bind++)
        {
            var name = skin.GetBindName(bind).ToString();
            var bone = string.IsNullOrEmpty(name) ? skin.GetBindBone(bind) : FindBone(name);

            if (bone < 0)
            {
                Log.Warning($"the bind {bind} ({name}) of a skin has no bone in the skeleton and stays in its rest");
            }

            binds.Add(new Bind(bone, skin.GetBindPose(bind)));
        }

        return binds;
    }

    public int FindBone(string name)
    {
        for (var bone = 0; bone < Bones.Count; bone++)
        {
            if (Bones[bone].Name == name)
            {
                return bone;
            }
        }

        return -1;
    }

    private static Bone[] ReadBones(Skeleton3D skeleton)
    {
        var bones = new Bone[skeleton.GetBoneCount()];

        for (var bone = 0; bone < bones.Length; bone++)
        {
            var rest = skeleton.GetBoneRest(bone);

            bones[bone] = new Bone(skeleton.GetBoneName(bone), skeleton.GetBoneParent(bone), rest.Origin,
                rest.Basis.GetRotationQuaternion(), rest.Basis.Scale);
        }

        return bones;
    }

    private static List<Dummy> ReadDummies(Node3D rig, Skeleton3D skeleton)
    {
        var dummies = new List<Dummy>();

        foreach (var node in rig.FindChildren(DummyPattern, owned: false))
        {
            if (!Naming.TryParseDummy(node.Name, out var id))
            {
                continue;
            }

            var offset = Transform3D.Identity;
            var current = node;

            while (current is Node3D placed and not BoneAttachment3D)
            {
                offset = placed.Transform * offset;
                current = current.GetParent();
            }

            var bone = current is BoneAttachment3D attachment ? skeleton.FindBone(attachment.BoneName) : -1;

            if (bone < 0)
            {
                Log.Warning($"{node.Name} of the rig {rig.Name} is not on a bone and is not baked");

                continue;
            }

            dummies.Add(new Dummy(id, bone, offset));
        }

        return dummies;
    }

    private static Transform3D MeasureRelative(Node3D node, Node ancestor)
    {
        var relative = Transform3D.Identity;

        for (var current = node; current != null && current != ancestor; current = current.GetParentOrNull<Node3D>())
        {
            relative = current.Transform * relative;
        }

        return relative;
    }

    public record Bone(string Name, int Parent, Vector3 Position, Quaternion Rotation, Vector3 Scale);

    public record Dummy(uint Id, int Bone, Transform3D Offset);

    public record Bind(int Bone, Transform3D Pose);
}
