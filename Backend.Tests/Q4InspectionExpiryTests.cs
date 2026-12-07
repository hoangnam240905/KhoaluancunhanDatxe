using Backend.Constants;
using Backend.Data;
using Backend.DTOs.Bookings;
using Backend.DTOs.Payments;
using Backend.Services;
using Xunit;

namespace Backend.Tests;

/// <summary>
/// Council review 2026-12-05, Q4 option (a): a car whose inspection (đăng kiểm) expires before the return day
/// cannot be booked, held, assigned or offered for that window. Valid through the expiry day; no date = not checked.
/// </summary>
public class Q4InspectionExpiryTests
{
    private static readonly DateTime Start = DateTime.Today.AddDays(30).AddHours(8);
    private static readonly DateTime End = Start.AddDays(2);

    private static void SetExpiry(IsolatedCarRentalDb iso, int vehicleId, DateOnly? expiry)
    {
        iso.Db.Vehicles.Find(vehicleId)!.InspectionExpiryDate = expiry;
        iso.Db.SaveChanges();
        iso.Db.ChangeTracker.Clear();
    }

    private static CreateBookingRequest Request(int? vehicleId)
        => new(1, "A", "B", null, null, null, null, Start, End, 20, null, RentalModes.WithDriver, vehicleId);

    [Theory]
    [InlineData(-1, true)]   // expires the day before return → blocked
    [InlineData(0, false)]   // expires on the return day → still valid
    [InlineData(30, false)]
    public void Rule_is_valid_through_the_expiry_day(int daysFromReturn, bool blocked)
    {
        var vehicle = new Backend.Entities.Vehicle { InspectionExpiryDate = DateOnly.FromDateTime(End).AddDays(daysFromReturn) };
        Assert.Equal(blocked, ScheduleConflictService.InspectionExpiresBefore(vehicle, End));
        Assert.False(ScheduleConflictService.InspectionExpiresBefore(new Backend.Entities.Vehicle(), End)); // no date
    }

    [Fact]
    public async Task Booking_with_expired_car_is_rejected()
    {
        using var iso = new IsolatedCarRentalDb();
        SetExpiry(iso, 2, DateOnly.FromDateTime(Start));

        var (data, error) = await new BookingService(iso.Db, new PricingService()).TryCreateBookingAsync(3, Request(2));

        Assert.Null(data);
        Assert.Equal(ScheduleConflictService.InspectionExpiredMessage, error);
    }

    [Fact]
    public async Task Deposit_hold_on_expired_car_is_rejected_and_writes_nothing()
    {
        using var iso = new IsolatedCarRentalDb();
        var created = await new BookingService(iso.Db, new PricingService()).CreateBookingAsync(3, Request(null));
        await iso.ConfirmBookingAsync(created!.BookingId);
        SetExpiry(iso, 2, DateOnly.FromDateTime(Start));

        var (payment, error, status) = await new PaymentService(iso.Db, new ScheduleConflictService(iso.Db))
            .CreateAsync(3, new CreatePaymentRequest(created.BookingId, PaymentTypes.Deposit, PaymentMethods.Cash, null, 2));

        Assert.Null(payment);
        Assert.Equal(400, status);
        Assert.Equal(ScheduleConflictService.InspectionExpiredMessage, error);
        Assert.Equal(0, iso.Db.Payments.Count(p => p.BookingId == created.BookingId));
    }

    [Fact]
    public async Task Expired_car_is_left_out_of_assignable_and_available_lists()
    {
        using var iso = new IsolatedCarRentalDb();
        SetExpiry(iso, 2, DateOnly.FromDateTime(Start));
        var schedule = new ScheduleConflictService(iso.Db);

        Assert.DoesNotContain(await schedule.FindAssignableVehiclesAsync(1, Start, End), v => v.VehicleId == 2);
        Assert.DoesNotContain(await schedule.FindAvailableVehiclesAsync(1, Start, End), v => v.VehicleId == 2);

        // A trip that ends before the expiry is still fine.
        var early = DateTime.Today.AddDays(5).AddHours(8);
        SetExpiry(iso, 2, DateOnly.FromDateTime(early).AddDays(3));
        Assert.Contains(await schedule.FindAssignableVehiclesAsync(1, early, early.AddDays(1)), v => v.VehicleId == 2);
    }
}
