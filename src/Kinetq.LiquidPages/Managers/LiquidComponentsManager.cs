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

    public void RegisterTemplate(string key, LiquidComponent component)
    {
        if (!Components.TryGetValue(key, out var value))
        {
            _components.Value[key] = component;
        }
    }

    public LiquidComponent GetComponent(string key)
    {
        if (Components.TryGetValue(key, out var component))
        {
            return component;
        }

        component = new LiquidComponent();
        Components.Add(key, component);
        return component;
    }
}