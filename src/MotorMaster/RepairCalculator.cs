namespace MotorMaster;

public static class RepairCalculator
{
    public static decimal Calculate(decimal normHours, decimal hourlyRate, decimal partsCost = 0m)
    {
        if (normHours < 0 || hourlyRate < 0 || partsCost < 0)
            throw new ArgumentOutOfRangeException(nameof(normHours), "Значения не могут быть отрицательными.");
        return decimal.Round(normHours * hourlyRate + partsCost, 2, MidpointRounding.AwayFromZero);
    }

    public static string GetPriorityColorName(string priority) => priority switch
    {
        "Срочный" => "Красный",
        "Повышенный" => "Оранжевый",
        _ => "Зелёный"
    };
}
