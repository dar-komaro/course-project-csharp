#nullable enable

namespace GreenhouseSystem;

public class GreenhouseException : Exception
{
    public GreenhouseException(string message)
        : base(message)
    {
    }
}

public sealed class LowBatteryException : GreenhouseException
{
    public LowBatteryException(string message)
        : base(message)
    {
    }
}

public sealed class EmptyTankException : GreenhouseException
{
    public EmptyTankException(string message)
        : base(message)
    {
    }
}

public sealed class HarvestNotReadyException : GreenhouseException
{
    public HarvestNotReadyException(string message)
        : base(message)
    {
    }
}
