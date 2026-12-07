using System.Globalization;

namespace Backend.Services;

/// <summary>
/// Late-return and fuel fees (council review 2026-12-05, C7 / D4; rates decided by the team 2026-12-06,
/// not by the supervisor):
/// <list type="bullet">
/// <item>Late: charged from the first started hour after the planned return (Booking.EndDate). Each hour = 10% of
/// the agreed day price of the car type; every full 24 h costs at most one day's price, and the hours of the
/// last incomplete day are also capped at one day's price.</item>
/// <item>Fuel (self-drive only): 30.000 đ for each started 10% of tank short compared with the handover.</item>
/// </list>
/// Change <see cref="LateHourlyRate"/> or <see cref="FuelFeePerTenPercent"/> to apply another policy; the mechanics stay.
/// </summary>
public static class ReturnFeePolicy
{
    public const decimal LateHourlyRate = 0.10m;
    public const decimal FuelFeePerTenPercent = 30_000m;

    private static readonly CultureInfo Vi = CultureInfo.GetCultureInfo("vi-VN");

    public sealed record LateFee(int Hours, decimal PerHour, decimal Amount, string Description);

    public sealed record FuelFee(decimal DropPercent, int Steps, decimal Amount, string Description);

    public static decimal PerHour(decimal pricePerDay) => decimal.Round(pricePerDay * LateHourlyRate, 0);

    /// <summary>Both times in Vietnam wall-clock (Booking.EndDate is stored that way). Null when on time.</summary>
    public static LateFee? CalculateLate(DateTime plannedEnd, DateTime returnedAt, decimal? pricePerDay)
    {
        if (pricePerDay is not > 0 || returnedAt <= plannedEnd)
            return null;

        var hours = (int)Math.Ceiling((returnedAt - plannedEnd).TotalHours);
        var day = pricePerDay.Value;
        var perHour = PerHour(day);
        var fullDays = hours / 24;
        var restHours = hours % 24;
        var amount = fullDays * day + Math.Min(restHours * perHour, day);

        var description = fullDays == 0 && restHours * perHour < day
            ? $"Phí trả trễ {hours} giờ × {Money(perHour)}/giờ"
            : $"Phí trả trễ {hours} giờ ({Explain(fullDays, restHours, perHour, day)})";
        return new LateFee(hours, perHour, amount, description);
    }

    /// <summary>Fuel drop in % of tank (handover − return). Null when nothing is short.</summary>
    public static FuelFee? CalculateFuel(decimal? dropPercent)
    {
        if (dropPercent is not > 0)
            return null;
        var steps = (int)Math.Ceiling(dropPercent.Value / 10m);
        var amount = steps * FuelFeePerTenPercent;
        return new FuelFee(dropPercent.Value, steps, amount,
            $"Phí nhiên liệu: thiếu {dropPercent.Value:0.#}% → {steps} × {Money(FuelFeePerTenPercent)}");
    }

    /// <summary>Contract wording with the real amount of this booking's car type.</summary>
    public static string LateContractTerm(decimal? pricePerDay)
        => pricePerDay is > 0
            ? $"Trả xe trễ so với giờ trả trong đơn: tính phí từ giờ trễ đầu tiên (giờ lẻ tính tròn lên 1 giờ), mỗi giờ bằng 10% giá thuê ngày của loại xe, tức {Money(PerHour(pricePerDay.Value), "đồng")}/giờ; mỗi 24 giờ trễ tính tối đa 1 ngày thuê ({Money(pricePerDay.Value, "đồng")})."
            : "Trả xe trễ so với giờ trả trong đơn: tính phí từ giờ trễ đầu tiên (giờ lẻ tính tròn lên 1 giờ), mỗi giờ bằng 10% giá thuê ngày của loại xe; mỗi 24 giờ trễ tính tối đa 1 ngày thuê.";

    public static string FuelContractTerm()
        => $"Xe tự lái trả thiếu nhiên liệu so với lúc nhận: {Money(FuelFeePerTenPercent, "đồng")} cho mỗi 10% bình thiếu (phần lẻ tính tròn lên 10%).";

    private static string Explain(int fullDays, int restHours, decimal perHour, decimal day)
    {
        var parts = new List<string>();
        if (fullDays > 0)
            parts.Add($"{fullDays} ngày × {Money(day)}");
        if (restHours > 0)
            parts.Add(restHours * perHour >= day
                ? $"{restHours} giờ, tối đa 1 ngày {Money(day)}"
                : $"{restHours} giờ × {Money(perHour)}");
        return string.Join(" + ", parts);
    }

    private static string Money(decimal amount, string unit = "đ")
        => unit == "đ" ? $"{amount.ToString("N0", Vi)}đ" : $"{amount.ToString("N0", Vi)} {unit}";
}
