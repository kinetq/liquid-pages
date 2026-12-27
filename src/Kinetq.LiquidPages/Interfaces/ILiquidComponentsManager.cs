using Kinetq.LiquidPages.Models;

namespace Kinetq.LiquidPages.Interfaces;

public interface ILiquidComponentsManager
{
    IDictionary<string, LiquidComponent> Components { get; }
    void RegisterTemplate(string key, LiquidComponent component);
    LiquidComponent GetComponent(string key);
}