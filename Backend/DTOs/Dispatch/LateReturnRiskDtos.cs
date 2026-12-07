namespace Backend.DTOs.Dispatch;

/// <summary>Body of POST /api/dispatch/bookings/{id}/simulate-late-return (demo, nothing is saved).</summary>
public record SimulateLateReturnRequest(double Hours = 1);

/// <summary>
/// Council review C6: a trip that comes back (or would come back) late, and the next trips it pushes inside the
/// 2-hour technical buffer, each with up to 3 replacement cars (vehicle clash) or drivers (driver clash).
/// </summary>
public record LateReturnRiskResponse(
    int BookingId,
    string RentalMode,
    int? VehicleId,
    string? VehicleLabel,
    int? DriverId,
    string? DriverName,
    DateTime PlannedEnd,
    DateTime ExpectedReturn,
    int LateHours,
    bool Simulated,
    decimal? EstimatedLateFee,
    string? LateFeeText,
    IReadOnlyList<LateReturnAffectedTrip> Affected,
    string Message);

public record LateReturnAffectedTrip(
    int BookingId,
    // "Vehicle" = same car, "Driver" = same driver
    string ClashWith,
    DateTime StartDate,
    DateTime EndDate,
    string? CustomerName,
    // Hours between the expected return and the next trip's start (negative = starts before the car is back).
    double GapHours,
    IReadOnlyList<ReplacementVehicle> ReplacementVehicles,
    IReadOnlyList<ReplacementDriver> ReplacementDrivers);

public record ReplacementVehicle(int VehicleId, string Brand, string Model, string LicensePlate, string? TypeName);

public record ReplacementDriver(int DriverId, string FullName, string? LicenseClass);
