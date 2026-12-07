using Backend.DTOs.Recommendations;

namespace Backend.Services.Recommendation;

/// <summary>
/// Step 3 orchestrator: Customer (SQLite) → V7 profile → Python /recommend → map car_id → Vehicle (SQLite).
/// No frontend API; no RecommendationLogs writes.
/// </summary>
public interface IRecommendationMappingService
{
    /// <summary>Builds a V7 profile from a Customer entity already loaded from SQLite.</summary>
    CustomerV7Profile BuildV7Profile(Entities.Customer customer, DateOnly? asOf = null);

    /// <summary>
    /// Loads Customer by id, calls V7, maps car_id → Vehicle.
    /// Preserves Python ranking order. May return fewer than topK if some car_ids cannot map.
    /// When both rental dates are given (council review C3) only cars free for the whole window are
    /// returned: no overlapping occupying booking (technical buffer included), not Inactive/Maintenance,
    /// no maintenance lock. V7 is then asked for a bigger candidate pool so Top-K stays full.
    /// </summary>
    Task<RecommendationResultDto> GetRecommendationsForCustomerAsync(
        int customerId,
        int topK,
        DateTime? startDate = null,
        DateTime? endDate = null,
        CancellationToken cancellationToken = default);
}
