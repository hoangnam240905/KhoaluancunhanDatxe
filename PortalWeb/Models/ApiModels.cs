using System.Text.Json.Serialization;

namespace PortalWeb.Models;

public record LoginRequest(string Email, string Password);
public record RegisterCustomerRequest(string Email, string Password, string FullName, string? Phone, string? Address, string? IdNumber, DateOnly? DateOfBirth, string? ConfirmPassword = null);
public record AuthResponse(string Token, int UserId, string Email, string FullName, string Role, DateTime ExpiresAt);
public record RegisterPendingResponse(string Email, string Message, bool RequiresVerification);
public record VerifyEmailRequest(string Email, string Otp);
public record ResendVerificationRequest(string Email);
public record ForgotPasswordRequest(string Email);
public record ResetPasswordRequest(string Email, string Otp, string NewPassword, string? ConfirmPassword);
public record UserProfileResponse(int UserId, string Email, string FullName, string? Phone, string Role);

/// <summary>Step 4.4: Customer self-profile including V7 recommendation fields.</summary>
public record CustomerProfileResponse(
    int CustomerId,
    string Email,
    string FullName,
    string? Phone,
    string? Address,
    DateOnly? DateOfBirth,
    int? NumberOfChildren,
    int? FamilySize,
    string? IncomeRange,
    string? CityType,
    double? CommuteKmPerDay,
    int? AnnualMileage,
    string? RentalPurpose,
    double? BudgetMin,
    double? BudgetMax,
    string? PreferredVehicleType,
    string? PreferredFuelType,
    string? PreferredTransmission,
    int? PreferredSeats,
    string? PreferencesText,
    double? TripBudgetPerDay = null);

public record UpdateCustomerProfileRequest(
    DateOnly? DateOfBirth,
    int? NumberOfChildren,
    int? FamilySize,
    string? IncomeRange,
    string? CityType,
    double? CommuteKmPerDay,
    int? AnnualMileage,
    string? RentalPurpose,
    double? BudgetMin,
    double? BudgetMax,
    string? PreferredVehicleType = null,
    string? PreferredFuelType = null,
    string? PreferredTransmission = null,
    int? PreferredSeats = null,
    string? PreferencesText = null,
    string? Address = null,
    double? TripBudgetPerDay = null);
public record MessageResponse(string Message);
public record ApiError(string Message);

public record VehicleTypeResponse(int TypeId, string TypeName, int SeatCapacity, decimal PricePerDay, decimal PricePerKm, string? Description, string? ImageUrl);
public record AdminVehicleTypeResponse(
    int TypeId, string TypeName, int SeatCapacity,
    decimal PricePerDay, decimal PricePerKm, decimal DriverFeePerDay,
    decimal SelfDrivePricePerDay, decimal SelfDriveIncludedKmPerDay, decimal SelfDriveExtraKmPrice,
    decimal WithDriverDepositAmount, decimal SelfDriveDepositAmount,
    string? Description, string? ImageUrl, bool IsActive, string? MinLicenseClass = null);
public record UpdateVehicleTypePricingRequest(
    decimal PricePerDay, decimal PricePerKm, decimal DriverFeePerDay,
    decimal SelfDrivePricePerDay, decimal SelfDriveIncludedKmPerDay, decimal SelfDriveExtraKmPrice,
    decimal WithDriverDepositAmount, decimal SelfDriveDepositAmount, string? MinLicenseClass = null);
public record VehicleTypeRecommendationResponse(
    int VehicleTypeId, string TypeName, decimal Score, decimal AvgRating, decimal PricePerDay, int AvailableCount);
public record VehicleResponse(
    int VehicleId, int TypeId, string TypeName, string LicensePlate, string Brand, string Model, int Year,
    string? Color, string Status, int CurrentKm,
    string? RegistrationNumber = null, DateOnly? RegistrationExpiryDate = null,
    DateOnly? InspectionExpiryDate = null, DateOnly? InsuranceExpiryDate = null,
    int SeatCapacity = 0, decimal PricePerDay = 0, string? PrimaryImageUrl = null);
public record VehicleBusyPeriodResponse(DateTime StartDate, DateTime EndDate);
public record MaintenanceRecordResponse(
    int MaintenanceId, int VehicleId, string MaintenanceType, DateTime ScheduledDate, DateTime? CompletedDate,
    int? OdometerAtMaintenance, decimal? Cost, string? Notes, DateTime CreatedAt,
    int? ScheduledOdometer = null, DateTime? NextMaintenanceDate = null, int? NextMaintenanceOdometer = null,
    string? CreatedByName = null, string? CreatedByRole = null, string? CompletedByName = null, string? CompletedByRole = null);
public record CreateMaintenanceRequest(
    string MaintenanceType, DateTime ScheduledDate, DateTime? CompletedDate, int? OdometerAtMaintenance, decimal? Cost, string? Notes);
public record CompleteMaintenanceRequest(int? OdometerAtMaintenance);
public record MaintenanceAlertResponse(
    int VehicleId, string LicensePlate, int? KmSinceLastMaintenance, int DaysSinceLastMaintenance, string Reason);
public record VehicleOperationalProfileResponse(
    VehicleResponse Vehicle,
    int SeatCapacity,
    int CurrentKm,
    decimal? LatestFuelLevel,
    DateTime? LastOperationalUpdateAt,
    string? LatestExteriorCondition,
    string? LatestTechnicalCondition,
    string? LatestNotes,
    VehicleInspectionResponse? LatestHandover,
    VehicleInspectionResponse? LatestReturn,
    VehicleInspectionResponse? LatestInspection,
    decimal? ActualKm,
    MaintenanceRecordResponse? LatestMaintenance,
    MaintenanceRecordResponse? OpenMaintenance,
    bool HasOpenMaintenance,
    string MaintenanceStatus,
    string MaintenanceStatusLabel,
    string? MaintenanceAlertReason,
    IReadOnlyList<VehicleInspectionResponse>? RecentInspections);
public record DashboardRange(DateTime From, DateTime To, bool DefaultRangeApplied, string TimeRangeNote, string SnapshotNote);
public record DashboardSummary(
    int TotalBookings, int CompletedBookings, int CancelledBookings, decimal DepositPaidAmount, string DepositPaidLabel,
    decimal? DepositPaidChangePercent = null, decimal? BookingsChangePercent = null);
public record DashboardDriverTrips(int Assigned, int Accepted, int InProgress, int Completed, int Cancelled);
public record DashboardBookings(int Total, int Pending, int Confirmed, int Assigned, int InProgress, int Completed, int Cancelled, DashboardDriverTrips DriverTrips);
public record DashboardPayments(int PaidDepositCount, int PendingDepositCount, int FailedDepositCount, decimal DepositPaidAmount, string AmountLabel, string MetricNote);
public record DashboardVehicles(int Total, int Available, int Rented, int Maintenance, int Inactive, string SnapshotNote);
public record DashboardDriverRow(int DriverId, string FullName, int CompletedAssignments, int CancelledAssignments, int IncidentCount, decimal? AverageReviewRating, decimal? AssignmentCompletionRate);
public record DashboardDrivers(int Total, int Available, int Busy, int Offline, string SnapshotNote, IReadOnlyList<DashboardDriverRow> Performance);
public record DashboardTopVehicle(int VehicleId, string LicensePlate, string Brand, string Model, int CompletedCount,
    decimal RentalAmount = 0, decimal AdjustmentAmount = 0, decimal TotalAmount = 0, decimal? AverageRating = null, int ReviewCount = 0, int OutlierTrips = 0);
public record DashboardRevenueSummary(int CompletedTrips, decimal RentalAmount, decimal AdjustmentAmount, decimal TotalAmount,
    decimal DepositPaidAmount, int OutlierTrips, decimal? RentalChangePercent, string Note);
public record DashboardHeatCell(int DayOfWeek, int Hour, int Count);
public record DashboardHeatmap(IReadOnlyList<DashboardHeatCell> Cells, int Max, int Total, string Note);
public record DashboardLatestReview(int ReviewId, int BookingId, int Rating, string? Comment, string VehicleLabel,
    string CustomerName, string DriverName, DateTime CreatedAt);
public record DashboardReviews(decimal? AverageRating, int Count, IReadOnlyList<DashboardLatestReview> Latest);
public record DashboardMaintenance(int AlertCount, IReadOnlyList<MaintenanceAlertResponse> Alerts);
public record DashboardRecommendation(int TotalBookings, int RecommendedBookings, decimal? AttributionShare, int RecommendedCompletedBookings, decimal? AverageRatingRecommendedReviewed, string MetricNote);
public record DashboardRevenuePoint(string Label, int Year, int Month, decimal Amount);
public record DashboardRecentBooking(int BookingId, string CustomerName, string VehicleLabel, DateTime StartDate, string Status, decimal TotalAmount);
public record DashboardUpcomingPickup(int BookingId, string CustomerName, string VehicleLabel, DateTime StartDate, string Status);
public record DashboardResponse(
    DashboardRange Range, DashboardSummary Summary, DashboardBookings Bookings, DashboardPayments Payments,
    DashboardVehicles Vehicles, DashboardDrivers Drivers, IReadOnlyList<DashboardTopVehicle> TopVehicles,
    DashboardMaintenance Maintenance, DashboardRecommendation Recommendation,
    int TotalCustomers = 0,
    int ActiveFleet = 0,
    IReadOnlyList<DashboardRevenuePoint>? RevenueOverview = null,
    IReadOnlyList<DashboardRecentBooking>? RecentBookings = null,
    IReadOnlyList<DashboardUpcomingPickup>? UpcomingPickups = null,
    DashboardRevenueSummary? Revenue = null,
    DashboardHeatmap? RentalHeatmap = null,
    DashboardReviews? Reviews = null);
public record CreateVehicleRequest(
    int TypeId, string LicensePlate, string Brand, string Model, int Year, string? Color, int CurrentKm,
    string? RegistrationNumber = null, DateOnly? RegistrationExpiryDate = null,
    DateOnly? InspectionExpiryDate = null, DateOnly? InsuranceExpiryDate = null);
public record UpdateVehicleRequest(
    int TypeId, string LicensePlate, string Brand, string Model, int Year, string? Color, string Status, int CurrentKm,
    string? RegistrationNumber = null, DateOnly? RegistrationExpiryDate = null,
    DateOnly? InspectionExpiryDate = null, DateOnly? InsuranceExpiryDate = null);

public record CreateBookingRequest(int VehicleTypeId, string PickupAddress, string DropoffAddress, decimal? PickupLat, decimal? PickupLng, decimal? DropoffLat, decimal? DropoffLng, DateTime StartDate, DateTime EndDate, decimal? EstimatedDistance, string? Notes, string? RentalMode = null, int? VehicleId = null, int? DriverId = null);

public record CustomerDriverOptionResponse(
    int DriverId,
    string FullName,
    string? Phone,
    decimal AverageRating,
    int TotalTrips,
    string LicenseNumber,
    DateOnly LicenseExpiry,
    string EligibilityStatus,
    string AvailabilityStatus,
    string Status = "",
    double? ExperienceYears = null,
    bool CanSelect = true);

public record DriverBusyPeriodResponse(
    DateTime StartDate,
    DateTime EndDate,
    string Label,
    int? BookingId = null,
    string? Status = null);

public record DriverScheduleResponse(
    int DriverId,
    string FullName,
    IReadOnlyList<DriverBusyPeriodResponse> Busy,
    decimal AverageRating = 0,
    int TotalTrips = 0);
public record AssignedVehicleResponse(int VehicleId, string LicensePlate, string Brand, string Model, string Status, string? PrimaryImageUrl = null);
public record BookingFeeResponse(int FeeId, string FeeType, string? Description, decimal Amount, DateTime CreatedAt);
public record VehicleInspectionResponse(int InspectionId, int BookingId, int VehicleId, string InspectionType, DateTime ActualAt, decimal? OdometerKm, decimal? FuelLevel, string? Condition, string? Notes, DateTime CreatedAt, string? ExteriorCondition = null, string? TechnicalCondition = null, int? CreatedByUserId = null, string? CreatedByName = null, string? CreatedByRole = null, string? UpdatedByName = null, string? UpdatedByRole = null, DateTime? UpdatedAt = null, string? VerificationStatus = null, string? VerificationNote = null, string? VerifiedByName = null, DateTime? VerifiedAt = null);
public record UserDocumentResponse(int UserDocumentId, int UserId, string? UserName, string DocumentType, string ContentType, long SizeBytes, string Status, string? ReviewedByName, DateTime? ReviewedAt, string? RejectReason, DateTime CreatedAt, int? LicenseId = null);
/// <summary>Phase 9: one licence of a driver / self-drive customer (a person may hold several).</summary>
public record PersonLicenseResponse(int LicenseId, string Number, string Class, string ClassLabel, DateOnly? IssueDate, DateOnly Expiry, string Status, string PhotoStatus, IReadOnlyList<string> MissingDocuments, IReadOnlyList<UserDocumentResponse> Documents, string? ReviewedByName, DateTime? ReviewedAt, string? ReviewNote, bool IsPrimary, bool ExpiringSoon, bool Expired);
public record LicenseClassOption(string Code, string Label, int MaxSeats, bool AllowedForDrivers);
public record SelfDriveTypeEligibility(int TypeId, string TypeName, int SeatCapacity, string MinLicenseClass, bool CanDrive, string? Reason);
public record CustomerLicenseResponse(int CustomerId, string FullName, string Email, string? Phone, string? LicenseNumber, string? LicenseClass, string? LicenseClassLabel, DateOnly? LicenseIssueDate, DateOnly? LicenseExpiry, string LicenseStatus, string PhotoStatus, IReadOnlyList<string> MissingDocuments, IReadOnlyList<UserDocumentResponse> Documents, string? ReviewedByName, DateTime? ReviewedAt, string? ReviewNote, bool LicenseExpiringSoon, bool LicenseExpired, IReadOnlyList<SelfDriveTypeEligibility> VehicleTypes, IReadOnlyList<PersonLicenseResponse>? Licences = null);
public record DriverVerificationResponse(int DriverId, string FullName, string Email, string? Phone, string? LicenseNumber, string? LicenseClass, string? LicenseClassLabel, DateOnly? LicenseIssueDate, DateOnly? LicenseExpiry, string? IdNumber, string VerificationStatus, string PhotoStatus, IReadOnlyList<string> MissingDocuments, IReadOnlyList<UserDocumentResponse> Documents, string? VerifiedByName, DateTime? VerifiedAt, string? VerificationNote, bool LicenseExpiringSoon, bool LicenseExpired, bool LicenseInfoComplete, bool IsActive, IReadOnlyList<PersonLicenseResponse>? Licences = null);
public record InspectionDisputeResponse(int InspectionDisputeId, int BookingId, int InspectionId, string? RaisedByName, string Note, string Status, string? ResolvedByName, string? ResolutionNote, DateTime? ResolvedAt, DateTime CreatedAt);
public record BookingQuoteResponse(
    int VehicleTypeId,
    string VehicleTypeName,
    string RentalMode,
    DateTime StartDate,
    DateTime EndDate,
    decimal QuotedPricePerDay,
    decimal QuotedPricePerKm,
    int QuotedDays,
    decimal EstimatedDistance,
    decimal RentalAmount,
    decimal DistanceAmount,
    decimal TotalAmount,
    decimal DriverAmount,
    decimal IncludedKm,
    decimal ExtraKm,
    decimal ExtraKmPrice,
    decimal DepositAmount);
public record PaymentResponse(int PaymentId, int BookingId, string? PaymentType, decimal Amount, string Method, string Status, string? TransactionRef, DateTime? PaidAt, DateTime CreatedAt);
public record CreatePaymentRequest(int BookingId, string? PaymentType, string? Method, string? TransactionRef = null, int? VehicleId = null);

public record ContractResponse(
    int ContractId,
    int BookingId,
    string ContractNumber,
    string Status,
    int CustomerId,
    string CustomerName,
    string VehicleTypeName,
    string RentalMode,
    string PickupAddress,
    string DropoffAddress,
    DateTime StartDate,
    DateTime EndDate,
    decimal TotalAmount,
    decimal? DepositAmount,
    DateTime CreatedAt,
    DateTime? SignedAt,
    IReadOnlyList<string>? Terms = null,
    int? CancelMinHours = null);
public record BookingResponse(
    int BookingId,
    int CustomerId,
    string CustomerName,
    int VehicleTypeId,
    string VehicleTypeName,
    string PickupAddress,
    string DropoffAddress,
    DateTime StartDate,
    DateTime EndDate,
    decimal? EstimatedDistance,
    decimal TotalAmount,
    string Status,
    string? Notes,
    DateTime CreatedAt,
    TripAssignmentResponse? Assignment,
    string RentalMode = "WithDriver",
    AssignedVehicleResponse? AssignedVehicle = null,
    decimal? QuotedPricePerDay = null,
    decimal? QuotedPricePerKm = null,
    int? QuotedDays = null,
    decimal? QuotedDriverFeePerDay = null,
    decimal? QuotedSelfDriveIncludedKmPerDay = null,
    decimal? QuotedSelfDriveExtraKmPrice = null,
    decimal? QuotedDepositAmount = null,
    decimal? FinalAmount = null,
    IReadOnlyList<BookingFeeResponse>? Fees = null,
    decimal? FinalBaseAmount = null,
    decimal? TotalFees = null,
    IReadOnlyList<VehicleInspectionResponse>? Inspections = null,
    ReviewResponse? Review = null,
    bool HasActiveDeposit = false,
    string? CancellationReason = null,
    int? RequestedDriverId = null,
    string? RequestedDriverName = null,
    bool CustomerCanCancel = false,
    DateTime? CustomerCancelDeadline = null,
    string? CustomerLicenseStatus = null,
    string? OriginalLicenseCheckedByName = null,
    DateTime? OriginalLicenseCheckedAt = null,
    string? SettlementStatus = null,
    DateTime? SettledAt = null,
    string? SettledByName = null,
    string? SettlementNote = null,
    decimal PaidAmount = 0);
public record SettleBookingRequest(decimal? ExtraFuel, decimal? Damage, decimal? Other, string? Note, string? PaymentMethod);
public record TripAssignmentResponse(int AssignmentId, int DriverId, string DriverName, string? DriverPhone, int VehicleId, string LicensePlate, string Status, DateTime AssignedAt);
public record UpdateBookingStatusRequest(string Status, string? Note);
public record CancelBookingRequest(string? CancellationReason);
public record AssignTripRequest(int? DriverId, int VehicleId);

public class VehicleConditionRequest
{
    public decimal? OdometerKm { get; set; }
    public decimal? FuelLevel { get; set; }
    public string? Condition { get; set; }
    public string? ExteriorCondition { get; set; }
    public string? TechnicalCondition { get; set; }
    public string? Notes { get; set; }
    /// <summary>Self-drive handover: the dispatcher ticked "Đã kiểm tra bằng lái" (plan1.md Phần E).</summary>
    public bool? OriginalLicenseChecked { get; set; }
    /// <summary>C8 return report: Scratch / Dent / FlatTyre / BrokenEquipment / Other, draft estimate, note, belongings left.</summary>
    public List<string>? DamageItems { get; set; }
    public decimal? DamageEstimate { get; set; }
    public string? DamageNote { get; set; }
    public string? LeftItems { get; set; }

    [JsonIgnore]
    public bool HasValues =>
        OdometerKm is not null ||
        FuelLevel is not null ||
        !string.IsNullOrWhiteSpace(Condition) ||
        !string.IsNullOrWhiteSpace(ExteriorCondition) ||
        !string.IsNullOrWhiteSpace(TechnicalCondition) ||
        !string.IsNullOrWhiteSpace(Notes);

    public VehicleConditionRequest ForApi() => new()
    {
        OdometerKm = OdometerKm,
        FuelLevel = FuelLevel,
        Condition = string.IsNullOrWhiteSpace(Condition) ? null : Condition.Trim(),
        ExteriorCondition = string.IsNullOrWhiteSpace(ExteriorCondition) ? null : ExteriorCondition.Trim(),
        TechnicalCondition = string.IsNullOrWhiteSpace(TechnicalCondition) ? null : TechnicalCondition.Trim(),
        Notes = string.IsNullOrWhiteSpace(Notes) ? null : Notes.Trim(),
        OriginalLicenseChecked = OriginalLicenseChecked,
        DamageItems = DamageItems is { Count: > 0 } ? DamageItems : null,
        DamageEstimate = DamageEstimate,
        DamageNote = string.IsNullOrWhiteSpace(DamageNote) ? null : DamageNote.Trim(),
        LeftItems = string.IsNullOrWhiteSpace(LeftItems) ? null : LeftItems.Trim()
    };
}
public record VehicleAlternativeResponse(int VehicleId, string LicensePlate, string Brand, string Model, string Status);
public record DriverAlternativeResponse(int DriverId, string FullName, string? Phone, string Status);
public record AssignConflictResponse(
    string Message,
    string ConflictType,
    IReadOnlyList<VehicleAlternativeResponse> VehicleAlternatives,
    IReadOnlyList<DriverAlternativeResponse> DriverAlternatives);
public record CreateReviewRequest(byte Rating, string? Comment);
public record ReviewResponse(
    int ReviewId,
    int BookingId,
    byte Rating,
    string? Comment,
    DateTime CreatedAt);
public record DriverResponse(int DriverId, string FullName, string Email, string? Phone, string LicenseNumber, DateOnly LicenseExpiry, string Status, decimal AverageRating, int TotalTrips);
public record DispatchVehicleStatusResponse(
    int VehicleId, string LicensePlate, string TypeName, string VehicleStatus,
    string? DriverName, string? DriverStatus, int? BookingId, int? AssignmentId,
    DateTime? StartDate, DateTime? EndDate, string? RentalMode);
public record DispatchDriverStatusResponse(
    int DriverId, string FullName, string DriverStatus, bool IsActive,
    string? LicensePlate, int? BookingId, DateTime? StartDate, DateTime? EndDate, string? RentalMode);
public record DispatchFleetStatusResponse(
    List<DispatchVehicleStatusResponse> Vehicles, List<DispatchDriverStatusResponse> Drivers);
public record DispatchAssignableResponse(List<VehicleResponse> Vehicles, List<DriverResponse> Drivers);
public record IncidentResponse(
    int IncidentId,
    int BookingId,
    int? AssignmentId,
    int? DriverId,
    string DriverName,
    string IncidentType,
    string Description,
    DateTime OccurredAt,
    string Status,
    DateTime CreatedAt,
    int? ResolvedByUserId = null,
    string? ResolvedByName = null,
    string? ResolvedByRole = null,
    DateTime? ResolvedAt = null,
    string? ResolutionNote = null,
    string? ReportedByName = null,
    string? ReportedByRole = null,
    decimal? EstimatedCost = null)
{
    /// <summary>Who reported it: the recorded reporter, else (older rows) the trip's driver.</summary>
    public string Reporter => !string.IsNullOrWhiteSpace(ReportedByName)
        ? ReportedByName + (ReportedByRole == "Dispatcher" ? " (điều phối)" : ReportedByRole == "Driver" ? " (tài xế)" : "")
        : string.IsNullOrWhiteSpace(DriverName) ? "—" : DriverName;
}
public record CreateIncidentRequest(string? IncidentType, string? Description, DateTime? OccurredAt = null);
public record ResolveIncidentRequest(string? Note);
public record ChangePasswordRequest(string OldPassword, string NewPassword);
public record CreateVehicleTypeRequest(string TypeName, decimal PricePerDay, decimal PricePerKm);
public record AdminDriverResponse(int DriverId, string FullName, string Email, string? Phone, string LicenseNumber, DateOnly LicenseExpiry, string Status, decimal AverageRating, int TotalTrips, bool IsActive, string? LicenseClass = null, DateOnly? LicenseIssueDate = null, string? IdNumber = null, DateOnly? DateOfBirth = null, string? Address = null, string? AvatarUrl = null, double? ExperienceYears = null, double? OnTimeRate = null, double? TotalDistanceKm = null, string VerificationStatus = "Pending");
public record CreateAdminDriverRequest(string FullName, string Email, string Phone, string Password, string? LicenseClass = null, DateOnly? LicenseIssueDate = null, string? IdNumber = null, string? LicenseNumber = null, DateOnly? LicenseExpiry = null);
public record UpdateAdminDriverRequest(string? FullName, string? Phone, string? Status, string? LicenseClass = null, DateOnly? LicenseIssueDate = null, string? IdNumber = null, string? LicenseNumber = null, DateOnly? LicenseExpiry = null);
public record AdminCustomerResponse(int CustomerId, string FullName, string Email, string? Phone, bool IsLocked, DateTime CreatedAt, bool IsActive = true, string? Address = null, string? IdNumber = null, DateOnly? DateOfBirth = null, string? LockReason = null, DateTime? LockedAt = null, int? LockedByUserId = null, string? LockedByName = null, string? InactiveReason = null, DateTime? InactivatedAt = null, int? InactivatedByUserId = null, string? InactivatedByName = null);
public record AdminCustomerListResponse(List<AdminCustomerResponse> Items, int Total, int Page, int PageSize);
public record LockCustomerRequest(bool IsLocked, string? Reason = null);
public record DeactivateCustomerRequest(string? Reason);
public record CreateAdminCustomerRequest(string FullName, string Email, string Phone, string Password, string? Address, string? IdNumber, DateOnly? DateOfBirth);
public record UpdateAdminCustomerRequest(string FullName, string Email, string Phone, string? Address, string? IdNumber, DateOnly? DateOfBirth);

/// <summary>Step 4.2: V7 customer recommendation API (Backend GET /api/recommendations).</summary>
public record RecommendationResponse(
    string PredictedSegment,
    IReadOnlyList<RecommendationItemResponse> Recommendations,
    int? PartySize = null,
    bool AvailabilityFiltered = false,
    int BusyFilteredCount = 0);

public record RecommendationItemResponse(
    int VehicleId,
    string CarId,
    string Brand,
    string Model,
    string Segment,
    double FinalScore,
    string? VehicleStatus = null,
    double? HistoryAffinity = null,
    decimal? PricePerDay = null,
    bool? OverBudget = null,
    int? Seats = null,
    bool? SeatsOk = null,
    bool? MaintenanceDue = null,
    bool FromBusinessRule = false,
    string? PrimaryImageUrl = null,
    double? TextSimilarity = null,
    double? StructuredSimilarity = null,
    double? MlSegmentProbability = null,
    double? V7Score = null);

/// <summary>Step 4.5: customer–vehicle interaction history (JWT CustomerId only).</summary>
public record CustomerVehicleInteractionResponse(
    int InteractionId,
    int CustomerId,
    int VehicleId,
    string InteractionType,
    DateTime CreatedAt);

public record NotificationResponse(
    int NotificationId, int UserId, string Title, string Message, string? Type, bool IsRead, DateTime CreatedAt, int? BookingId = null);
public record MarkAllReadResponse(int Updated);

public record ChatbotVehicle(int VehicleId, string Name, string TypeName, int Seats, string LicensePlate, int Days, decimal TotalAmount);
public record ChatbotLink(string Text, string Url);
public record ChatbotSearchEcho(DateTime Start, DateTime End, string RentalMode, IReadOnlyList<int> Seats, decimal? MaxPrice);
public record ChatbotAskResponse(string Kind, string Reply, IReadOnlyList<ChatbotVehicle> Vehicles, IReadOnlyList<ChatbotLink> Links, ChatbotSearchEcho? Search = null);
public record ChatbotHistoryItem(bool FromCustomer, string Text, DateTime CreatedAt, ChatbotAskResponse? Answer);

public record InvoiceDocumentResponse(string Kind, string Number, string Title, DateTime IssuedAt, string Html);
public record InvoiceSendResponse(bool Sent, string Message);

public record CsvRowError(int Row, string Reason);
public record CsvCreatedAccount(int Row, string Email, string TemporaryPassword);
public record CsvImportResult(int Imported, List<CsvRowError> Errors, List<CsvCreatedAccount> Accounts);

public record VehicleImageResponse(int VehicleImageId, int VehicleId, string ImageUrl, string? ImageType, bool IsPrimary, int DisplayOrder, DateTime CreatedAt);

/// <summary>C6: late return (real or simulated) and the next trips it pushes inside the 2-hour buffer.</summary>
public record LateReturnRiskResponse(
    int BookingId, string RentalMode, int? VehicleId, string? VehicleLabel, int? DriverId, string? DriverName,
    DateTime PlannedEnd, DateTime ExpectedReturn, int LateHours, bool Simulated, decimal? EstimatedLateFee,
    string? LateFeeText, IReadOnlyList<LateReturnAffectedTrip> Affected, string Message);
public record LateReturnAffectedTrip(
    int BookingId, string ClashWith, DateTime StartDate, DateTime EndDate, string? CustomerName, double GapHours,
    IReadOnlyList<LateReturnReplacementVehicle> ReplacementVehicles, IReadOnlyList<LateReturnReplacementDriver> ReplacementDrivers);
public record LateReturnReplacementVehicle(int VehicleId, string Brand, string Model, string LicensePlate, string? TypeName);
public record LateReturnReplacementDriver(int DriverId, string FullName, string? LicenseClass);
