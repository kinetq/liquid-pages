using FluentAssertions;
using Kinetq.LiquidPages.Interfaces;
using Kinetq.LiquidPages.Managers;
using Kinetq.LiquidPages.Models;
using Kinetq.LiquidPages.Pages;
using Microsoft.Extensions.DependencyInjection;
using Moq;

namespace Kinetq.LiquidPages.Tests;

public class LiquidStartupComponentTests
{
    // --- Test fixtures ---

    private class TestProps : ComponentProps
    {
        public string Title { get; set; } = string.Empty;
    }

    [LiquidComponent("test_component", "Components/Test.liquid")]
    private class TestComponent : LiquidComponentModel<TestProps>
    {
        public string Heading { get; set; } = string.Empty;

        public override Task OnRenderAsync(ComponentContext<TestProps> context)
        {
            Heading = context.Props.Title;
            return Task.CompletedTask;
        }
    }

    private class TestComponentNoAttribute : LiquidComponentModel
    {
        public override Task OnRenderAsync(ComponentContext context) => Task.CompletedTask;
    }

    // --- Helpers ---

    private static ILiquidStartup BuildStartup(
        IEnumerable<LiquidComponentModel> componentModels,
        Mock<ILiquidComponentsManager> componentManagerMock,
        Mock<ILiquidRegisteredTypesManager> registeredTypesMock)
    {
        return new ServiceCollection()
            .AddSingleton(Mock.Of<ILiquidRoutesManager>())
            .AddSingleton(Mock.Of<ILiquidFilterManager>())
            .AddSingleton(Mock.Of<ITemplateOptionsManager>())
            .AddSingleton<IEnumerable<ILiquidFilter>>(new List<ILiquidFilter>())
            .AddSingleton<IEnumerable<LiquidPageModel>>(new List<LiquidPageModel>())
            .AddSingleton(componentModels)
            .AddSingleton(registeredTypesMock.Object)
            .AddSingleton<IFluidParserManager, FluidParserManager>()
            .AddSingleton(componentManagerMock.Object)
            .AddScoped<ILiquidStartup, LiquidStartup>()
            .AddLogging()
            .BuildServiceProvider()
            .GetRequiredService<ILiquidStartup>();
    }

    // --- Registration tests ---

    [Fact]
    public void RegisterComponents_ShouldRegisterComponent_WhenAttributePresent()
    {
        var componentManagerMock = new Mock<ILiquidComponentsManager>();
        var registeredTypesMock  = new Mock<ILiquidRegisteredTypesManager>();
        var startup = BuildStartup([new TestComponent()], componentManagerMock, registeredTypesMock);

        startup.RegisterComponents();

        componentManagerMock.Verify(
            m => m.RegisterComponent(
                "test_component",
                It.Is<LiquidComponent>(c =>
                    c.ComponentName      == "test_component" &&
                    c.LiquidTemplatePath == "Components/Test.liquid" &&
                    c.ComponentModelType == typeof(TestComponent))),
            Times.Once);
    }

    [Fact]
    public void RegisterComponents_ShouldNotRegisterComponent_WhenAttributeMissing()
    {
        var componentManagerMock = new Mock<ILiquidComponentsManager>();
        var registeredTypesMock  = new Mock<ILiquidRegisteredTypesManager>();
        var startup = BuildStartup([new TestComponentNoAttribute()], componentManagerMock, registeredTypesMock);

        startup.RegisterComponents();

        componentManagerMock.Verify(
            m => m.RegisterComponent(It.IsAny<string>(), It.IsAny<LiquidComponent>()),
            Times.Never);
    }

    [Fact]
    public void RegisterComponents_ShouldRegisterComponentModelType_InRegisteredTypesManager()
    {
        var componentManagerMock = new Mock<ILiquidComponentsManager>();
        var registeredTypesMock  = new Mock<ILiquidRegisteredTypesManager>();
        var startup = BuildStartup([new TestComponent()], componentManagerMock, registeredTypesMock);

        startup.RegisterComponents();

        registeredTypesMock.Verify(m => m.RegisterType(typeof(TestComponent)), Times.Once);
    }

    // --- Options tests ---

    [Fact]
    public void RegisterComponents_WithOptions_ShouldSetDisableTemplateCache_OnRegisteredComponent()
    {
        var componentManagerMock = new Mock<ILiquidComponentsManager>();
        var registeredTypesMock  = new Mock<ILiquidRegisteredTypesManager>();
        var startup = BuildStartup([new TestComponent()], componentManagerMock, registeredTypesMock);

        startup.RegisterComponents(o => o.DisableTemplateCache());

        componentManagerMock.Verify(
            m => m.RegisterComponent(
                "test_component",
                It.Is<LiquidComponent>(c => c.DisableTemplateCache == true)),
            Times.Once);
    }

    [Fact]
    public void RegisterComponents_WithoutOptions_ShouldNotDisableTemplateCache_OnRegisteredComponent()
    {
        var componentManagerMock = new Mock<ILiquidComponentsManager>();
        var registeredTypesMock  = new Mock<ILiquidRegisteredTypesManager>();
        var startup = BuildStartup([new TestComponent()], componentManagerMock, registeredTypesMock);

        startup.RegisterComponents();

        componentManagerMock.Verify(
            m => m.RegisterComponent(
                "test_component",
                It.Is<LiquidComponent>(c => c.DisableTemplateCache == false)),
            Times.Once);
    }

    // --- OnRenderAsync integration ---

    [Fact]
    public async Task OnRenderAsync_ShouldPopulateComponentProperties_FromTypedContext()
    {
        var args    = new Dictionary<string, string> { ["Title"] = "Hello World" };
        var context = new ComponentContext<TestProps>(args);
        var component = new TestComponent();

        await component.OnRenderAsync(context);

        component.Heading.Should().Be("Hello World");
    }

    [Fact]
    public async Task OnRenderAsync_BaseBridge_ShouldDelegateToTypedOverload()
    {
        var args    = new Dictionary<string, string> { ["Title"] = "Bridged" };
        var baseCtx = new ComponentContext { Args = args };
        var component = new TestComponent();

        // Calling the non-generic base overload should still reach the typed one.
        await component.OnRenderAsync(baseCtx);

        component.Heading.Should().Be("Bridged");
    }
}
