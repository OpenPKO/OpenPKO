using System;
using NUnit.Framework;
using OpenPKO.Client.Cli.Core;

namespace OpenPKO.Client.Cli.Tests.Core;

public class StepRegistryTests
{
    [Test]
    public void A_quoted_argument_keeps_its_spaces()
    {
        var registry = new StepRegistry();
        registry.Add<NameStep>();

        var step = (NameStep)registry.Parse("name \"Iron Ore\" 10");

        Assert.That(step.Name, Is.EqualTo("Iron Ore"));
        Assert.That(step.Extra, Is.EqualTo("10"));
    }

    [Test]
    public void An_unquoted_argument_ends_at_a_space()
    {
        var registry = new StepRegistry();
        registry.Add<NameStep>();

        var step = (NameStep)registry.Parse("name Fir 10");

        Assert.That(step.Name, Is.EqualTo("Fir"));
        Assert.That(step.Extra, Is.EqualTo("10"));
    }

    [Test]
    public void A_rest_argument_keeps_its_quotes()
    {
        var registry = new StepRegistry();
        registry.Add<RestStep>();

        var step = (RestStep)registry.Parse("rest first \"a b\" c");

        Assert.That(step.First, Is.EqualTo("first"));
        Assert.That(step.Rest, Is.EqualTo("\"a b\" c"));
    }

    [Test]
    public void A_quote_with_no_end_fails()
    {
        var registry = new StepRegistry();
        registry.Add<NameStep>();

        Assert.Throws<StepFailedException>(() => registry.Parse("name \"Iron Ore 10"));
    }

    private class NameStep(string name, string extra) : IParsableStep<NameStep>
    {
        public static string Usage => "name <name> <extra>";

        public static string Description => "test step";

        public string Name => name;

        public string Extra => extra;

        public static NameStep Parse(StepArguments arguments)
        {
            return new NameStep(arguments.ReadText(0), arguments.ReadText(1));
        }

        public StepResult Run(ScenarioSession session)
        {
            throw new NotSupportedException();
        }
    }

    private class RestStep(string first, string rest) : IParsableStep<RestStep>
    {
        public static string Usage => "rest <first> <text...>";

        public static string Description => "test step";

        public string First => first;

        public string Rest => rest;

        public static RestStep Parse(StepArguments arguments)
        {
            return new RestStep(arguments.ReadText(0), arguments.ReadText(1));
        }

        public StepResult Run(ScenarioSession session)
        {
            throw new NotSupportedException();
        }
    }
}
