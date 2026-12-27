using System.Collections.Concurrent;
using Fluid;
using Kinetq.LiquidPages.Interfaces;
using Kinetq.LiquidPages.Models;

namespace Kinetq.LiquidPages.Managers;

public class LiquidComponentsManager : ILiquidComponentsManager
{
    private readonly Lazy<IDictionary<string, LiquidComponent>> _components =
        new(() => new ConcurrentDictionary<string, LiquidComponent>());

    public IDictionary<string, LiquidComponent> Components => _components.Value;

    public void RegisterComponent(string key, LiquidComponent component)
    {
        _components.Value.TryAdd(key, component);
    }

    public LiquidComponent? GetComponent(string key)
    {
        _components.Value.TryGetValue(key, out var component);
        return component;
    }
}