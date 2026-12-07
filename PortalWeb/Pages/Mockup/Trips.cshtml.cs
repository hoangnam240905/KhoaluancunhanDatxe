using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using PortalWeb.Display;
using PortalWeb.Models;
using PortalWeb.Services;

namespace PortalWeb.Pages.Mockup;

public class TripsModel(CarRentalApiClient api, AuthSession auth) : RolePageModel
{
    private static readonly JsonSerializerOptions JsonOpts = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    public string BootstrapJson { get; private set; } = "{}";
    public string? LoadError { get; private set; }
    public int MetricToday { get; private set; }
    public int MetricWaiting { get; private set; }
    public int MetricInProgress { get; private set; }
    public int MetricIncidents { get; private set; }
    public int MetricSettlement { get; private set; }
    public bool HasBootstrap { get; private set; }

    public async Task<IActionResult> OnGetAsync()
    {
        var denied = RequireRole(auth, "Dispatcher");
        if (denied is not null) return denied;

        var (payload, error) = await LoadBootstrapAsync();
        LoadError = error;
        ApplyMetrics(payload);
        BootstrapJson = JsonSerializer.Serialize(payload, JsonOpts);
        HasBootstrap = error is null;
        return Page();
    }

    public async Task<IActionResult> OnGetReloadAsync()
    {
        var denied = RequireRole(auth, "Dispatcher");
        if (denied is not null) return denied;
        var (payload, error) = await LoadBootstrapAsync();
        if (error is not null) return new JsonResult(new { ok = false, error }) { StatusCode = 502 };
        return new JsonResult(new { ok = true, data = payload });
    }

    public async Task<IActionResult> OnGetDetailAsync(int id)
    {
        var denied = RequireRole(auth, "Dispatcher");
        if (denied is not null) return denied;

        var booking = await api.GetBookingAsync(id);
        if (booking is null) return new JsonResult(new { ok = false, error = "Không tìm thấy đơn." }) { StatusCode = 404 };

        var (inspections, _) = await api.GetDispatchInspectionsAsync(id);
        if (inspections.Count == 0)
            inspections = await api.GetBookingInspectionsAsync(id);

        var (incidents, _) = await api.GetDispatchIncidentsAsync(id);
        var open = incidents.FirstOrDefault(i =>
            string.Equals(i.Status, "Open", StringComparison.OrdinalIgnoreCase));

        var (fleet, _) = await api.GetFleetStatusAsync();
        var fleetDriver = fleet?.Drivers.FirstOrDefault(d => d.DriverId == booking.Assignment?.DriverId);
        var dispute = (await api.GetInspectionDisputesAsync(id, "Open")).FirstOrDefault();

        return new JsonResult(new
        {
            ok = true,
            trip = TripsUi.ToTripRow(booking, inspections, open, fleetDriver, null, dispute)
        });
    }

    /// <summary>Self-drive (plan1.md Phần E): the licence the customer declared, shown next to the "checked original" tick.</summary>
    private async Task<object?> LicenceForHandoverAsync(BookingResponse booking)
    {
        if (booking.RentalMode != "SelfDrive") return null;
        var l = await api.GetCustomerLicenseAsync(booking.CustomerId);
        return l is null ? null : new
        {
            number = l.LicenseNumber,
            cls = l.LicenseClassLabel,
            expiry = l.LicenseExpiry?.ToString("dd/MM/yyyy"),
            status = l.LicenseStatus,
            expired = l.LicenseExpired
        };
    }

    public async Task<IActionResult> OnGetHandoverInfoAsync(int id)
    {
        var denied = RequireRole(auth, "Dispatcher");
        if (denied is not null) return denied;

        var booking = await api.GetBookingAsync(id);
        if (booking is null)
            return new JsonResult(new { ok = false, error = "Không tìm thấy đơn." }) { StatusCode = 404 };

        if (!string.Equals(booking.Status, "Assigned", StringComparison.OrdinalIgnoreCase))
            return new JsonResult(new { ok = false, error = "Chỉ giao xe khi đơn đã được gán xe." });

        var snap = await HandoverVehicleState.ResolveAsync(api, booking);
        if (snap is null)
            return new JsonResult(new { ok = false, error = "Không lấy được thông tin xe." }) { StatusCode = 404 };

        var kmOk = snap.BlockReason is null && snap.CurrentKm is not null;
        return new JsonResult(new
        {
            ok = true,
            bookingId = booking.BookingId,
            vehicleId = snap.VehicleId,
            vehicle = snap.VehicleName,
            plate = snap.LicensePlate,
            currentKm = snap.CurrentKm,
            fuelLevel = snap.FuelLevel,
            requiresFuelInput = snap.RequiresFuelInput,
            canConfirm = kmOk && !snap.RequiresFuelInput,
            blockReason = snap.BlockReason,
            licence = await LicenceForHandoverAsync(booking)
        });
    }

    public async Task<IActionResult> OnPostHandoverAsync(int id, decimal? odometerKm, decimal? fuelLevel,
        string? exteriorCondition, string? technicalCondition, string? notes, bool originalLicenseChecked = false)
    {
        var denied = RequireRole(auth, "Dispatcher");
        if (denied is not null) return denied;

        var booking = await api.GetBookingAsync(id);
        if (booking is null) return ActionFail("Không tìm thấy đơn.");

        var snap = await HandoverVehicleState.ResolveAsync(api, booking);
        if (snap is null)
            return ActionFail("Không lấy được thông tin xe.");

        var (odo, fuel, err) = HandoverVehicleState.ResolveHandoverCondition(snap, fuelLevel);
        if (err is not null)
            return ActionFail(err);

        var condition = new VehicleConditionRequest
        {
            OdometerKm = odo,
            FuelLevel = fuel,
            ExteriorCondition = exteriorCondition,
            TechnicalCondition = technicalCondition,
            Notes = notes,
            OriginalLicenseChecked = originalLicenseChecked
        };

        var (data, error) = await api.HandoverBookingAsync(id, condition);
        if (data is null) return ActionFail(error ?? "Giao xe thất bại (SelfDrive).");
        return await ActionOkTripAsync(data);
    }

    /// <summary>
    /// With-driver trip: dispatcher records (or corrects after a dispute) the car before handover.
    /// The trip starts only when the driver confirms it in the app (plan1.md Phần A).
    /// </summary>
    public async Task<IActionResult> OnPostPreHandoverAsync(int id, decimal? odometerKm, decimal? fuelLevel,
        string? exteriorCondition, string? technicalCondition, string? notes)
    {
        var denied = RequireRole(auth, "Dispatcher");
        if (denied is not null) return denied;
        if (odometerKm is null) return ActionFail("Vui lòng nhập số km hợp lệ.");
        if (fuelLevel is null or < 0 or > 100) return ActionFail("Mức nhiên liệu phải từ 0 đến 100.");

        var (_, error) = await api.SavePreHandoverAsync(id, new VehicleConditionRequest
        {
            OdometerKm = odometerKm,
            FuelLevel = fuelLevel,
            ExteriorCondition = exteriorCondition,
            TechnicalCondition = technicalCondition,
            Notes = notes
        });
        if (error is not null) return ActionFail(error);
        var booking = await api.GetBookingAsync(id);
        return booking is null ? new JsonResult(new { ok = true }) : await ActionOkTripAsync(booking);
    }

    /// <summary>Dispatcher records an incident reported by phone (self-drive customer or the trip's driver).</summary>
    public async Task<IActionResult> OnPostReportIncidentAsync(int id, string? incidentType, string? description, DateTime? occurredAt)
    {
        var denied = RequireRole(auth, "Dispatcher");
        if (denied is not null) return denied;
        if (string.IsNullOrWhiteSpace(description)) return ActionFail("Vui lòng mô tả sự cố.");
        // The form sends Vietnam local time; the API stores UTC.
        DateTime? utc = occurredAt is DateTime local
            ? TimeZoneInfo.ConvertTimeToUtc(DateTime.SpecifyKind(local, DateTimeKind.Unspecified), UiDisplay.VietnamZone)
            : null;
        var (_, error) = await api.ReportIncidentAsDispatcherAsync(id, new CreateIncidentRequest(incidentType, description.Trim(), utc));
        if (error is not null) return ActionFail(error);
        var booking = await api.GetBookingAsync(id);
        return booking is null ? new JsonResult(new { ok = true }) : await ActionOkTripAsync(booking);
    }

    /// <summary>Dispatcher closes the settlement of a completed trip (extra fees + balance / refund).</summary>
    public async Task<IActionResult> OnPostSettleAsync(int id, decimal? extraFuel, decimal? damage, decimal? other,
        string? note, string? paymentMethod)
    {
        var denied = RequireRole(auth, "Dispatcher");
        if (denied is not null) return denied;
        if (new[] { extraFuel, damage, other }.Any(v => v is < 0)) return ActionFail("Phí nhập tay không được âm.");
        var (data, error) = await api.SettleBookingAsync(id, new SettleBookingRequest(extraFuel, damage, other, note, paymentMethod));
        if (error is not null || data is null) return ActionFail(error ?? "Không chốt được quyết toán.");
        return await ActionOkTripAsync(data);
    }

    /// <summary>C6 demo button "Giả lập trả trễ": warning + up to 3 replacement cars for the next trip.</summary>
    public async Task<IActionResult> OnPostSimulateLateAsync(int id, double hours)
    {
        var denied = RequireRole(auth, "Dispatcher");
        if (denied is not null) return denied;
        var (data, error) = await api.SimulateLateReturnAsync(id, hours);
        return data is null ? ActionFail(error ?? "Không giả lập được trả trễ.") : new JsonResult(new { ok = true, risk = data }, JsonOpts);
    }

    /// <summary>C6: trips already overdue right now (banner on the Trips page).</summary>
    public async Task<IActionResult> OnGetLateRisksAsync()
    {
        var denied = RequireRole(auth, "Dispatcher");
        if (denied is not null) return denied;
        return new JsonResult(new { ok = true, risks = await api.GetLateReturnRisksAsync() }, JsonOpts);
    }

    /// <summary>Free cars for a vehicle change (plan1.md Phần I): same type first, other types only when none.</summary>
    public async Task<IActionResult> OnGetVehicleChangeOptionsAsync(int id)
    {
        var denied = RequireRole(auth, "Dispatcher");
        if (denied is not null) return denied;
        var (data, error) = await api.GetVehicleChangeOptionsAsync(id);
        return data is null ? ActionFail(error ?? "Không tải được danh sách xe thay thế.") : new JsonResult(new { ok = true, options = data }, JsonOpts);
    }

    /// <summary>Dispatcher changes the car; Backend records the appendix with the dispatcher's name and notifies customer + driver.</summary>
    public async Task<IActionResult> OnPostChangeVehicleAsync(int id, int newVehicleId, string? reason, string? note,
        decimal? oldOdometerKm, decimal? oldFuelLevel, decimal? newOdometerKm, decimal? newFuelLevel, bool customerAgreed)
    {
        var denied = RequireRole(auth, "Dispatcher");
        if (denied is not null) return denied;
        if (newVehicleId <= 0) return ActionFail("Vui lòng chọn xe thay thế.");
        var (_, error) = await api.ChangeVehicleAsync(id, new ChangeVehicleRequest(
            newVehicleId, reason, note, oldOdometerKm, oldFuelLevel, newOdometerKm, newFuelLevel, customerAgreed));
        if (error is not null) return ActionFail(error);
        var booking = await api.GetBookingAsync(id);
        return booking is null ? new JsonResult(new { ok = true }) : await ActionOkTripAsync(booking);
    }

    /// <summary>Dispatcher marks the driver's dispute handled (after fixing the record); the driver is notified.</summary>
    public async Task<IActionResult> OnPostResolveDisputeAsync(int id, int disputeId, string? note)
    {
        var denied = RequireRole(auth, "Dispatcher");
        if (denied is not null) return denied;
        var (_, error) = await api.ResolveInspectionDisputeAsync(disputeId, note);
        if (error is not null) return ActionFail(error);
        var booking = await api.GetBookingAsync(id);
        return booking is null ? new JsonResult(new { ok = true }) : await ActionOkTripAsync(booking);
    }

    /// <summary>Dispatcher closes an open incident; Backend records who did it from the login token.</summary>
    public async Task<IActionResult> OnPostResolveIncidentAsync(int id, int incidentId, string? note)
    {
        var denied = RequireRole(auth, "Dispatcher");
        if (denied is not null) return denied;
        if (string.IsNullOrWhiteSpace(note))
            return ActionFail("Vui lòng ghi cách xử lý sự cố.");

        var (_, error) = await api.ResolveIncidentAsync(incidentId, note.Trim());
        if (error is not null) return ActionFail(error);

        var booking = await api.GetBookingAsync(id);
        return booking is null
            ? new JsonResult(new { ok = true })
            : await ActionOkTripAsync(booking);
    }

    public async Task<IActionResult> OnGetReturnInfoAsync(int id)
    {
        var denied = RequireRole(auth, "Dispatcher");
        if (denied is not null) return denied;

        var booking = await api.GetBookingAsync(id);
        if (booking is null)
            return new JsonResult(new { ok = false, error = "Không tìm thấy đơn." }) { StatusCode = 404 };

        var (info, error) = await ReturnVehicleContext.LoadAsync(api, booking);
        if (info is null)
            return new JsonResult(new { ok = false, error = error ?? "Không thể tải dữ liệu trả xe." });

        return new JsonResult(new
        {
            ok = true,
            bookingId = booking.BookingId,
            vehicleId = info.VehicleId,
            vehicle = info.VehicleName,
            plate = info.LicensePlate,
            handoverOdometerKm = info.HandoverOdometerKm
        });
    }

    public async Task<IActionResult> OnPostCompleteAsync(int id, decimal? odometerKm, decimal? fuelLevel,
        string? exteriorCondition, string? technicalCondition, string? notes,
        string? damageItems, decimal? damageEstimate, string? damageNote, string? leftItems)
    {
        var denied = RequireRole(auth, "Dispatcher");
        if (denied is not null) return denied;

        var booking = await api.GetBookingAsync(id);
        if (booking is null) return ActionFail("Không tìm thấy đơn.");

        var (odo, fuel, err) = ReturnVehicleContext.ValidateInput(odometerKm, fuelLevel);
        if (err is not null)
            return ActionFail(err);

        var condition = new VehicleConditionRequest
        {
            OdometerKm = odo,
            FuelLevel = fuel,
            ExteriorCondition = exteriorCondition,
            TechnicalCondition = technicalCondition,
            Notes = notes,
            // C8: comma-separated codes from the checkboxes.
            DamageItems = string.IsNullOrWhiteSpace(damageItems)
                ? null
                : damageItems.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList(),
            DamageEstimate = damageEstimate,
            DamageNote = damageNote,
            LeftItems = leftItems
        };

        var (data, error) = await api.CompleteSelfDriveAsync(id, condition);
        if (data is null) return ActionFail(error ?? "Tiếp nhận trả xe thất bại.");
        return await ActionOkTripAsync(data);
    }

    private async Task<(object Payload, string? Error)> LoadBootstrapAsync()
    {
        try
        {
            var bookingsTask = api.GetBookingsAsync();
            var incidentsTask = api.GetDispatchIncidentsAsync();
            var inspectionsTask = api.GetDispatchInspectionsAsync();
            var fleetTask = api.GetFleetStatusAsync();
            var driversTask = api.GetDriversAsync(null);
            var disputesTask = api.GetInspectionDisputesAsync(null, "Open");

            await Task.WhenAll(bookingsTask, incidentsTask, inspectionsTask, fleetTask, driversTask, disputesTask);
            var openDisputes = (await disputesTask)
                .GroupBy(d => d.BookingId)
                .ToDictionary(g => g.Key, g => g.First());

            var bookings = await bookingsTask;
            var (incidents, incErr) = await incidentsTask;
            var (inspections, inspErr) = await inspectionsTask;
            var (fleet, fleetErr) = await fleetTask;
            var drivers = await driversTask;

            var inspectionsByBooking = inspections
                .GroupBy(i => i.BookingId)
                .ToDictionary(g => g.Key, g => (IReadOnlyList<VehicleInspectionResponse>)g.ToList());

            var openIncidents = incidents
                .Where(i => string.Equals(i.Status, "Open", StringComparison.OrdinalIgnoreCase))
                .GroupBy(i => i.BookingId)
                .ToDictionary(g => g.Key, g => g.OrderByDescending(x => x.OccurredAt).First());

            // C8: open "ReturnDamage" incidents carry the draft compensation the settlement form pre-fills.
            var damageDraft = incidents
                .Where(i => i.IncidentType == "ReturnDamage" && i.EstimatedCost is > 0)
                .GroupBy(i => i.BookingId)
                .ToDictionary(g => g.Key, g => g.Sum(x => x.EstimatedCost!.Value));

            var fleetDrivers = (fleet?.Drivers ?? [])
                .ToDictionary(d => d.DriverId, d => d);

            var fuelByVehicle = inspections
                .Where(i => i.FuelLevel is >= 0 and <= 100)
                .GroupBy(i => i.VehicleId)
                .ToDictionary(
                    g => g.Key,
                    g => HandoverVehicleState.FindLatestFuel(g.ToList(), g.Key));

            var trips = bookings
                .Where(TripsUi.IsOperational)
                .OrderByDescending(b => b.StartDate)
                .Select(b =>
                {
                    inspectionsByBooking.TryGetValue(b.BookingId, out var insp);
                    openIncidents.TryGetValue(b.BookingId, out var inc);
                    DispatchDriverStatusResponse? fd = null;
                    if (b.Assignment is not null)
                        fleetDrivers.TryGetValue(b.Assignment.DriverId, out fd);
                    var vid = b.AssignedVehicle?.VehicleId ?? b.Assignment?.VehicleId;
                    decimal? lastFuel = null;
                    if (vid is int vehicleId)
                        fuelByVehicle.TryGetValue(vehicleId, out lastFuel);
                    openDisputes.TryGetValue(b.BookingId, out var dispute);
                    damageDraft.TryGetValue(b.BookingId, out var draft);
                    return TripsUi.ToTripRow(b, insp ?? [], inc, fd, lastFuel, dispute, draft);
                })
                .Cast<object>()
                .ToList();

            var driverPanel = (fleet?.Drivers ?? [])
                .Where(d => d.IsActive)
                .OrderByDescending(d => string.Equals(d.DriverStatus, "Busy", StringComparison.OrdinalIgnoreCase))
                .Take(8)
                .Select(TripsUi.ToDriverPanelRow)
                .Cast<object>()
                .ToList();

            if (driverPanel.Count == 0)
            {
                driverPanel = drivers
                    .Take(8)
                    .Select(d => (object)new
                    {
                        id = d.DriverId,
                        name = d.FullName,
                        status = d.Status,
                        isActive = true,
                        plate = (string?)null,
                        bookingId = (int?)null,
                        rentalMode = (string?)null,
                        start = (string?)null,
                        end = (string?)null
                    })
                    .ToList();
            }

            var warnings = new List<string>();
            if (incErr is not null) warnings.Add("Incidents: " + incErr);
            if (inspErr is not null) warnings.Add("Inspections: " + inspErr);
            if (fleetErr is not null) warnings.Add("Fleet: " + fleetErr);

            object payload = new
            {
                trips,
                drivers = driverPanel,
                metrics = ComputeMetrics(trips),
                missingApis = new[]
                {
                    "Dispatcher WithDriver complete/return (chỉ SelfDrive: POST /api/dispatch/bookings/{id}/complete)",
                    "Live GPS / map pins (không có endpoint)"
                },
                warnings
            };
            return (payload, null);
        }
        catch (Exception ex)
        {
            return (new { trips = Array.Empty<object>(), drivers = Array.Empty<object>(), metrics = new { } },
                "Không tải được vận hành chuyến: " + ex.Message);
        }
    }

    private void ApplyMetrics(object payload)
    {
        try
        {
            var doc = JsonSerializer.SerializeToDocument(payload, JsonOpts);
            if (!doc.RootElement.TryGetProperty("metrics", out var m)) return;
            MetricToday = GetInt(m, "today");
            MetricWaiting = GetInt(m, "waiting");
            MetricInProgress = GetInt(m, "inProgress");
            MetricIncidents = GetInt(m, "incidents");
            MetricSettlement = GetInt(m, "settlement");
        }
        catch { /* zeros */ }
    }

    private static int GetInt(JsonElement m, string name)
        => m.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.Number ? v.GetInt32() : 0;

    private static object ComputeMetrics(List<object> trips)
    {
        // Round-trip via JSON to read anonymous status fields without dynamic.
        var json = JsonSerializer.Serialize(trips, JsonOpts);
        using var doc = JsonDocument.Parse(json);
        var today = DateTime.Today;
        int nToday = 0, waiting = 0, inProg = 0, incidents = 0, settle = 0;
        foreach (var el in doc.RootElement.EnumerateArray())
        {
            var status = el.TryGetProperty("status", out var s) ? s.GetString() ?? "" : "";
            var startIso = el.TryGetProperty("startIso", out var si) ? si.GetString() : null;
            if (DateTime.TryParse(startIso, out var start) && start.Date == today) nToday++;
            if (status is "waitingHandover") waiting++;
            if (status is "inProgress" or "handedOver" or "accepted") inProg++;
            if (status is "incident") incidents++;
            if (el.TryGetProperty("settlement", out var st) && st.GetString() == "pending") settle++;
        }
        return new
        {
            today = nToday,
            waiting,
            inProgress = inProg,
            incidents,
            settlement = settle
        };
    }

    private async Task<IActionResult> ActionOkTripAsync(BookingResponse data)
    {
        var (inspections, _) = await api.GetDispatchInspectionsAsync(data.BookingId);
        if (inspections.Count == 0)
            inspections = await api.GetBookingInspectionsAsync(data.BookingId);
        var (incidents, _) = await api.GetDispatchIncidentsAsync(data.BookingId);
        var open = incidents.FirstOrDefault(i =>
            string.Equals(i.Status, "Open", StringComparison.OrdinalIgnoreCase));
        var dispute = (await api.GetInspectionDisputesAsync(data.BookingId, "Open")).FirstOrDefault();
        return new JsonResult(new
        {
            ok = true,
            trip = TripsUi.ToTripRow(data, inspections, open, null, null, dispute)
        });
    }

    private static IActionResult ActionFail(string error) =>
        new JsonResult(new { ok = false, error });
}
