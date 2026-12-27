using FluentAssertions;
using Kinetq.LiquidPages.Exceptions;
using Kinetq.LiquidPages.Models;

namespace Kinetq.LiquidPages.Tests;

public class ComponentContextTests
{
    private class TestProps : ComponentProps
    {
        public string Name         { get; set; } = string.Empty;
        public int    Count        { get; set; }
        public bool   Enabled      { get; set; }
        public decimal Price       { get; set; }
        public int?   OptionalCount { get; set; }
        // multi-word property to test snake_case binding
        public string SectionLabel { get; set; } = string.Empty;
        public int    MaxItemCount { get; set; }
    }

    // --- string binding ---

    [Fact]
    public void Props_ShouldBindStringProperty()
    {
        var ctx = new ComponentContext<TestProps>(new Dictionary<string, string> { ["Name"] = "LiquidPages" });
        ctx.Props.Name.Should().Be("LiquidPages");
    }

    // --- numeric binding ---

    [Fact]
    public void Props_ShouldBindIntProperty()
    {
        var ctx = new ComponentContext<TestProps>(new Dictionary<string, string> { ["Count"] = "42" });
        ctx.Props.Count.Should().Be(42);
    }

    [Fact]
    public void Props_ShouldBindDecimalProperty()
    {
        var ctx = new ComponentContext<TestProps>(new Dictionary<string, string> { ["Price"] = "19.99" });
        ctx.Props.Price.Should().Be(19.99m);
    }

    // --- bool binding ---

    [Fact]
    public void Props_ShouldBindBoolProperty()
    {
        var ctx = new ComponentContext<TestProps>(new Dictionary<string, string> { ["Enabled"] = "true" });
        ctx.Props.Enabled.Should().BeTrue();
    }

    // --- case-insensitive key matching ---

    [Fact]
    public void Props_ShouldMatchKeysCaseInsensitively()
    {
        var ctx = new ComponentContext<TestProps>(new Dictionary<string, string> { ["name"] = "CaseTest" });
        ctx.Props.Name.Should().Be("CaseTest");
    }

    [Fact]
    public void Props_ShouldMatchMixedCaseKeys()
    {
        var ctx = new ComponentContext<TestProps>(new Dictionary<string, string> { ["NAME"] = "Upper" });
        ctx.Props.Name.Should().Be("Upper");
    }

    // --- nullable handling ---

    [Fact]
    public void Props_ShouldBindNullableProperty_WhenValueProvided()
    {
        var ctx = new ComponentContext<TestProps>(new Dictionary<string, string> { ["OptionalCount"] = "7" });
        ctx.Props.OptionalCount.Should().Be(7);
    }

    [Fact]
    public void Props_ShouldLeaveNullablePropertyNull_WhenKeyAbsent()
    {
        var ctx = new ComponentContext<TestProps>(new Dictionary<string, string>());
        ctx.Props.OptionalCount.Should().BeNull();
    }

    // --- defaults and unknown keys ---

    [Fact]
    public void Props_ShouldLeaveDefaultValues_WhenArgsIsEmpty()
    {
        var ctx = new ComponentContext<TestProps>(new Dictionary<string, string>());
        ctx.Props.Name.Should().Be(string.Empty);
        ctx.Props.Count.Should().Be(0);
        ctx.Props.Enabled.Should().BeFalse();
    }

    [Fact]
    public void Props_ShouldIgnoreUnknownArgs()
    {
        var args = new Dictionary<string, string>
        {
            ["Name"] = "test",
            ["UnknownProp"] = "ignored"
        };
        var act = () => new ComponentContext<TestProps>(args).Props;
        act.Should().NotThrow();
    }

    [Fact]
    public void Props_ShouldBindMultipleProperties_InOneContext()
    {
        var args = new Dictionary<string, string>
        {
            ["Name"]    = "Multi",
            ["Count"]   = "5",
            ["Enabled"] = "true"
        };
        var ctx = new ComponentContext<TestProps>(args);
        ctx.Props.Name.Should().Be("Multi");
        ctx.Props.Count.Should().Be(5);
        ctx.Props.Enabled.Should().BeTrue();
    }

    // --- type-conversion error ---

    [Fact]
    public void Props_ShouldThrow_ComponentPropsException_WhenCastFails()
    {
        var ctx = new ComponentContext<TestProps>(new Dictionary<string, string> { ["Count"] = "not-a-number" });
        var act = () => ctx.Props;
        act.Should().Throw<ComponentPropsException>()
           .WithMessage("*Count*not-a-number*Int32*");
    }

    // --- base context access ---

    [Fact]
    public void Args_ShouldBeAccessible_OnBaseContext()
    {
        var args = new Dictionary<string, string> { ["Name"] = "LiquidPages" };
        ComponentContext ctx = new ComponentContext<TestProps>(args);
        ctx.Args.Should().ContainKey("Name");
        ctx.Args["Name"].Should().Be("LiquidPages");
    }

    // --- Props are lazily evaluated ---

    [Fact]
    public void Props_ShouldBeLazy_AndNotThrowOnConstruction_WithInvalidCast()
    {
        // Constructing the context should NOT throw even though the cast will fail.
        var args = new Dictionary<string, string> { ["Count"] = "bad" };
        var act = () => new ComponentContext<TestProps>(args);
        act.Should().NotThrow();
    }

    // --- snake_case key matching ---

    [Fact]
    public void Props_ShouldBindProperty_WhenKeyIsSnakeCase()
    {
        var ctx = new ComponentContext<TestProps>(new Dictionary<string, string> { ["section_label"] = "My Section" });
        ctx.Props.SectionLabel.Should().Be("My Section");
    }

    [Fact]
    public void Props_ShouldBindIntProperty_WhenKeyIsSnakeCase()
    {
        var ctx = new ComponentContext<TestProps>(new Dictionary<string, string> { ["max_item_count"] = "10" });
        ctx.Props.MaxItemCount.Should().Be(10);
    }

    [Fact]
    public void Props_ShouldPreferExactKeyOverSnakeCaseKey_WhenBothPresent()
    {
        // When the template passes both, the case-insensitive exact match wins.
        var args = new Dictionary<string, string>
        {
            ["SectionLabel"]  = "Exact",
            ["section_label"] = "Snake"
        };
        var ctx = new ComponentContext<TestProps>(args);
        ctx.Props.SectionLabel.Should().Be("Exact");
    }

    [Fact]
    public void Props_SnakeCaseKey_ShouldThrow_ComponentPropsException_WhenCastFails()
    {
        var ctx = new ComponentContext<TestProps>(new Dictionary<string, string> { ["max_item_count"] = "not-a-number" });
        var act = () => ctx.Props;
        act.Should().Throw<ComponentPropsException>()
           .WithMessage("*MaxItemCount*not-a-number*Int32*");
    }

    // --- ToSnakeCase helper ---

    [Theory]
    [InlineData("SectionLabel",  "section_label")]
    [InlineData("MaxItemCount",  "max_item_count")]
    [InlineData("Title",         "title")]
    [InlineData("MyProp",        "my_prop")]
    [InlineData("HTMLParser",    "h_t_m_l_parser")]   // consecutive caps each get underscore
    public void ToSnakeCase_ShouldConvertCorrectly(string input, string expected)
    {
        ComponentContext<TestProps>.ToSnakeCase(input).Should().Be(expected);
    }
}
