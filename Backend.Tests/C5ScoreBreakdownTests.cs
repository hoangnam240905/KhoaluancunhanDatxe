using Backend.DTOs.Recommendations;
using Backend.Options;
using Backend.Services.Recommendation;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace Backend.Tests;

/// <summary>Council review 2026-12-05, item C5: every recommended car carries its V7 score parts.</summary>
public class C5ScoreBreakdownTests
{
    [Fact]
    public async Task Score_parts_from_python_reach_each_recommendation()
    {
        using var iso = new IsolatedCarRentalDb();
        var python = new BreakdownPython();
        var service = new RecommendationMappingService(iso.Db, python,
            Microsoft.Extensions.Options.Options.Create(new RecommendationServiceOptions()),
            new V7CarIdVehicleMapStore(), NullLogger<RecommendationMappingService>.Instance);

        var result = await service.GetRecommendationsForCustomerAsync(3, topK: 5);

        var vios = Assert.Single(result.Recommendations);
        Assert.Equal(0.50, vios.TextSimilarity);
        Assert.Equal(0.75, vios.StructuredSimilarity);
        Assert.Equal(0.25, vios.MlSegmentProbability);
        // 0.4·0.50 + 0.4·0.75 + 0.2·0.25 = 0.55
        Assert.Equal(0.55, vios.V7Score!.Value, 6);
        Assert.Equal(0.55, vios.Score, 6);
    }

    private sealed class BreakdownPython : IRecommendationService
    {
        public Task<(PythonRecommendationResponse? Data, string? Error, int StatusCode)> GetRecommendationsAsync(
            PythonRecommendationRequest request, CancellationToken cancellationToken = default)
        {
            var item = new PythonRecommendationItem(
                CarId: "car_vios", Make: "Toyota", Model: "Vios", Segment: "Sedan", Seats: 5,
                TextSimilarity: 0.50, StructuredSimilarity: 0.75, MlSegmentProbability: 0.25,
                FinalScore: 0.55, V7Score: 0.55, HistoryAffinity: 0);
            return Task.FromResult<(PythonRecommendationResponse?, string?, int)>(
                (new PythonRecommendationResponse(true, "Sedan", [item], 1), null, StatusCodes.Status200OK));
        }
    }
}
