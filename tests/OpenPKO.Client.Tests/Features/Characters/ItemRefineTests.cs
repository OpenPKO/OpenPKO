using NUnit.Framework;
using OpenPKO.Client.Features.Characters;
using OpenPKO.Contracts.Tables.Items;

namespace OpenPKO.Client.Tests.Features.Characters;

public class ItemRefineTests
{
    private const int FieryGem = 1;

    private const int GlowingGem = 5;

    private const int SpiritGem = 8;

    private static readonly GemTable Gems = new GemTable([
        new GemEntry { Id = FieryGem, GlowClass = 1 },
        new GemEntry { Id = GlowingGem, GlowClass = 2 },
        new GemEntry { Id = SpiritGem, GlowClass = 4 },
    ]);

    private static int Forge(int sockets, params InsertedGem[] gems)
    {
        var forge = sockets * 1_000_000_000;
        var place = 1_000_000;

        foreach (var socketed in gems)
        {
            forge += ((socketed.GemId * 10) + socketed.Level) * place;
            place /= 1000;
        }

        return forge;
    }

    [Test]
    public void One_gem_gives_the_refine_type_of_its_glow_class_and_its_level()
    {
        var refine = ItemRefine.Read(Forge(1, new InsertedGem(FieryGem, 5)), Gems);

        Assert.That(refine, Is.EqualTo(new ItemRefine(1, 5)));
        Assert.That(refine!.EffectLevel, Is.EqualTo(1));
        Assert.That(refine.Alpha, Is.EqualTo(140f / 255f).Within(1e-6f));
    }

    [TestCase(FieryGem, GlowingGem, 0, 5)]
    [TestCase(GlowingGem, FieryGem, 0, 5)]
    [TestCase(FieryGem, SpiritGem, 0, 7)]
    [TestCase(GlowingGem, SpiritGem, 0, 9)]
    [TestCase(FieryGem, FieryGem, FieryGem, 1)]
    [TestCase(FieryGem, GlowingGem, SpiritGem, 12)]
    [TestCase(SpiritGem, SpiritGem, GlowingGem, 9)]
    public void Gems_of_more_glow_classes_give_the_refine_type_of_the_original_script(int first, int second,
        int third, int refineType)
    {
        var forge = third == 0
            ? Forge(3, new InsertedGem(first, 1), new InsertedGem(second, 1))
            : Forge(3, new InsertedGem(first, 1), new InsertedGem(second, 1), new InsertedGem(third, 1));

        Assert.That(ItemRefine.Read(forge, Gems)!.RefineType, Is.EqualTo(refineType));
    }

    [TestCase(1, 0, 80f)]
    [TestCase(4, 0, 125f)]
    [TestCase(9, 2, 200f)]
    [TestCase(12, 2, 241.25f)]
    [TestCase(13, 3, 255f)]
    [TestCase(27, 3, 255f)]
    public void The_total_level_gives_the_effect_level_and_the_alpha(int totalLevel, int effectLevel, float alpha)
    {
        var refine = new ItemRefine(1, totalLevel);

        Assert.That(refine.EffectLevel, Is.EqualTo(effectLevel));
        Assert.That(refine.Alpha, Is.EqualTo(alpha / 255f).Within(1e-6f));
    }

    [Test]
    public void Forge_gives_the_forge_parameter_of_the_sockets_and_the_gems()
    {
        var forge = ItemRefine.Forge(3, [new InsertedGem(FieryGem, 4), new InsertedGem(SpiritGem, 9)]);

        Assert.That(forge, Is.EqualTo(Forge(3, new InsertedGem(FieryGem, 4), new InsertedGem(SpiritGem, 9))));
    }

    [Test]
    public void A_forge_with_no_known_gem_gives_no_refine()
    {
        Assert.That(ItemRefine.Read(Forge(2), Gems), Is.Null);
        Assert.That(ItemRefine.Read(Forge(1, new InsertedGem(99, 4)), Gems), Is.Null);
    }

    [Test]
    public void The_levels_of_all_the_known_gems_add_up()
    {
        var forge = Forge(3, new InsertedGem(FieryGem, 4), new InsertedGem(99, 9), new InsertedGem(FieryGem, 3));

        Assert.That(ItemRefine.Read(forge, Gems), Is.EqualTo(new ItemRefine(1, 7)));
    }
}
