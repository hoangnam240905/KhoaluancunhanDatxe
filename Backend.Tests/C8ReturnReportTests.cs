using Backend.Constants;
using Backend.DTOs.Bookings;
using Backend.DTOs.Dispatch;
using Backend.Services;
using Backend.Validation;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Backend.Tests;

/// <summary>
/// Council review 2026-12-05, item C8: damage / flat tyre / belongings at return, and the customer's lost-item report
/// within 7 days. Damage → Incident with a draft estimate (confirmed at settlement); flat tyre or broken equipment
/// → car to Maintenance; belongings → Incident + notice to the customer.
/// </summary>
public class C8ReturnReportTests
{
    private const int Customer = 3;

    [Fact]
    public async Task Scratch_creates_damage_incident_with_draft_estimate_and_car_stays_rentable()
    {
        using var iso = new IsolatedCarRentalDb();
        var (dispatch, bookingId, vehicleId) = await RunningSelfDriveAsync(iso);

        var request = TestDispatchReady.InspectionForBooking(iso.Db, bookingId, extraKm: 10) with
        {
            DamageItems = ["Scratch"], DamageEstimate = 500_000m, DamageNote = "Cản sau"
        };
        var complete = await dispatch.CompleteSelfDriveAsync(bookingId, 2, request);

        Assert.Null(complete.Error);
        var incident = Assert.Single(iso.Db.IncidentReports.Where(i => i.BookingId == bookingId));
        Assert.Equal(IncidentTypes.ReturnDamage, incident.IncidentType);
        Assert.Equal(500_000m, incident.EstimatedCost);
        Assert.Contains("Trầy xước — Cản sau", incident.Description);
        Assert.Equal(IncidentStatuses.Open, incident.Status);
        // Draft only: no Damage fee yet — the dispatcher confirms the amount at settlement.
        Assert.DoesNotContain(iso.Db.BookingFees, f => f.BookingId == bookingId && f.FeeType == BookingFeeTypes.Damage);
        Assert.Equal(VehicleStatuses.Available, iso.Db.Vehicles.AsNoTracking().Single(v => v.VehicleId == vehicleId).Status);
    }

    [Fact]
    public async Task Flat_tyre_sends_the_car_to_maintenance_and_out_of_new_trips()
    {
        using var iso = new IsolatedCarRentalDb();
        var (dispatch, bookingId, vehicleId) = await RunningSelfDriveAsync(iso);

        var request = TestDispatchReady.InspectionForBooking(iso.Db, bookingId, extraKm: 10) with { DamageItems = ["FlatTyre"] };
        Assert.Null((await dispatch.CompleteSelfDriveAsync(bookingId, 2, request)).Error);

        Assert.Equal(VehicleStatuses.Maintenance, iso.Db.Vehicles.AsNoTracking().Single(v => v.VehicleId == vehicleId).Status);
        var repair = Assert.Single(iso.Db.MaintenanceRecords.Where(m => m.VehicleId == vehicleId && m.CompletedDate == null));
        Assert.Equal(MaintenanceTypes.Repair, repair.MaintenanceType);
        var tomorrow = VietnamTime.Now.Date.AddDays(1).AddHours(8);
        Assert.DoesNotContain(await new ScheduleConflictService(iso.Db).FindAssignableVehiclesAsync(1, tomorrow, tomorrow.AddHours(4)),
            v => v.VehicleId == vehicleId);
    }

    [Fact]
    public async Task Belongings_left_in_the_car_create_lost_item_incident_and_notify_customer()
    {
        using var iso = new IsolatedCarRentalDb();
        var (dispatch, bookingId, _) = await RunningSelfDriveAsync(iso);

        var request = TestDispatchReady.InspectionForBooking(iso.Db, bookingId, extraKm: 10) with { LeftItems = "Ví da màu nâu" };
        Assert.Null((await dispatch.CompleteSelfDriveAsync(bookingId, 2, request)).Error);

        var incident = Assert.Single(iso.Db.IncidentReports.Where(i => i.BookingId == bookingId));
        Assert.Equal(IncidentTypes.LostItem, incident.IncidentType);
        Assert.Contains("Ví da màu nâu", incident.Description);
        Assert.Contains(iso.Db.Notifications, n => n.UserId == Customer && n.Message.Contains("Ví da màu nâu"));
    }

    [Theory]
    [InlineData("Unknown", null, ReturnReportService.ItemInvalid)]
    [InlineData(null, 100_000d, ReturnReportService.EstimateWithoutDamage)]
    [InlineData("Dent", -1d, ReturnReportService.EstimateInvalid)]
    public async Task Invalid_return_report_fails_before_anything_is_written(string? item, double? estimate, string expected)
    {
        using var iso = new IsolatedCarRentalDb();
        var (dispatch, bookingId, _) = await RunningSelfDriveAsync(iso);

        var request = TestDispatchReady.InspectionForBooking(iso.Db, bookingId, extraKm: 10) with
        {
            DamageItems = item is null ? null : [item],
            DamageEstimate = estimate is null ? null : (decimal)estimate.Value
        };
        var complete = await dispatch.CompleteSelfDriveAsync(bookingId, 2, request);

        Assert.Equal(expected, complete.Error);
        Assert.Equal(BookingStatuses.InProgress, iso.Db.Bookings.AsNoTracking().Single(b => b.BookingId == bookingId).Status);
        Assert.False(iso.Db.VehicleInspections.Any(i => i.BookingId == bookingId && i.InspectionType == VehicleInspectionTypes.Return));
        Assert.Empty(iso.Db.IncidentReports.Where(i => i.BookingId == bookingId));
    }

    [Fact]
    public async Task Customer_reports_lost_item_within_7_days_only()
    {
        using var iso = new IsolatedCarRentalDb();
        var (dispatch, bookingId, _) = await RunningSelfDriveAsync(iso);
        Assert.Null((await dispatch.CompleteSelfDriveAsync(bookingId, 2,
            TestDispatchReady.InspectionForBooking(iso.Db, bookingId, extraKm: 10))).Error);
        var service = new ReturnReportService(iso.Db);

        var ok = await service.ReportLostItemAsync(Customer, bookingId, "Tai nghe không dây");
        Assert.Equal(201, ok.Status);
        var incident = iso.Db.IncidentReports.Single(i => i.IncidentId == ok.IncidentId);
        Assert.Equal(IncidentTypes.LostItem, incident.IncidentType);
        Assert.Equal("Customer", incident.ReportedByRole);

        Assert.Equal(403, (await service.ReportLostItemAsync(4, bookingId, "Không phải đơn của tôi")).Status);
        Assert.Equal(400, (await service.ReportLostItemAsync(Customer, bookingId, "  ")).Status);

        // 8 days after the return → too late.
        foreach (var ins in iso.Db.VehicleInspections.Where(i => i.BookingId == bookingId && i.InspectionType == VehicleInspectionTypes.Return))
            ins.ActualAt = DateTime.UtcNow.AddDays(-8);
        iso.Db.SaveChanges();
        var late = await service.ReportLostItemAsync(Customer, bookingId, "Áo khoác");
        Assert.Equal(ReturnReportService.LostTooLate, late.Error);
    }

    [Fact]
    public async Task Running_trip_cannot_report_lost_item()
    {
        using var iso = new IsolatedCarRentalDb();
        var (_, bookingId, _) = await RunningSelfDriveAsync(iso);
        var result = await new ReturnReportService(iso.Db).ReportLostItemAsync(Customer, bookingId, "Ví");
        Assert.Equal(ReturnReportService.LostNotCompleted, result.Error);
    }

    // ---------- helpers ----------

    private static async Task<(DispatchService Dispatch, int BookingId, int VehicleId)> RunningSelfDriveAsync(IsolatedCarRentalDb iso)
    {
        var pricing = new PricingService();
        var bookings = new BookingService(iso.Db, pricing);
        var inspections = new VehicleInspectionService(iso.Db);
        var fees = new BookingFeeService(iso.Db, pricing);
        var schedule = new ScheduleConflictService(iso.Db);
        var drivers = new DriverService(iso.Db, bookings, inspections, fees, schedule);
        var dispatch = new DispatchService(iso.Db, bookings, drivers, inspections, fees, schedule);

        var start = VietnamTime.Now.AddMinutes(10);
        var created = await bookings.CreateBookingAsync(Customer, new CreateBookingRequest(
            1, "A", "B", null, null, null, null, start, start.AddHours(6), 50, null, RentalModes.SelfDrive, 2));
        Assert.NotNull(created);
        await dispatch.ConfirmBookingAsync(created!.BookingId, 2);
        TestDispatchReady.EnsureSignedAndPaid(iso.Db, created.BookingId);
        var assigned = await dispatch.AssignTripAsync(created.BookingId, new AssignTripRequest(null, 2), 2);
        Assert.Null(assigned.Error);
        var handover = await dispatch.HandoverSelfDriveAsync(
            created.BookingId, 2, TestDispatchReady.InspectionForBooking(iso.Db, created.BookingId));
        Assert.Null(handover.Error);
        var vehicleId = iso.Db.Bookings.Find(created.BookingId)!.AssignedVehicleId!.Value;
        return (dispatch, created.BookingId, vehicleId);
    }
}
