using Backend.Constants;
using Backend.Data;
using Backend.DTOs.Dispatch;
using Backend.Entities;
using Backend.Validation;
using Microsoft.EntityFrameworkCore;

namespace Backend.Services;

/// <summary>
/// Council review 2026-12-05, item C6: warn the dispatcher when a trip comes back late and the car / driver is
/// already booked for a next trip inside the 2-hour technical buffer, and suggest up to 3 replacements for that
/// next trip. Read-only: nothing is moved automatically, the dispatcher decides.
/// Demo scenario: trip 1 ends 10:00, comes back 11:00, trip 2 on the same car starts 12:00 → gap 1 h &lt; 2 h.
/// </summary>
public class LateReturnRiskService(CarRentalDbContext db, ScheduleConflictService schedule)
{
    public const int MaxReplacements = 3;
    public const double MaxSimulatedHours = 72;
    public const string NotRunning = "Chỉ giả lập trả trễ cho chuyến đã phân công hoặc đang chạy.";
    public const string HoursInvalid = "Số giờ trễ phải từ 0,5 đến 72.";

    /// <summary>"Giả lập trả trễ": the trip comes back <paramref name="hours"/> after its planned end.</summary>
    public async Task<(LateReturnRiskResponse? Data, string? Error, bool NotFound)> SimulateAsync(int bookingId, double hours)
    {
        if (double.IsNaN(hours) || hours is < 0.5 or > MaxSimulatedHours)
            return (null, HoursInvalid, false);
        var booking = await LoadAsync().FirstOrDefaultAsync(b => b.BookingId == bookingId);
        if (booking is null)
            return (null, "Không tìm thấy đơn.", true);
        if (booking.Status is not (BookingStatuses.Assigned or BookingStatuses.InProgress))
            return (null, NotRunning, false);

        return (await AnalyzeAsync(booking, booking.EndDate.AddHours(hours), simulated: true), null, false);
    }

    /// <summary>Running trips already past their planned end (Vietnam time), with what they block.</summary>
    public async Task<List<LateReturnRiskResponse>> ListOverdueAsync()
    {
        var now = VietnamTime.Now;
        var overdue = await LoadAsync()
            .Where(b => b.Status == BookingStatuses.InProgress && b.EndDate < now)
            .OrderBy(b => b.EndDate)
            .ToListAsync();
        var result = new List<LateReturnRiskResponse>(overdue.Count);
        foreach (var booking in overdue)
            result.Add(await AnalyzeAsync(booking, now, simulated: false));
        return result;
    }

    private IQueryable<Booking> LoadAsync() => db.Bookings
        .Include(b => b.TripAssignment).ThenInclude(t => t!.Vehicle)
        .Include(b => b.TripAssignment).ThenInclude(t => t!.Driver).ThenInclude(d => d!.User)
        .Include(b => b.AssignedVehicle);

    private async Task<LateReturnRiskResponse> AnalyzeAsync(Booking booking, DateTime expectedReturn, bool simulated)
    {
        var vehicle = booking.TripAssignment?.Vehicle ?? booking.AssignedVehicle;
        var driver = booking.TripAssignment?.Driver;
        var blockedUntil = expectedReturn + ScheduleBuffers.Technical;
        var affected = new List<LateReturnAffectedTrip>();

        if (vehicle is not null)
        {
            foreach (var next in await schedule.ListVehicleTripsStartingBeforeAsync(
                         vehicle.VehicleId, booking.BookingId, booking.StartDate, blockedUntil))
            {
                var cars = (await schedule.FindAssignableVehiclesAsync(
                        next.VehicleTypeId, next.StartDate, next.EndDate, vehicle.VehicleId, next.BookingId))
                    .Take(MaxReplacements)
                    .Select(v => new ReplacementVehicle(v.VehicleId, v.Brand, v.Model, v.LicensePlate, v.VehicleType?.TypeName))
                    .ToList();
                affected.Add(Affected(next, "Vehicle", expectedReturn, cars, []));
            }
        }

        if (driver is not null)
        {
            foreach (var next in await schedule.ListDriverTripsStartingBeforeAsync(
                         driver.DriverId, booking.BookingId, booking.StartDate, blockedUntil))
            {
                if (affected.Any(a => a.BookingId == next.BookingId))
                    continue; // same next trip already listed for the car; its car change solves both when the driver moves too
                var type = await db.VehicleTypes.FindAsync(next.VehicleTypeId);
                var drivers = (await schedule.FindAssignableDriversAsync(
                        next.StartDate, next.EndDate, driver.DriverId, next.BookingId, type))
                    .Take(MaxReplacements)
                    .Select(d => new ReplacementDriver(d.DriverId, d.User?.FullName ?? $"Tài xế #{d.DriverId}", d.LicenseClass))
                    .ToList();
                affected.Add(Affected(next, "Driver", expectedReturn, [], drivers));
            }
        }

        var late = ReturnFeePolicy.CalculateLate(booking.EndDate, expectedReturn, booking.QuotedPricePerDay);
        var label = vehicle is null ? null : $"{vehicle.Brand} {vehicle.Model} · {vehicle.LicensePlate}";
        var message = affected.Count == 0
            ? $"Đơn #{booking.BookingId} trả trễ {late?.Hours ?? 0} giờ, không ảnh hưởng chuyến nào sau."
            : $"Đơn #{booking.BookingId} trả trễ {late?.Hours ?? 0} giờ, làm chồng lịch {affected.Count} chuyến sau (đệm kỹ thuật {ScheduleBuffers.TechnicalHours} giờ). Hãy đổi xe / tài xế cho chuyến bị ảnh hưởng.";

        return new LateReturnRiskResponse(
            booking.BookingId,
            booking.RentalMode,
            vehicle?.VehicleId,
            label,
            driver?.DriverId,
            driver?.User?.FullName,
            booking.EndDate,
            expectedReturn,
            late?.Hours ?? 0,
            simulated,
            late?.Amount,
            late?.Description,
            affected,
            message);
    }

    private static LateReturnAffectedTrip Affected(
        Booking next, string clash, DateTime expectedReturn,
        IReadOnlyList<ReplacementVehicle> cars, IReadOnlyList<ReplacementDriver> drivers)
        => new(
            next.BookingId,
            clash,
            next.StartDate,
            next.EndDate,
            next.Customer?.User?.FullName,
            Math.Round((next.StartDate - expectedReturn).TotalHours, 2),
            cars,
            drivers);
}
