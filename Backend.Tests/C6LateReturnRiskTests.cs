using Backend.Constants;
using Backend.DTOs.Bookings;
using Backend.DTOs.Payments;
using Backend.Entities;
using Backend.Services;
using Xunit;

namespace Backend.Tests;

/// <summary>
/// Council review 2026-12-05, item C6: "Giả lập trả trễ" + dispatcher warning + up to 3 replacement cars.
/// Standard scenario: trip 1 ends 10:00, comes back 11:00, trip 2 on the same car starts 12:00
/// → gap 1 h &lt; 2 h technical buffer → warning, suggest other free cars of the same type for trip 2.
/// </summary>
public class C6LateReturnRiskTests
{
    private static readonly DateTime Day = DateTime.Today.AddDays(10);
    private static readonly DateTime Trip1Start = Day.AddHours(6);
    private static readonly DateTime Trip1End = Day.AddHours(10);
    private static readonly DateTime Trip2Start = Day.AddHours(12);
    private static readonly DateTime Trip2End = Day.AddHours(16);

    [Fact]
    public async Task Standard_scenario_warns_and_suggests_3_cars()
    {
        using var iso = new IsolatedCarRentalDb();
        AddSedans(iso, 4); // fleet has more free 4-seat cars than the 3 we show
        var (trip1, trip2) = await TwoTripsOnSameCarAsync(iso);

        var (risk, error, _) = await Service(iso).SimulateAsync(trip1, hours: 1);

        Assert.Null(error);
        Assert.True(risk!.Simulated);
        Assert.Equal(Day.AddHours(11), risk.ExpectedReturn);
        Assert.Equal(1, risk.LateHours);
        var hit = Assert.Single(risk.Affected);
        Assert.Equal(trip2, hit.BookingId);
        Assert.Equal("Vehicle", hit.ClashWith);
        Assert.Equal(1, hit.GapHours);
        Assert.Equal(LateReturnRiskService.MaxReplacements, hit.ReplacementVehicles.Count);
        Assert.DoesNotContain(hit.ReplacementVehicles, v => v.VehicleId == 2); // not the late car itself
        Assert.Contains("chồng lịch 1 chuyến", risk.Message);
        Assert.Equal(80_000m, risk.EstimatedLateFee); // 1 h × 10% of the 800.000 đ/day 4-seat price (C7)
    }

    [Fact]
    public async Task Replacements_are_really_free_for_the_next_trip()
    {
        using var iso = new IsolatedCarRentalDb();
        AddSedans(iso, 4);
        var (trip1, trip2) = await TwoTripsOnSameCarAsync(iso);
        var schedule = new ScheduleConflictService(iso.Db);

        var (risk, _, _) = await Service(iso).SimulateAsync(trip1, hours: 1);

        foreach (var car in risk!.Affected.Single().ReplacementVehicles)
            Assert.False(await schedule.HasVehicleConflictAsync(car.VehicleId, Trip2Start, Trip2End, trip2));
    }

    [Fact]
    public async Task Small_delay_inside_the_buffer_has_no_warning()
    {
        using var iso = new IsolatedCarRentalDb();
        var (trip1, _) = await TwoTripsOnSameCarAsync(iso);

        // 0,5 h late → back 10:30, trip 2 at 12:00 → only 1,5 h of the 2 h buffer → still a clash.
        var (risk, _, _) = await Service(iso).SimulateAsync(trip1, hours: 0.5);
        Assert.Single(risk!.Affected);

        // A next trip far later is not affected by a 1 h delay.
        using var iso2 = new IsolatedCarRentalDb();
        var t1 = await HeldTripAsync(iso2, Trip1Start, Trip1End);
        await HeldTripAsync(iso2, Day.AddHours(20), Day.AddHours(22));
        MarkRunning(iso2, t1);
        var (far, _, _) = await Service(iso2).SimulateAsync(t1, hours: 1);
        Assert.Empty(far!.Affected);
        Assert.Contains("không ảnh hưởng", far.Message);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(0.2)]
    [InlineData(100)]
    public async Task Invalid_hours_are_rejected(double hours)
    {
        using var iso = new IsolatedCarRentalDb();
        var (trip1, _) = await TwoTripsOnSameCarAsync(iso);
        var (risk, error, _) = await Service(iso).SimulateAsync(trip1, hours);
        Assert.Null(risk);
        Assert.Equal(LateReturnRiskService.HoursInvalid, error);
    }

    [Fact]
    public async Task Trip_not_running_cannot_be_simulated()
    {
        using var iso = new IsolatedCarRentalDb();
        var trip = await HeldTripAsync(iso, Trip1Start, Trip1End); // deposit hold only, not assigned
        var (risk, error, _) = await Service(iso).SimulateAsync(trip, 1);
        Assert.Null(risk);
        Assert.Equal(LateReturnRiskService.NotRunning, error);
    }

    [Fact]
    public async Task Overdue_list_contains_only_running_trips_past_their_end()
    {
        using var iso = new IsolatedCarRentalDb();
        var now = Backend.Validation.VietnamTime.Now;
        var overdue = await HeldTripAsync(iso, now.AddHours(1), now.AddHours(5));
        var onTime = await HeldTripAsync(iso, now.AddDays(3), now.AddDays(3).AddHours(4));
        MarkRunning(iso, overdue, BookingStatuses.InProgress, start: now.AddHours(-5), end: now.AddHours(-1));
        MarkRunning(iso, onTime, BookingStatuses.InProgress);

        var list = await Service(iso).ListOverdueAsync();

        var row = Assert.Single(list);
        Assert.Equal(overdue, row.BookingId);
        Assert.False(row.Simulated);
        Assert.True(row.LateHours >= 1);
    }

    // ---------- helpers ----------

    private static LateReturnRiskService Service(IsolatedCarRentalDb iso)
        => new(iso.Db, new ScheduleConflictService(iso.Db));

    private static async Task<(int Trip1, int Trip2)> TwoTripsOnSameCarAsync(IsolatedCarRentalDb iso)
    {
        var trip1 = await HeldTripAsync(iso, Trip1Start, Trip1End);
        var trip2 = await HeldTripAsync(iso, Trip2Start, Trip2End); // 12:00 = 10:00 + 2 h buffer, allowed
        MarkRunning(iso, trip1);
        return (trip1, trip2);
    }

    /// <summary>Booking on car #2 (4-seat), confirmed, deposit paid → the car is held for that window.</summary>
    private static async Task<int> HeldTripAsync(IsolatedCarRentalDb iso, DateTime start, DateTime end)
    {
        var created = await new BookingService(iso.Db, new PricingService()).CreateBookingAsync(3,
            new CreateBookingRequest(1, "A", "B", null, null, null, null, start, end, 20, null, RentalModes.SelfDrive, 2));
        Assert.NotNull(created);
        await iso.ConfirmBookingAsync(created!.BookingId);
        var (_, error, status) = await new PaymentService(iso.Db, new ScheduleConflictService(iso.Db))
            .CreateAsync(3, new CreatePaymentRequest(created.BookingId, PaymentTypes.Deposit, PaymentMethods.Cash));
        Assert.True(status == 201, error);
        iso.Db.ChangeTracker.Clear();
        return created.BookingId;
    }

    private static void MarkRunning(IsolatedCarRentalDb iso, int bookingId, string status = BookingStatuses.InProgress,
        DateTime? start = null, DateTime? end = null)
    {
        var b = iso.Db.Bookings.Find(bookingId)!;
        b.Status = status;
        if (start is DateTime s) b.StartDate = s;
        if (end is DateTime e) b.EndDate = e;
        iso.Db.SaveChanges();
        iso.Db.ChangeTracker.Clear();
    }

    private static void AddSedans(IsolatedCarRentalDb iso, int count)
    {
        for (var i = 0; i < count; i++)
            iso.Db.Vehicles.Add(new Vehicle
            {
                TypeId = 1, LicensePlate = $"51Z-9{i:D4}", Brand = "Kia", Model = $"Morning {i}", Year = 2024,
                Status = VehicleStatuses.Available, CurrentKm = 1000, CreatedAt = DateTime.UtcNow
            });
        iso.Db.SaveChanges();
        foreach (var v in iso.Db.Vehicles.Where(v => v.TypeId == 1).ToList())
            iso.SetLastCompletedMaintenance(v.VehicleId, DateTime.UtcNow.AddDays(-5), v.CurrentKm - 100);
        iso.Db.ChangeTracker.Clear();
    }
}
