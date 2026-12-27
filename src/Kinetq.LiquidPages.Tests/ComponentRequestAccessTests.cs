using FluentAssertions;
using Kinetq.LiquidPages.Interfaces;
using Kinetq.LiquidPages.Models;
using Kinetq.LiquidPages.Pages;
using Moq;

namespace Kinetq.LiquidPages.Tests;

public class ComponentRequestAccessTests
{
    // --- Fixtures ---

    private class RequestAwareProps : ComponentProps { }

    [LiquidComponent("request_aware", "Components/RequestAware.liquid")]
    private class RequestAwareComponent : LiquidComponentModel<RequestAwareProps>
    {
        public bool   HasRequest { get; set; }
        public string Route      { get; set; } = string.Empty;
        public string? SortParam { get; set; }
        public string? CustomHeader { get; set; }

        public override Task OnRenderAsync(ComponentContext<RequestAwareProps> context)
        {
            HasRequest   = context.Request != null;
            Route        = context.Request?.Route ?? string.Empty;
            SortParam    = context.Request?.QueryParams?["sort"];
            CustomHeader = context.Request?.Headers?["x-custom"];
            return Task.CompletedTask;
        }
    }

    // --- Helper: build a LiquidRequestModel with optional mocked query params / headers ---

    private static LiquidRequestModel BuildRequest(
        string route = "/",
        string? sortParam = null,
        string? customHeader = null)
    {
        Mock<IReadOnlyQueryDictionary>? queryMock = null;
        if (sortParam != null)
        {
            queryMock = new Mock<IReadOnlyQueryDictionary>();
            queryMock.Setup(q => q["sort"]).Returns(sortParam);
        }

        Mock<IReadOnlyHeaderDictionary>? headerMock = null;
        if (customHeader != null)
        {
            headerMock = new Mock<IReadOnlyHeaderDictionary>();
            headerMock.Setup(h => h["x-custom"]).Returns(customHeader);
        }

        return new LiquidRequestModel
        {
            Route       = route,
            QueryParams = queryMock?.Object,
            Headers     = headerMock?.Object
        };
    }

    // --- Request presence ---

    [Fact]
    public async Task OnRenderAsync_ShouldExposeRequest_WhenRequestIsSet()
    {
        var ctx = new ComponentContext<RequestAwareProps>(new Dictionary<string, string>())
        {
            Request = BuildRequest("/about")
        };
        var component = new RequestAwareComponent();

        await component.OnRenderAsync(ctx);

        component.HasRequest.Should().BeTrue();
        component.Route.Should().Be("/about");
    }

    [Fact]
    public async Task OnRenderAsync_ShouldHandleNullRequest_Gracefully()
    {
        var ctx = new ComponentContext<RequestAwareProps>(new Dictionary<string, string>())
        {
            Request = null
        };
        var component = new RequestAwareComponent();

        var act = () => component.OnRenderAsync(ctx);

        await act.Should().NotThrowAsync();
        component.HasRequest.Should().BeFalse();
        component.Route.Should().Be(string.Empty);
    }

    // --- Query params ---

    [Fact]
    public async Task OnRenderAsync_ShouldReadQueryParam_WhenPresent()
    {
        var ctx = new ComponentContext<RequestAwareProps>(new Dictionary<string, string>())
        {
            Request = BuildRequest(sortParam: "rps")
        };
        var component = new RequestAwareComponent();

        await component.OnRenderAsync(ctx);

        component.SortParam.Should().Be("rps");
    }

    [Fact]
    public async Task OnRenderAsync_ShouldReturnNullQueryParam_WhenAbsent()
    {
        var ctx = new ComponentContext<RequestAwareProps>(new Dictionary<string, string>())
        {
            Request = BuildRequest()   // no sort param
        };
        var component = new RequestAwareComponent();

        await component.OnRenderAsync(ctx);

        component.SortParam.Should().BeNull();
    }

    [Fact]
    public async Task OnRenderAsync_ShouldReturnNullQueryParam_WhenQueryParamsIsNull()
    {
        var ctx = new ComponentContext<RequestAwareProps>(new Dictionary<string, string>())
        {
            Request = new LiquidRequestModel { Route = "/", QueryParams = null }
        };
        var component = new RequestAwareComponent();

        await component.OnRenderAsync(ctx);

        component.SortParam.Should().BeNull();
    }

    // --- Headers ---

    [Fact]
    public async Task OnRenderAsync_ShouldReadHeader_WhenPresent()
    {
        var ctx = new ComponentContext<RequestAwareProps>(new Dictionary<string, string>())
        {
            Request = BuildRequest(customHeader: "my-value")
        };
        var component = new RequestAwareComponent();

        await component.OnRenderAsync(ctx);

        component.CustomHeader.Should().Be("my-value");
    }

    // --- Route ---

    [Theory]
    [InlineData("/")]
    [InlineData("/products")]
    [InlineData("/api/items/42")]
    public async Task OnRenderAsync_ShouldExposeCorrectRoute(string route)
    {
        var ctx = new ComponentContext<RequestAwareProps>(new Dictionary<string, string>())
        {
            Request = BuildRequest(route)
        };
        var component = new RequestAwareComponent();

        await component.OnRenderAsync(ctx);

        component.Route.Should().Be(route);
    }

    // --- Base context bridge ---

    [Fact]
    public async Task OnRenderAsync_BaseBridge_ShouldPreserveRequest()
    {
        var request = BuildRequest("/contact");
        var baseCtx = new ComponentContext { Request = request };
        var component = new RequestAwareComponent();

        // Calling the non-generic base overload should still forward Request.
        await component.OnRenderAsync(baseCtx);

        component.HasRequest.Should().BeTrue();
        component.Route.Should().Be("/contact");
    }
}
