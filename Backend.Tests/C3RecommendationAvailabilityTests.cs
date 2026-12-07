using Backend.Constants;
using Backend.DTOs.Bookings;
using Backend.DTOs.Payments;
using Backend.DTOs.Recommendations;
using Backend.Options;
using Backend.Services;
using Backend.Services.Recommendation;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace Backend.Tests;

/// <summary>
/// Council review 2026-12-05, item C3: with rental dates the V7 recommendation list only shows cars that can be
/// booked for that window. Seed fleet: 1 Vios, 2 Accent (4 chỗ), 3 Fortuner, 4 Everest (7 chỗ), 5 Solati (16 chỗ),
/// 6 Transit (Maintenance).
/// </summary>
public class C3RecommendationAvailabilityTests
{
    private const int Customer = 3;
    private static readonly DateTime Start = DateTime.Today.AddDays(40).AddHours(8);
    private static readonly DateTime End = Start.AddDays(2);

    private static readonly (string, string, string, int, double)[] FiveCars =
    [
        ("car_fortuner", "Toyota", "Fortuner", 7, 0.95),
        ("car_vios", "Toyota", "Vios", 5, 0.90),
        ("car_everest", "Ford", "Everest", 7, 0.85),
        ("car_accent", "Hyundai", "Accent", 5, 0.80),
        ("car_transit", "Ford", "Transit", 9, 0.75),
    ];

    [Fact]
    public async Task T01_car_with_deposit_hold_in_window_is_not_recommended()
    {
        using var iso = Setup();
        await HoldFortunerAsync(iso, Start, End);
        var python = new FixedPython(FiveCars);

        var result = await Mapping(iso, python).GetRecommendationsForCustomerAsync(Customer, 5, Start, End);

        Assert.True(result.Success, result.Reason);
        Assert.True(result.AvailabilityFiltered);
        Assert.DoesNotContain(result.Recommendations, r => r.VehicleId == 3);           // held Fortuner
        Assert.DoesNotContain(result.Recommendations, r => r.VehicleId == 6);           // Transit in Maintenance
        Assert.Equal(["Vios", "Everest", "Accent"], result.Recommendations.Select(r => r.Model)); // V7 order kept
        Assert.Equal(2, result.BusyFilteredCount);
    }

    [Fact]
    public async Task T01_same_car_is_recommended_for_a_window_that_does_not_overlap()
    {
        using var iso = Setup();
        await HoldFortunerAsync(iso, Start, End);
        var python = new FixedPython(FiveCars);

        var later = End.AddDays(5);
        var result = await Mapping(iso, python).GetRecommendationsForCustomerAsync(Customer, 5, later, later.AddDays(1));

        Assert.Equal("Fortuner", result.Recommendations[0].Model);
        Assert.Equal(1, result.BusyFilteredCount); // only the Maintenance Transit
    }

    [Fact]
    public async Task T02_dates_ask_v7_for_the_wide_pool_so_top_k_stays_full()
    {
        using var iso = Setup();
        await HoldFortunerAsync(iso, Start, End);
        var python = new FixedPython(FiveCars);

        var result = await Mapping(iso, python).GetRecommendationsForCustomerAsync(Customer, 2, Start, End);

        Assert.Equal(RecommendationMappingService.MaxPythonTopK, python.LastTopK);
        Assert.Equal(["Vios", "Everest"], result.Recommendations.Select(r => r.Model)); // 2 free cars, busy #1 skipped
    }

    [Fact]
    public async Task T02_without_dates_behaviour_is_unchanged()
    {
        using var iso = Setup();
        await HoldFortunerAsync(iso, Start, End);
        var python = new FixedPython(FiveCars);

        var result = await Mapping(iso, python).GetRecommendationsForCustomerAsync(Customer, topK: 5);

        Assert.Equal(5, python.LastTopK);
        Assert.False(result.AvailabilityFiltered);
        Assert.Equal(0, result.BusyFilteredCount);
        Assert.Equal("Fortuner", result.Recommendations[0].Model); // busy car still listed when no dates are given
    }

    [Fact]
    public async Task All_candidates_busy_gives_empty_list_with_reason()
    {
        using var iso = Setup();
        await HoldFortunerAsync(iso, Start, End);
        var python = new FixedPython(("car_fortuner", "Toyota", "Fortuner", 7, 0.95));

        var result = await Mapping(iso, python).GetRecommendationsForCustomerAsync(Customer, 5, Start, End);

        Assert.True(result.Success);
        Assert.Empty(result.Recommendations);
        Assert.Contains("đổi ngày", result.Reason);
    }

    [Theory]
    [InlineData(true, false)]
    [InlineData(false, true)]
    public async Task Only_one_date_is_bad_request(bool withStart, bool withEnd)
    {
        using var iso = Setup();
        var result = await Mapping(iso, new FixedPython(FiveCars)).GetRecommendationsForCustomerAsync(
            Customer, 5, withStart ? Start : null, withEnd ? End : null);
        Assert.Equal(StatusCodes.Status400BadRequest, result.StatusCode);
    }

    [Fact]
    public async Task End_before_start_is_bad_request()
    {
        using var iso = Setup();
        var result = await Mapping(iso, new FixedPython(FiveCars)).GetRecommendationsForCustomerAsync(Customer, 5, End, Start);
        Assert.Equal(StatusCodes.Status400BadRequest, result.StatusCode);
    }

    // ---------- helpers ----------

    private static IsolatedCarRentalDb Setup()
    {
        var iso = new IsolatedCarRentalDb();
        foreach (var id in new[] { 1, 2, 3, 4, 5 })
        {
            iso.Db.Vehicles.Find(id)!.Status = VehicleStatuses.Available;
            var km = iso.Db.Vehicles.Find(id)!.CurrentKm;
            iso.SetLastCompletedMaintenance(id, DateTime.UtcNow.AddDays(-10), km - 100);
        }
        iso.Db.SaveChanges();
        return iso;
    }

    /// <summary>Another booking pays the deposit for Fortuner (#3) → the car is held for that window.</summary>
    private static async Task HoldFortunerAsync(IsolatedCarRentalDb iso, DateTime start, DateTime end)
    {
        var bookings = new BookingService(iso.Db, new PricingService());
        var created = await bookings.CreateBookingAsync(Customer, new CreateBookingRequest(
            2, "A", "B", null, null, null, null, start, end, 20, null, RentalModes.WithDriver, 3));
        Assert.NotNull(created);
        await iso.ConfirmBookingAsync(created!.BookingId);
        var (_, error, status) = await new PaymentService(iso.Db, new ScheduleConflictService(iso.Db))
            .CreateAsync(Customer, new CreatePaymentRequest(created.BookingId, PaymentTypes.Deposit, PaymentMethods.Cash));
        Assert.True(status == 201, error);
        iso.Db.ChangeTracker.Clear();
    }

    private static RecommendationMappingService Mapping(IsolatedCarRentalDb iso, IRecommendationService python)
        => new(iso.Db, python,
            Microsoft.Extensions.Options.Options.Create(new RecommendationServiceOptions()),
            new V7CarIdVehicleMapStore(),
            NullLogger<RecommendationMappingService>.Instance);

    private sealed class FixedPython(params (string CarId, string Make, string Model, int Seats, double Score)[] rows)
        : IRecommendationService
    {
        public int LastTopK { get; private set; }

        public Task<(PythonRecommendationResponse? Data, string? Error, int StatusCode)> GetRecommendationsAsync(
            PythonRecommendationRequest request, CancellationToken cancellationToken = default)
        {
            LastTopK = request.TopK;
            var items = rows.Take(request.TopK).Select(r => new PythonRecommendationItem(
                CarId: r.CarId, Make: r.Make, Model: r.Model, Segment: "Sedan", Seats: r.Seats, FinalScore: r.Score)).ToList();
            return Task.FromResult<(PythonRecommendationResponse?, string?, int)>(
                (new PythonRecommendationResponse(true, "Sedan", items, 1), null, StatusCodes.Status200OK));
        }
    }
}
