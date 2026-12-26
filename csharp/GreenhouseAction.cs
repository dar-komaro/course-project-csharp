namespace Greenhouse
{
    // Иерархия record-типов как аналог std::variant<WateringCmd, LightingCmd, AlertNotice>
    public abstract record GreenhouseAction;
    public record WateringCmd(string Zone, double Liters) : GreenhouseAction;
    public record LightingCmd(int PowerPercent) : GreenhouseAction;
    public record AlertNotice(string Message) : GreenhouseAction;
}
