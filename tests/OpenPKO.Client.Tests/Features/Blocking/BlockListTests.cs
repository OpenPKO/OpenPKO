using System.IO;
using NUnit.Framework;
using OpenPKO.Client.Features.Blocking;

namespace OpenPKO.Client.Tests.Features.Blocking;

public class BlockListTests
{
    private string _folderPath;

    private string _path;

    [SetUp]
    public void CreateTempPath()
    {
        _folderPath = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
        _path = Path.Combine(_folderPath, BlockList.FileName);
    }

    [TearDown]
    public void RemoveTempFolder()
    {
        if (Directory.Exists(_folderPath))
        {
            Directory.Delete(_folderPath, true);
        }
    }

    [Test]
    public void A_list_over_a_file_that_is_not_there_holds_no_names()
    {
        Assert.That(new BlockList(_path).Contains("Coral"), Is.False);
    }

    [Test]
    public void A_list_over_a_file_that_does_not_parse_holds_no_names()
    {
        Directory.CreateDirectory(_folderPath);
        File.WriteAllText(_path, "{ this is not json");

        Assert.That(new BlockList(_path).Contains("Coral"), Is.False);
    }

    [Test]
    public void A_blocked_name_is_in_the_list_the_next_time_the_file_is_read()
    {
        var blockList = new BlockList(_path);

        blockList.Block("Coral");
        blockList.Block("Marlin");

        var read = new BlockList(_path);

        Assert.That(blockList.Contains("Coral"), Is.True);
        Assert.That(read.Contains("Coral"), Is.True);
        Assert.That(read.Contains("Marlin"), Is.True);
        Assert.That(read.Contains("Barracuda"), Is.False);
    }

    [Test]
    public void An_unblocked_name_is_not_in_the_list_the_next_time_the_file_is_read()
    {
        var blockList = new BlockList(_path);

        blockList.Block("Coral");
        blockList.Block("Marlin");
        blockList.Unblock("Coral");

        var read = new BlockList(_path);

        Assert.That(blockList.Contains("Coral"), Is.False);
        Assert.That(read.Contains("Coral"), Is.False);
        Assert.That(read.Contains("Marlin"), Is.True);
    }

    [TestCase("coral")]
    [TestCase("CORAL")]
    [TestCase("Coral ")]
    [TestCase("Cora")]
    public void The_compare_is_exact(string otherName)
    {
        var blockList = new BlockList(_path);

        blockList.Block("Coral");

        Assert.That(blockList.Contains(otherName), Is.False);
    }
}
