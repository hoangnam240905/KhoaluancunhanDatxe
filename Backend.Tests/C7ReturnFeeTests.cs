using Backend.Constants;
using Backend.DTOs.Bookings;
using Backend.Entities;
using Backend.Services;
using Backend.Validation;
using Xunit;

namespace Backend.Tests;

/// <summary>
/// Council review 2026-12-05, item C7 (rates decided by the team 2026-12-06): late return 10% of the day price per
/// started hour (max one day's price per 24 h), fuel 30.000 đ per started 10% short (self-drive).
/// T-01..T-05 are the cases of plan-q2-q5-2026-12-06 A.3 for an SUV (1.200.000 đ/day → 120.000 đ/hour).
/// </summary>
public class C7ReturnFeeTests
{
    private const decimal SuvDay = 1_200_000m;
    private static readonly DateTime End = new(2026, 12, 20, 10, 0, 0);

    [Theory]
    [InlineData(1, 120_000)]       // T-01
    [InlineData(3, 360_000)]       // T-02
    [InlineData(10, 1_200_000)]    // T-03: 10 h × 120.000 = one day, the cap
    [InlineData(12, 1_200_000)]    //        still capped at one day
    [InlineData(26, 1_440_000)]    // T-04: 1 day + 2 h
    [InlineData(50, 2_640_000)]    //        2 days + 2 h
    public void T01_T04_late_fee_per_started_hour_capped_per_day(int hoursLate, decimal expected)
    {
        var fee = ReturnFeePolicy.CalculateLate(End, End.AddHours(hoursLate), SuvDay);
        Assert.NotNull(fee);
        Assert.Equal(hoursLate, fee!.Hours);
        Assert.Equal(expected, fee.Amount);
        Assert.Equal(120_000m, fee.PerHour);
    }

    [Fact]
    public void Started_hour_counts_and_on_time_is_free()
    {
        Assert.Equal(1, ReturnFeePolicy.CalculateLate(End, End.AddMinutes(5), SuvDay)!.Hours);
        Assert.Equal(2, ReturnFeePolicy.CalculateLate(End, End.AddMinutes(61), SuvDay)!.Hours);
        Assert.Null(ReturnFeePolicy.CalculateLate(End, End, SuvDay));
        Assert.Null(ReturnFeePolicy.CalculateLate(End, End.AddHours(-2), SuvDay));
    }

    [Fact]
    public void Description_shows_hours_and_hourly_price()
    {
        Assert.Equal("Phí trả trễ 3 giờ × 120.000đ/giờ", ReturnFeePolicy.CalculateLate(End, End.AddHours(3), SuvDay)!.Description);
        Assert.Equal("Phí trả trễ 26 giờ (1 ngày × 1.200.000đ + 2 giờ × 120.000đ)",
            ReturnFeePolicy.CalculateLate(End, End.AddHours(26), SuvDay)!.Description);
    }

    [Theory]
    [InlineData(10, 30_000)]
    [InlineData(25, 90_000)]   // 2,5 steps → 3
    [InlineData(40, 120_000)]
    public void Fuel_fee_per_started_10_percent(decimal drop, decimal expected)
    {
        Assert.Equal(expected, ReturnFeePolicy.CalculateFuel(drop)!.Amount);
        Assert.Null(ReturnFeePolicy.CalculateFuel(0));
        Assert.Null(ReturnFeePolicy.CalculateFuel(-10)); // returned with more fuel
    }

    [Fact]
    public void T05_suv_contract_states_120000_dong_per_hour()
    {
        var terms = ContractTerms.Build(24, SuvDay, selfDrive: true);
        Assert.Contains(terms, t => t.Contains("120.000 đồng/giờ"));
        Assert.Contains(terms, t => t.Contains("30.000 đồng cho mỗi 10%"));
        Assert.DoesNotContain(ContractTerms.Build(24, SuvDay, selfDrive: false), t => t.Contains("nhiên liệu"));
    }

    [Fact]
    public async Task Completion_writes_late_fee_row_and_adds_it_to_final_amount()
    {
        using var iso = new IsolatedCarRentalDb();
        var start = DateTime.Today.AddDays(20).AddHours(8);
        var booking = await CreateAsync(iso, 2, RentalModes.WithDriver, start, start.AddHours(10));
        var pricing = new PricingService();
        var baseFinal = pricing.CalculateFinalBreakdown(booking, null).FinalAmount!.Value;

        // Returned 3 h after the planned end (Vietnam time), stored in UTC like the real flow.
        var returned = Inspection(booking, VehicleInspectionTypes.Return, booking.EndDate.AddHours(3), fuel: 20);
        await new BookingFeeService(iso.Db, pricing).ApplyCompletionAsync(booking, null, null, returned);
        await iso.Db.SaveChangesAsync();

        var late = Assert.Single(iso.Db.BookingFees.Where(f => f.BookingId == booking.BookingId && f.FeeType == BookingFeeTypes.LateFee));
        Assert.Equal(360_000m, late.Amount);
        Assert.Equal("Phí trả trễ 3 giờ × 120.000đ/giờ", late.Description);
        Assert.Equal(baseFinal + 360_000m, booking.FinalAmount);
        // With a driver: no fuel fee (fuel is in the km price).
        Assert.DoesNotContain(iso.Db.BookingFees, f => f.BookingId == booking.BookingId && f.FeeType == BookingFeeTypes.Fuel);
    }

    [Fact]
    public async Task Self_drive_on_time_with_fuel_short_gets_fuel_fee_only()
    {
        using var iso = new IsolatedCarRentalDb();
        var start = DateTime.Today.AddDays(22).AddHours(8);
        var booking = await CreateAsync(iso, 1, RentalModes.SelfDrive, start, start.AddHours(10));
        var pricing = new PricingService();
        var baseFinal = pricing.CalculateFinalBreakdown(booking, null).FinalAmount!.Value;

        var handover = Inspection(booking, VehicleInspectionTypes.Handover, booking.StartDate, fuel: 80);
        var returned = Inspection(booking, VehicleInspectionTypes.Return, booking.EndDate.AddMinutes(-30), fuel: 55);
        await new BookingFeeService(iso.Db, pricing).ApplyCompletionAsync(booking, null, handover, returned);
        await iso.Db.SaveChangesAsync();

        var fuel = Assert.Single(iso.Db.BookingFees.Where(f => f.BookingId == booking.BookingId && f.FeeType == BookingFeeTypes.Fuel));
        Assert.Equal(90_000m, fuel.Amount); // 25% short → 3 × 30.000
        Assert.DoesNotContain(iso.Db.BookingFees, f => f.BookingId == booking.BookingId && f.FeeType == BookingFeeTypes.LateFee);
        Assert.Equal(baseFinal + 90_000m, booking.FinalAmount);
    }

    private static async Task<Booking> CreateAsync(IsolatedCarRentalDb iso, int typeId, string mode, DateTime start, DateTime end)
    {
        var created = await new BookingService(iso.Db, new PricingService()).CreateBookingAsync(3,
            new CreateBookingRequest(typeId, "A", "B", null, null, null, null, start, end, 20, null, mode, null));
        Assert.NotNull(created);
        return iso.Db.Bookings.Find(created!.BookingId)!;
    }

    private static VehicleInspection Inspection(Booking booking, string type, DateTime vietnamTime, decimal fuel) => new()
    {
        BookingId = booking.BookingId,
        VehicleId = 2,
        InspectionType = type,
        ActualAt = TimeZoneInfo.ConvertTimeToUtc(DateTime.SpecifyKind(vietnamTime, DateTimeKind.Unspecified), VietnamTime.Zone),
        FuelLevel = fuel
    };
}
