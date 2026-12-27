namespace Kinetq.LiquidPages.Exceptions;

public class ComponentPropsException : Exception
{
    public ComponentPropsException(string message) : base(message)
    {
    }

    public ComponentPropsException(string message, Exception innerException) : base(message, innerException)
    {
    }
}
