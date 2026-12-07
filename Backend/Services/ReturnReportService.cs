using Backend.Constants;
using Backend.Data;
using Backend.DTOs.Bookings;
using Backend.Entities;
using Backend.Services.Notifications;
using Backend.Validation;
using Microsoft.EntityFrameworkCore;

namespace Backend.Services;

/// <summary>
/// Council review 2026-12-05, item C8 — what the return report finds besides km / fuel:
/// <list type="bullet">
/// <item>Damage items → an Incident (type ReturnDamage) carrying the estimated compensation as a draft; the
/// dispatcher confirms the amount at settlement (it then becomes a Damage fee row).</item>
/// <item>Flat tyre / broken equipment → the car goes to Maintenance (open repair record) so it takes no new trip.</item>
/// <item>Belongings left in the car → an Incident (type LostItem) and a notification to the customer.</item>
/// <item>The customer can report an item lost in the car up to 7 days after the trip (<see cref="ReportLostItemAsync"/>).</item>
/// </list>
/// </summary>
public class ReturnReportService(CarRentalDbContext db)
{
    public const decimal MaxEstimate = 1_000_000_000m;
    public static readonly TimeSpan LostItemWindow = TimeSpan.FromDays(7);

    public static readonly IReadOnlyDictionary<string, string> DamageLabels = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
    {
        ["Scratch"] = "Trầy xước",
        ["Dent"] = "Móp / va quẹt",
        ["FlatTyre"] = "Thủng / hỏng lốp",
        ["BrokenEquipment"] = "Hỏng thiết bị trên xe",
        ["Other"] = "Hư hỏng khác"
    };

    /// <summary>Items that make the car unsafe to rent until repaired.</summary>
    private static readonly HashSet<string> NeedsRepair = new(StringComparer.OrdinalIgnoreCase) { "FlatTyre", "BrokenEquipment" };

    public const string ItemInvalid = "Mục hư hỏng không hợp lệ.";
    public const string EstimateInvalid = "Ước tính bồi thường không hợp lệ.";
    public const string EstimateWithoutDamage = "Chỉ nhập ước tính bồi thường khi có chọn mục hư hỏng.";
    public const string TextTooLong = "Ghi chú hư hỏng / đồ để quên tối đa 300 ký tự.";
    public const string LostNotYours = "Không có quyền báo thất lạc cho đơn này.";
    public const string LostNotCompleted = "Chỉ báo thất lạc đồ cho chuyến đã hoàn thành.";
    public const string LostTooLate = "Đã quá 7 ngày kể từ khi trả xe, vui lòng liên hệ tổng đài.";
    public const string LostDescriptionRequired = "Vui lòng mô tả món đồ bị thất lạc (tối đa 300 ký tự).";

    /// <summary>Checks the C8 part of a return request before anything is written.</summary>
    public static string? Validate(VehicleConditionRequest? request)
    {
        if (request is null)
            return null;
        var items = request.DamageItems ?? [];
        if (items.Any(i => string.IsNullOrWhiteSpace(i) || !DamageLabels.ContainsKey(i.Trim())))
            return ItemInvalid;
        if (request.DamageEstimate is < 0 or > MaxEstimate)
            return EstimateInvalid;
        if (request.DamageEstimate is > 0 && items.Count == 0)
            return EstimateWithoutDamage;
        if (request.DamageNote is { Length: > 300 } || request.LeftItems is { Length: > 300 })
            return TextTooLong;
        return null;
    }

    /// <summary>Call after the trip is marked completed and the car released (so Maintenance is not overwritten).</summary>
    public async Task ApplyAsync(Booking booking, Vehicle vehicle, VehicleConditionRequest? request, int? actorUserId)
    {
        if (request is null)
            return;
        var items = (request.DamageItems ?? []).Select(i => i.Trim()).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        var left = string.IsNullOrWhiteSpace(request.LeftItems) ? null : request.LeftItems.Trim();
        if (items.Count == 0 && left is null)
            return;

        var actor = await ActorLookup.FindAsync(db, actorUserId);
        var trip = booking.TripAssignment;
        var now = DateTime.UtcNow;
        IncidentReport NewIncident(string type, string description, decimal? cost) => new()
        {
            BookingId = booking.BookingId,
            AssignmentId = trip?.AssignmentId,
            DriverId = trip?.DriverId,
            IncidentType = type,
            Description = description.Length > 500 ? description[..500] : description,
            OccurredAt = now,
            Status = IncidentStatuses.Open,
            CreatedAt = now,
            ReportedByUserId = actor?.UserId,
            ReportedByName = actor?.Name,
            ReportedByRole = actor?.Role,
            EstimatedCost = cost
        };

        if (items.Count > 0)
        {
            var labels = string.Join(", ", items.Select(i => DamageLabels[i]));
            var note = string.IsNullOrWhiteSpace(request.DamageNote) ? "" : $" — {request.DamageNote.Trim()}";
            var estimate = request.DamageEstimate is > 0 ? request.DamageEstimate : null;
            var costText = estimate is decimal c
                ? $" Ước tính bồi thường {c.ToString("N0", System.Globalization.CultureInfo.GetCultureInfo("vi-VN"))}đ (nháp, chốt khi quyết toán)."
                : "";
            db.IncidentReports.Add(NewIncident(IncidentTypes.ReturnDamage,
                $"Hư hỏng khi trả xe {vehicle.LicensePlate}: {labels}{note}.{costText}", estimate));

            if (items.Any(NeedsRepair.Contains))
                await SendToRepairAsync(vehicle, labels, booking.BookingId, actor);
        }

        if (left is not null)
        {
            db.IncidentReports.Add(NewIncident(IncidentTypes.LostItem, $"Đồ khách để quên trong xe {vehicle.LicensePlate}: {left}", null));
            UserNotifications.Add(db, booking.CustomerId, $"Đơn #{booking.BookingId}: bạn để quên đồ trên xe",
                $"Nhân viên tìm thấy trên xe: {left}. Vui lòng liên hệ điều phối để nhận lại.", NotificationRules.TypeBooking);
        }
    }

    private async Task SendToRepairAsync(Vehicle vehicle, string labels, int bookingId, ActorInfo? actor)
    {
        var hasOpen = await db.MaintenanceRecords.AnyAsync(m => m.VehicleId == vehicle.VehicleId && m.CompletedDate == null);
        if (!hasOpen)
            db.MaintenanceRecords.Add(new MaintenanceRecord
            {
                VehicleId = vehicle.VehicleId,
                MaintenanceType = MaintenanceTypes.Repair,
                ScheduledDate = VietnamTime.Now,
                Notes = $"Sửa sau khi trả xe đơn #{bookingId}: {labels}",
                CreatedAt = DateTime.UtcNow,
                CreatedByUserId = actor?.UserId,
                CreatedByName = actor?.Name,
                CreatedByRole = actor?.Role
            });
        // Another running booking may still hold the car (rare): the open record already blocks new schedules.
        if (vehicle.Status is VehicleStatuses.Available)
            vehicle.Status = VehicleStatuses.Maintenance;
    }

    /// <summary>Customer: "tôi để quên / mất đồ trên xe" up to 7 days after the return.</summary>
    public async Task<(int? IncidentId, string? Error, int Status)> ReportLostItemAsync(int customerId, int bookingId, string? description)
    {
        var text = description?.Trim();
        if (string.IsNullOrEmpty(text) || text.Length > 300)
            return (null, LostDescriptionRequired, StatusCodes.Status400BadRequest);
        var booking = await db.Bookings.Include(b => b.TripAssignment).Include(b => b.Inspections)
            .FirstOrDefaultAsync(b => b.BookingId == bookingId);
        if (booking is null)
            return (null, "Không tìm thấy đơn.", StatusCodes.Status404NotFound);
        if (booking.CustomerId != customerId)
            return (null, LostNotYours, StatusCodes.Status403Forbidden);
        if (booking.Status != BookingStatuses.Completed)
            return (null, LostNotCompleted, StatusCodes.Status400BadRequest);

        var returnedAt = booking.Inspections
            .Where(i => i.InspectionType == VehicleInspectionTypes.Return)
            .Select(i => (DateTime?)i.ActualAt)
            .Max() ?? booking.TripAssignment?.CompletedAt ?? booking.UpdatedAt;
        if (returnedAt is DateTime r && DateTime.UtcNow - r > LostItemWindow)
            return (null, LostTooLate, StatusCodes.Status400BadRequest);

        var actor = await ActorLookup.FindAsync(db, customerId);
        var now = DateTime.UtcNow;
        var incident = new IncidentReport
        {
            BookingId = booking.BookingId,
            AssignmentId = booking.TripAssignment?.AssignmentId,
            DriverId = booking.TripAssignment?.DriverId,
            IncidentType = IncidentTypes.LostItem,
            Description = $"Khách báo thất lạc đồ trên xe: {text}",
            OccurredAt = now,
            Status = IncidentStatuses.Open,
            CreatedAt = now,
            ReportedByUserId = actor?.UserId,
            ReportedByName = actor?.Name,
            ReportedByRole = actor?.Role
        };
        db.IncidentReports.Add(incident);
        await db.SaveChangesAsync();
        return (incident.IncidentId, null, StatusCodes.Status201Created);
    }
}
