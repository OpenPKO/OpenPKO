using System.IO;
using System.Linq;
using System.Numerics;
using NUnit.Framework;
using OpenPKO.Conversion.Gltf;
using OpenPKO.Conversion.Models.Gltf;
using OpenPKO.Legacy.MindPower.Animation;
using OpenPKO.Legacy.MindPower.Geometry;

namespace OpenPKO.Conversion.Tests
{
    public class SceneTreeTests
    {
        private const uint RootHandle = 0;
        private const uint ControllerHandle = 10;
        private const uint SkinnedHandle = 11;
        private const uint RigidHandle = 12;
        private const uint DummyHandle = 13;
        private const uint CarriedHandle = 14;

        private static BoneAnimation MakeSkeleton()
        {
            return new BoneAnimation
            {
                FrameCount = 3,
                KeyType = BoneKeyType.Mat43,
                Bones = [new Bone { Name = "root", Id = 0, ParentId = -1, InvBindMatrix = Matrix4x4.Identity }],
                Dummies = [],
                Tracks =
                [
                    new MatrixBoneTrack
                    {
                        Frames =
                        [
                            Matrix4x4.Identity,
                            Matrix4x4.CreateTranslation(0f, 0f, 1f),
                            Matrix4x4.CreateTranslation(0f, 0f, 2f)
                        ],
                    }
                ],
            };
        }

        private static GeometryObject MakeSkinnedObject(uint id)
        {
            var obj = Fixtures.MakeObject(id, uint.MaxValue);

            obj.Mesh.SkinBlends =
            [
                new SkinBlend { BoneIndex = 0, Weight0 = 1f },
                new SkinBlend { BoneIndex = 0, Weight0 = 1f },
                new SkinBlend { BoneIndex = 0, Weight0 = 1f }
            ];
            obj.Mesh.BoneIndices = [0];

            return obj;
        }

        private static SceneNode Node(uint handle, uint parentHandle, uint id, SceneNodeType type, object data)
        {
            return new SceneNode
            {
                Handle = handle, ParentHandle = parentHandle, Id = id, Type = type, Name = string.Empty,
                LinkParentId = uint.MaxValue, LinkId = uint.MaxValue, Data = data,
            };
        }

        private static SceneTree MakeTree()
        {
            return new SceneTree
            {
                Version = 0x1005,
                Nodes =
                [
                    Node(RootHandle, SceneNode.NoHandle, uint.MaxValue, SceneNodeType.Dummy,
                        new SceneDummy { Id = uint.MaxValue, Local = Matrix4x4.Identity }),
                    Node(ControllerHandle, RootHandle, 1, SceneNodeType.BoneCtrl, MakeSkeleton()),
                    Node(SkinnedHandle, ControllerHandle, 1, SceneNodeType.Primitive, MakeSkinnedObject(1)),
                    Node(RigidHandle, RootHandle, 5, SceneNodeType.Primitive, Fixtures.MakeObject(5, uint.MaxValue)),
                    Node(CarriedHandle, DummyHandle, 6, SceneNodeType.Primitive, Fixtures.MakeObject(6, uint.MaxValue)),
                    Node(DummyHandle, RootHandle, 99, SceneNodeType.Dummy, new SceneDummy
                    {
                        Id = 99,
                        Local = Matrix4x4.CreateTranslation(1f, 2f, 3f),
                        Animation = new MatrixAnimation
                        {
                            Frames = [Matrix4x4.CreateTranslation(1f, 2f, 3f), Matrix4x4.CreateTranslation(2f, 2f, 3f)],
                        },
                    })
                ],
            };
        }

        [Test]
        public void A_primitive_under_a_bone_controller_binds_to_the_skeleton_of_the_controller()
        {
            var doc = GltfExport.SceneTree("tree", MakeTree()).Document;
            var mesh = doc.Nodes.Single(node => node.Name == "geom_1");
            var container = doc.Nodes.FindIndex(node => node.Name == "geom_1_skeleton");

            Assert.That(mesh.Skin, Is.EqualTo(0));
            Assert.That(doc.Scenes[0].Nodes, Does.Contain(container));
            Assert.That(doc.Nodes[doc.Nodes[container].Children.Single()].Name, Is.EqualTo("root"));
        }

        [Test]
        public void A_bone_controller_plays_its_whole_timeline_as_a_clip_named_after_its_primitive()
        {
            var file = GltfExport.SceneTree("tree", MakeTree());
            var data = new GltfData(file);
            var clip = file.Document.Animations.Single(animation => animation.Name == "geom_1");

            Assert.That(data.ReadFloats(clip.Samplers[0].Input), Is.EqualTo(new[] { 0f, 1f / 30f, 2f / 30f }));
        }

        [Test]
        public void A_primitive_under_a_dummy_is_a_child_of_the_dummy_node()
        {
            var doc = GltfExport.SceneTree("tree", MakeTree()).Document;
            var dummy = doc.Nodes.FindIndex(node => node.Name == "dummy_99");
            var carried = doc.Nodes.FindIndex(node => node.Name == "geom_6");

            Assert.That(doc.Scenes[0].Nodes, Does.Contain(dummy));
            Assert.That(doc.Nodes[dummy].Children, Is.EqualTo(new[] { carried }));
            Assert.That(doc.Scenes[0].Nodes, Does.Not.Contain(carried));
        }

        [Test]
        public void A_dummy_with_matrix_frames_rests_at_its_local_matrix_and_plays_them_as_a_clip()
        {
            var file = GltfExport.SceneTree("tree", MakeTree());
            var data = new GltfData(file);
            var dummy = file.Document.Nodes.FindIndex(node => node.Name == "dummy_99");
            var clip = file.Document.Animations.Single(animation => animation.Name == "dummy_99");
            var translation = clip.Channels.Single(channel => channel.Target.Path == "translation");

            Assert.That(file.Document.Nodes[dummy].Translation, Is.EqualTo(new[] { 1f, 3f, 2f }));
            Assert.That(translation.Target.Node, Is.EqualTo(dummy));
            Assert.That(data.ReadFloats(clip.Samplers[translation.Sampler].Output),
                Is.EqualTo(new[] { 1f, 3f, 2f, 2f, 3f, 2f }));
        }

        [Test]
        public void The_root_dummy_adds_no_node_and_its_primitives_are_roots()
        {
            var doc = GltfExport.SceneTree("tree", MakeTree()).Document;
            var rigid = doc.Nodes.FindIndex(node => node.Name == "geom_5");

            Assert.That(doc.Scenes[0].Nodes, Does.Contain(rigid));
            Assert.That(doc.Nodes.Select(node => node.Name), Does.Not.Contain("dummy_4294967295"));
        }

        [Test]
        public void The_creation_scene_binds_each_character_to_its_own_skeleton()
        {
            using var stream = File.OpenRead(Fixtures.Path("lxo/login03.lxo"));
            var doc = GltfExport.SceneTree("login03", LxoFile.Read(stream).Tree).Document;
            var skinnedNames = doc.Nodes.Where(node => node.Skin != null).Select(node => node.Name);

            Assert.That(skinnedNames, Is.SupersetOf(new[] { "geom_0", "geom_1", "geom_2", "geom_3", "geom_4" }));
            Assert.That(doc.Skins, Has.Count.EqualTo(doc.Nodes.Count(node => node.Skin != null)));
            Assert.That(doc.Animations.Select(animation => animation.Name), Is.SupersetOf(new[]
            {
                "geom_0", "geom_1", "geom_2", "geom_3", "geom_4", "dummy_99",
            }));
        }
    }
}
