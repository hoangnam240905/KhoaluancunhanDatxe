using Backend.Constants;
using Backend.Data;
using Backend.DTOs.Recommendations;
using Backend.Entities;
using Backend.Options;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Backend.Services.Recommendation;

/// <summary>
/// Step 3: read Customer/Vehicle from SQLite, call V7 Python, map car_id → Vehicle.
/// Read-only against Customer/Vehicle. RecommendationLogs are written by the API layer (Step 4.5).
/// </summary>
public class RecommendationMappingService(
    CarRentalDbContext db,
    IRecommendationService recommendationService,
    IOptions<RecommendationServiceOptions> options,
    V7CarIdVehicleMapStore carIdMapStore,
    ILogger<RecommendationMappingService> logger) : IRecommendationMappingService
{
    public const int MinTopK = 1;
    public const int MaxTopK = 10;

    private readonly RecommendationServiceOptions _options = options.Value;

    public CustomerV7Profile BuildV7Profile(Customer customer, DateOnly? asOf = null)
        => CustomerV7ProfileBuilder.Build(customer, _options, asOf);

    private IReadOnlyDictionary<string, int> EffectiveCarIdMap()
    {
        var map = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        if (_options.CarIdToVehicleId is { Count: > 0 })
        {
            foreach (var (k, v) in _options.CarIdToVehicleId)
                map[k] = v;
        }

        carIdMapStore.MergeInto(map);
        return map;
    }

    public async Task<RecommendationResultDto> GetRecommendationsForCustomerAsync(
        int customerId,
        int topK,
        DateTime? startDate = null,
        DateTime? endDate = null,
        CancellationToken cancellationToken = default)
    {
        if (topK is < MinTopK or > MaxTopK)
            return BadRequest(customerId, $"topK phải từ {MinTopK} đến {MaxTopK}.");

        if (startDate.HasValue != endDate.HasValue)
            return BadRequest(customerId, "Cần gửi đủ cả ngày nhận (startDate) và ngày trả (endDate).");
        if (startDate is DateTime s && endDate is DateTime e && e <= s)
            return BadRequest(customerId, "Ngày trả phải sau ngày nhận.");
        var window = startDate is DateTime ws && endDate is DateTime we ? (Start: ws, End: we) : ((DateTime Start, DateTime End)?)null;

        var customer = await db.Customers
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.CustomerId == customerId, cancellationToken);

        if (customer is null)
        {
            logger.LogWarning("Recommendation requested for missing CustomerId {CustomerId}.", customerId);
            return new RecommendationResultDto(
                Success: false,
                CustomerId: customerId,
                PredictedSegment: null,
                Recommendations: [],
                Reason: "Không tìm thấy khách hàng.",
                StatusCode: StatusCodes.Status404NotFound);
        }

        var profile = BuildV7Profile(customer);
        var carIdMap = EffectiveCarIdMap();
        var history = await RentalHistoryBuilder.BuildAsync(
            db, customerId, RentalHistoryBuilder.Reverse(carIdMap), _options, DateTime.UtcNow, cancellationToken);
        // Party size known -> ask V7 for a larger candidate pool so cars with enough seats can be
        // ranked first even when V7's own Top-K is full of smaller cars.
        int? partySize = customer.FamilySize is > 0 ? customer.FamilySize : null;
        // Rental dates known -> busy cars will be dropped, so take the widest pool to keep Top-K full.
        var poolSize = window is not null
            ? MaxPythonTopK
            : partySize is null
                ? topK
                : Math.Clamp(_options.SeatCandidatePool, topK, MaxPythonTopK);
        // Cold-start: no history -> weight 0 -> Python returns the original V7 ranking.
        var pythonRequest = CustomerV7ProfileBuilder.ToPythonRequest(profile, poolSize) with
        {
            History = history.Count > 0 ? history : null,
            HistoryWeight = history.Count > 0 ? Math.Clamp(_options.HistoryWeight, 0, 1) : 0,
            SegmentRules = string.IsNullOrWhiteSpace(_options.SegmentRules) ? null : _options.SegmentRules
        };

        var (pythonData, pythonError, pythonStatus) =
            await recommendationService.GetRecommendationsAsync(pythonRequest, cancellationToken);

        if (pythonData is null)
        {
            logger.LogWarning(
                "V7 recommendation unavailable for CustomerId {CustomerId}: {Error} (status {Status}).",
                customerId, pythonError, pythonStatus);
            return new RecommendationResultDto(
                Success: false,
                CustomerId: customerId,
                PredictedSegment: null,
                Recommendations: [],
                Reason: pythonError ?? "Dịch vụ Recommendation V7 tạm thời không khả dụng.",
                StatusCode: pythonStatus);
        }

        // Load fleet once — Status is NOT used to filter (recommendation ≠ availability).
        var vehicles = await db.Vehicles
            .AsNoTracking()
            .Include(v => v.VehicleType)
            .ToListAsync(cancellationToken);

        var pythonItems = pythonData.Recommendations
            .Select(r => (
                CarId: r.CarId,
                Make: r.Make,
                Model: r.Model,
                Segment: r.Segment,
                Score: r.FinalScore))
            .ToList();
        var byCarId = pythonData.Recommendations
            .GroupBy(r => r.CarId, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);

        var lastMaintenance = await new MaintenanceAlertService(db).GetLastCompletedByVehicleAsync();
        var utcNow = DateTime.UtcNow;
        bool MaintenanceDue(Vehicle v)
        {
            lastMaintenance.TryGetValue(v.VehicleId, out var last);
            return MaintenanceAlertService.IsBlockedForNewSchedule(v, last, utcNow);
        }
        // C3: with rental dates, a car is offered only if it can really be booked for that window.
        var schedule = new ScheduleConflictService(db);
        var openMaintenance = window is null ? [] : await schedule.GetOpenMaintenanceVehicleIdsAsync();
        var busyFiltered = 0;
        async Task<bool> FreeInWindowAsync(Vehicle v)
        {
            if (window is not { } w)
                return true;
            var free = v.Status is not (VehicleStatuses.Inactive or VehicleStatuses.Maintenance)
                && !openMaintenance.Contains(v.VehicleId)
                && !MaintenanceDue(v)
                && !ScheduleConflictService.InspectionExpiresBefore(v, w.End)
                && !await schedule.HasVehicleConflictAsync(v.VehicleId, w.Start, w.End);
            return free;
        }
        bool? OverBudget(Vehicle v) => customer.TripBudgetPerDay is double budget && v.VehicleType is { } type
            ? type.PricePerDay > (decimal)budget
            : null;

        var map = VehicleCarIdMapper.MapRecommendations(
            pythonItems,
            vehicles,
            carIdMap,
            logger);

        // Preserve Python ranking order; drop duplicate VehicleId (keep first / highest rank).
        var seenVehicleIds = new HashSet<int>();
        var items = new List<RecommendationItemDto>();
        var duplicateVehicleCount = 0;
        foreach (var m in map.Mapped)
        {
            if (!seenVehicleIds.Add(m.VehicleId))
            {
                duplicateVehicleCount++;
                logger.LogWarning(
                    "Duplicate VehicleId {VehicleId} for car_id {CarId} — skipped (keep first ranking).",
                    m.VehicleId, m.CarId);
                continue;
            }

            if (!await FreeInWindowAsync(m.Vehicle))
            {
                busyFiltered++;
                continue;
            }

            var python = byCarId.GetValueOrDefault(m.CarId);
            // Physical seats from the V7 catalog; the DB type is coarser (V7VehicleSeeder files every
            // SUV/Crossover under "7 chỗ"). Cars outside the catalog fall back to the type's capacity.
            var seats = python?.Seats ?? m.Vehicle.VehicleType?.SeatCapacity;
            items.Add(new RecommendationItemDto(
                VehicleId: m.VehicleId,
                CarId: m.CarId,
                Brand: m.Vehicle.Brand,
                Model: m.Vehicle.Model,
                Segment: m.Segment,
                Score: m.Score,
                LicensePlate: m.Vehicle.LicensePlate,
                VehicleType: m.Vehicle.VehicleType?.TypeName,
                FuelType: m.Vehicle.FuelType,
                Transmission: m.Vehicle.Transmission,
                VehicleStatus: m.Vehicle.Status,
                HistoryAffinity: python?.HistoryAffinity,
                PricePerDay: m.Vehicle.VehicleType?.PricePerDay,
                // Hints only (nothing is filtered): budget, seats for the party, maintenance lock.
                OverBudget: OverBudget(m.Vehicle),
                Seats: seats,
                SeatsOk: partySize is int people ? seats >= people : null,
                MaintenanceDue: MaintenanceDue(m.Vehicle),
                TextSimilarity: python?.TextSimilarity,
                StructuredSimilarity: python?.StructuredSimilarity,
                MlSegmentProbability: python?.MlSegmentProbability,
                V7Score: python?.V7Score));
        }

        var v7Count = items.Count;
        if (partySize is int party)
        {
            // Seats first: every car that fits the party ranks above every car that does not
            // (stable — V7 order is kept inside each group). Cars that do not fit stay, at the bottom.
            items = items
                .Select((item, index) => (item, index))
                .OrderByDescending(x => x.item.SeatsOk == true)
                .ThenBy(x => x.index)
                .Select(x => x.item)
                .ToList();

            // V7's catalog stops at 7 seats: for bigger parties add real fleet vehicles that fit
            // (business rule, not V7 — flagged FromBusinessRule, no V7 score).
            if (!items.Any(i => i.SeatsOk == true))
            {
                var fitting = vehicles
                    .Where(v => v.VehicleType is not null
                        && v.VehicleType.SeatCapacity >= party
                        && v.Status is not (VehicleStatuses.Inactive or VehicleStatuses.Maintenance)
                        && !seenVehicleIds.Contains(v.VehicleId)
                        && !MaintenanceDue(v))
                    .OrderBy(v => v.VehicleType.SeatCapacity)
                    .ThenBy(v => v.VehicleType.PricePerDay)
                    .ThenBy(v => v.VehicleId)
                    .Select(v => new RecommendationItemDto(
                        VehicleId: v.VehicleId,
                        CarId: string.Empty,
                        Brand: v.Brand,
                        Model: v.Model,
                        Segment: v.VehicleType.TypeName,
                        Score: 0,
                        LicensePlate: v.LicensePlate,
                        VehicleType: v.VehicleType.TypeName,
                        FuelType: v.FuelType,
                        Transmission: v.Transmission,
                        VehicleStatus: v.Status,
                        PricePerDay: v.VehicleType.PricePerDay,
                        OverBudget: OverBudget(v),
                        Seats: v.VehicleType.SeatCapacity,
                        SeatsOk: true,
                        MaintenanceDue: false,
                        FromBusinessRule: true))
                    .ToList();
                if (window is not null)
                {
                    var byId = vehicles.ToDictionary(v => v.VehicleId);
                    var freeFitting = new List<RecommendationItemDto>();
                    foreach (var f in fitting)
                        if (await FreeInWindowAsync(byId[f.VehicleId]))
                            freeFitting.Add(f);
                    fitting = freeFitting;
                }
                items = fitting.Concat(items).ToList();
            }
        }
        items = items.Take(topK).ToList();

        string? reason = null;
        if (v7Count == 0 && busyFiltered > 0)
        {
            reason = $"Tất cả {busyFiltered} xe phù hợp đều đã có lịch trong khoảng thời gian này. Hãy thử đổi ngày thuê.";
        }
        else if (v7Count == 0)
        {
            reason =
                $"Không map được car_id nào sang Vehicle SQLite (unmapped={map.UnmappedCount}, ambiguous={map.AmbiguousCount}). " +
                "Mapping dùng Brand+Model (không dùng số sau car_). Cần bước data preparation riêng.";
            logger.LogWarning(
                "CustomerId {CustomerId}: all V7 recommendations unmapped. {Reason}",
                customerId, reason);
        }

        return new RecommendationResultDto(
            Success: true,
            CustomerId: customerId,
            PredictedSegment: pythonData.PredictedSegment,
            Recommendations: items,
            Reason: reason,
            StatusCode: StatusCodes.Status200OK,
            UnmappedCount: map.UnmappedCount,
            AmbiguousCount: map.AmbiguousCount,
            DuplicateVehicleCount: duplicateVehicleCount,
            PartySize: partySize,
            CandidateCount: pythonData.Recommendations.Count,
            MappedCount: v7Count,
            AvailabilityFiltered: window is not null,
            BusyFilteredCount: busyFiltered);
    }

    private static RecommendationResultDto BadRequest(int customerId, string reason)
        => new(
            Success: false,
            CustomerId: customerId,
            PredictedSegment: null,
            Recommendations: [],
            Reason: reason,
            StatusCode: StatusCodes.Status400BadRequest);

    /// <summary>V7 Python accepts top_k up to 50.</summary>
    public const int MaxPythonTopK = 50;
}
