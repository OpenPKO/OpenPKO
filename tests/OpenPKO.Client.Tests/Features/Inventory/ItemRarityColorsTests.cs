using NUnit.Framework;
using OpenPKO.Client.Features.Inventory;

namespace OpenPKO.Client.Tests.Features.Inventory;

public class ItemRarityColorsTests
{
    [TestCase(null, "data.rarity.white")]
    [TestCase(0, "data.rarity.grey")]
    [TestCase(1, "data.rarity.white")]
    [TestCase(2, "data.rarity.white")]
    [TestCase(3, "data.rarity.green")]
    [TestCase(4, "data.rarity.green")]
    [TestCase(5, "data.rarity.purple")]
    [TestCase(6, "data.rarity.purple")]
    [TestCase(7, "data.rarity.red-orange")]
    [TestCase(8, "data.rarity.red-orange")]
    [TestCase(9, "data.rarity.gold")]
    public void A_rarity_takes_the_color_of_its_group(int? rarity, string key)
    {
        Assert.That(ItemRarityColors.KeyOf(rarity).Name, Is.EqualTo(key));
    }
}
