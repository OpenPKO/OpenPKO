using System;
using System.Security.Cryptography;
using System.Text;
using Godot;
using NUnit.Framework;
using OpenPKO.Client.Features.Maps.Views;
using OpenPKO.Content;
using OpenPKO.Contracts.Tables.World;

namespace OpenPKO.Client.Tests.Features.Maps.Views;

public class MapImagesTests
{
    private static readonly byte[] MapBytes = [1, 2, 3, 4];

    private static readonly MapEntry Garner = new MapEntry { Id = 1, Name = "garner", MapPath = "maps/garner.map" };

    private MemoryContentSource _source;

    [SetUp]
    public void SetUp()
    {
        _source = new MemoryContentSource();
        _source.Add(Garner.MapPath, MapBytes);
        _source.Add("maps/garner/detail_0_0.webp", [0]);
        _source.Add("maps/garner/detail_1_2.webp", [0]);
        _source.Add("maps/garner/overview.webp", [0]);
    }

    [Test]
    public void The_images_are_the_detail_parts_that_the_bake_wrote()
    {
        AddHash(Convert.ToHexStringLower(SHA256.HashData(MapBytes)));
        using var log = new CaptureLog();

        var images = MapImages.Open(_source, Garner, new Vector2I(512, 768));

        Assert.That(images.Parts, Is.EquivalentTo(new[] { new Vector2I(0, 0), new Vector2I(1, 2) }));
        Assert.That(images.PathOf(new Vector2I(1, 2)), Is.EqualTo("maps/garner/detail_1_2.webp"));
        Assert.That(images.HasOverview, Is.True);
        Assert.That(images.OverviewPath, Is.EqualTo("maps/garner/overview.webp"));
        Assert.That(log.Warnings, Is.Empty);
    }

    [Test]
    public void A_different_map_file_hash_logs_a_warning_and_the_images_still_show()
    {
        AddHash(Convert.ToHexStringLower(SHA256.HashData(new byte[] { 9 })));
        using var log = new CaptureLog();

        var images = MapImages.Open(_source, Garner, new Vector2I(512, 768));

        Assert.That(images.Parts, Has.Count.EqualTo(2));
        Assert.That(log.Warnings, Has.Count.EqualTo(1));
        Assert.That(log.Warnings[0], Does.Contain("garner").And.Contain("do not match its map file"));
    }

    [Test]
    public void A_map_with_no_images_has_no_parts_and_logs_a_warning()
    {
        var source = new MemoryContentSource();
        source.Add(Garner.MapPath, MapBytes);
        using var log = new CaptureLog();

        var images = MapImages.Open(source, Garner, new Vector2I(512, 768));

        Assert.That(images.Parts, Is.Empty);
        Assert.That(images.HasOverview, Is.False);
        Assert.That(log.Warnings, Has.Count.EqualTo(1));
    }

    private void AddHash(string hash)
    {
        _source.Add("maps/garner/map.sha256", Encoding.UTF8.GetBytes(hash));
    }
}
