namespace Backend.Constants;

public static class RoleNames
{
    public const string Admin = "Admin";
    public const string Dispatcher = "Dispatcher";
    public const string Customer = "Customer";
    public const string Driver = "Driver";
}

public static class BookingStatuses
{
    public const string Pending = "Pending";
    public const string Confirmed = "Confirmed";
    public const string Assigned = "Assigned";
    public const string InProgress = "InProgress";
    public const string Completed = "Completed";
    public const string Cancelled = "Cancelled";
}

public static class RentalModes
{
    public const string WithDriver = "WithDriver";
    public const string SelfDrive = "SelfDrive";

    public static bool TryResolve(string? rentalMode, out string resolved)
    {
        if (string.IsNullOrWhiteSpace(rentalMode))
        {
            resolved = WithDriver;
            return true;
        }

        var trimmed = rentalMode.Trim();
        if (trimmed == WithDriver)
        {
            resolved = WithDriver;
            return true;
        }

        if (trimmed == SelfDrive)
        {
            resolved = SelfDrive;
            return true;
        }

        resolved = string.Empty;
        return false;
    }
}

public static class DriverStatuses
{
    public const string Available = "Available";
    public const string Busy = "Busy";
    public const string Offline = "Offline";
}

public static class VehicleStatuses
{
    public const string Available = "Available";
    public const string Rented = "Rented";
    public const string Maintenance = "Maintenance";
    public const string Inactive = "Inactive";
}

public static class VehicleMaintenanceDisplayStatuses
{
    public const string Ready = "SanSang";
    public const string Due = "CanBaoTri";
    public const string InMaintenance = "DangBaoTri";
    public const string Inactive = "NgungHoatDong";

    public static string Label(string status) => status switch
    {
        Ready => "Sẵn sàng",
        Due => "Cần bảo trì",
        InMaintenance => "Đang bảo trì",
        Inactive => "Ngừng hoạt động",
        _ => status
    };
}

public static class TripAssignmentStatuses
{
    public const string Assigned = "Assigned";
    public const string Accepted = "Accepted";
    public const string InProgress = "InProgress";
    public const string Completed = "Completed";
    public const string Cancelled = "Cancelled";

    public static bool IsOpen(string? status) =>
        status is Assigned or Accepted or InProgress;
}

/// Defaults applied only when VehicleType mode-pricing columns are NULL.
/// Keeps legacy TotalAmount formula when DriverFee=0 and SelfDrive included km=0.
public static class PricingDefaults
{
    public const decimal IncludedKmPerDay = 200;

    public static decimal DriverFeePerDay(decimal pricePerDay) =>
        Math.Round(pricePerDay * 0.5m, 0, MidpointRounding.AwayFromZero);

    public static decimal SelfDrivePricePerDay(decimal pricePerDay) => pricePerDay;

    public static decimal ExtraKmPrice(decimal pricePerKm) => pricePerKm;

    public static decimal WithDriverDeposit(decimal pricePerDay) => pricePerDay;

    public static decimal SelfDriveDeposit(decimal pricePerDay) => pricePerDay * 5;

    /// Quote / booking deposit is always 50% of TotalAmount (not catalog VehicleType deposit columns).
    public const decimal QuoteDepositRate = 0.5m;

    public static decimal DepositFromTotal(decimal totalAmount) =>
        Math.Round(totalAmount * QuoteDepositRate, 0, MidpointRounding.AwayFromZero);
}

public static class PaymentTypes
{
    public const string Deposit = "Deposit";
    public const string Balance = "Balance";
    public const string Refund = "Refund";

    public static bool TryResolve(string? paymentType, out string resolved)
    {
        if (string.IsNullOrWhiteSpace(paymentType))
        {
            resolved = string.Empty;
            return false;
        }

        var trimmed = paymentType.Trim();
        if (trimmed is Deposit or Balance or Refund)
        {
            resolved = trimmed;
            return true;
        }

        resolved = string.Empty;
        return false;
    }
}

public static class PaymentMethods
{
    public const string Cash = "Cash";
    public const string BankTransfer = "BankTransfer";
    public const string MoMo = "MoMo";
    public const string VNPay = "VNPay";

    public static bool TryResolve(string? method, out string resolved)
    {
        if (string.IsNullOrWhiteSpace(method))
        {
            resolved = string.Empty;
            return false;
        }

        var trimmed = method.Trim();
        if (trimmed is Cash or BankTransfer or MoMo or VNPay)
        {
            resolved = trimmed;
            return true;
        }

        resolved = string.Empty;
        return false;
    }
}

public static class PaymentStatuses
{
    public const string Pending = "Pending";
    public const string Paid = "Paid";
    public const string Failed = "Failed";
    public const string Refunded = "Refunded";
}

public static class ContractStatuses
{
    public const string Issued = "Issued";
    public const string Signed = "Signed";
    public const string Voided = "Voided";
}

public static class IncidentTypes
{
    public const string Accident = "Accident";
    public const string VehicleIssue = "VehicleIssue";
    public const string CustomerIssue = "CustomerIssue";
    public const string Other = "Other";
    /// <summary>C8: written by the system from the return report / the customer's lost-item report (not a manual choice).</summary>
    public const string ReturnDamage = "ReturnDamage";
    public const string LostItem = "LostItem";

    public static bool TryResolve(string? incidentType, out string resolved)
    {
        if (string.IsNullOrWhiteSpace(incidentType))
        {
            resolved = string.Empty;
            return false;
        }

        var trimmed = incidentType.Trim();
        if (trimmed is Accident or VehicleIssue or CustomerIssue or Other)
        {
            resolved = trimmed;
            return true;
        }

        resolved = string.Empty;
        return false;
    }
}

public static class IncidentStatuses
{
    public const string Open = "Open";
    public const string Resolved = "Resolved";
}

public static class MaintenanceTypes
{
    public const string Scheduled = "Scheduled";
    public const string Repair = "Repair";
    public const string Inspection = "Inspection";

    public static bool TryResolve(string? maintenanceType, out string resolved)
    {
        if (string.IsNullOrWhiteSpace(maintenanceType))
        {
            resolved = string.Empty;
            return false;
        }

        var trimmed = maintenanceType.Trim();
        if (trimmed is Scheduled or Repair or Inspection)
        {
            resolved = trimmed;
            return true;
        }

        resolved = string.Empty;
        return false;
    }
}

public static class MaintenanceAlertThresholds
{
    public const int KmThreshold = 5000;
    public const int DaysThreshold = 180;
}

public static class MaintenanceLock
{
    public const string BlockedForNewSchedule = "Xe đã đến hạn bảo trì, không nhận lịch mới.";
    public const string BlockedBecauseOpen = "Xe đang được bảo trì, không thể nhận lịch mới.";
    public const string AlreadyHasOpen = "Xe đang có lịch bảo trì chưa hoàn tất.";
    public const string AlreadyCompleted = "Bảo trì này đã hoàn tất.";
    public const string RecordNotFound = "Không tìm thấy bản ghi bảo trì.";
}

public static class RecommendationWeights
{
    public const decimal Rating = 0.5m;
    public const decimal BookingCount = 0.3m;
    public const decimal Availability = 0.2m;
}

/// <summary>
/// Technical buffer between consecutive trips of the same vehicle/driver.
/// Thesis spec: T_buffer = 2 hours.
/// </summary>
public static class ScheduleBuffers
{
    public const int TechnicalHours = 2;
    public static readonly TimeSpan Technical = TimeSpan.FromHours(TechnicalHours);
}

/// <summary>
/// Messages when a late return would violate the existing 2-hour schedule buffer.
/// </summary>
public static class LateReturnSchedule
{
    public const string VehicleConflict =
        "Trả xe muộn chồng lịch xe (kể cả đệm 2 giờ) với đơn đang chiếm lịch.";
    public const string DriverConflict =
        "Trả xe muộn chồng lịch tài xế (kể cả đệm 2 giờ) với đơn đang chiếm lịch.";
}

public static class ScheduleConflictTypes
{
    public const string Vehicle = "Vehicle";
    public const string Driver = "Driver";
}

public static class VehicleInspectionTypes
{
    /// <summary>Dispatcher's check before a with-driver trip; the driver confirms it (→ Handover) or disputes it.</summary>
    public const string PreHandover = "PreHandover";
    public const string Handover = "Handover";
    public const string Return = "Return";

    public static bool TryResolve(string? inspectionType, out string resolved)
    {
        if (string.IsNullOrWhiteSpace(inspectionType))
        {
            resolved = string.Empty;
            return false;
        }

        var trimmed = inspectionType.Trim();
        if (trimmed is PreHandover or Handover or Return)
        {
            resolved = trimmed;
            return true;
        }

        resolved = string.Empty;
        return false;
    }
}

/// <summary>Dispatcher's check of a return report sent by the driver (stored codes; shown in Vietnamese).</summary>
public static class InspectionVerificationStatuses
{
    public const string Pending = "Pending";
    public const string Confirmed = "Confirmed";
    public const string Mismatch = "Mismatch";
}

/// <summary>
/// Self-drive customer's licence (plan1.md Phần E), approved once per customer, not per booking.
/// None = not declared yet. A changed licence goes back to Pending.
/// </summary>
public static class CustomerLicenseStatuses
{
    public const string None = "None";
    public const string Pending = "Pending";
    public const string Approved = "Approved";
    public const string Rejected = "Rejected";
}

/// <summary>Why the dispatcher changed the car during a rental (plan1.md Phần I, contract terms 10–13).</summary>
public static class SettlementStatuses
{
    public const string Pending = "Pending";
    public const string Settled = "Settled";

    public static bool IsSettled(string? value) => value == Settled;
}

public static class VehicleChangeReasons
{
    /// <summary>The car broke down / has a technical problem: the old car goes to maintenance.</summary>
    public const string Breakdown = "Breakdown";
    /// <summary>The customer's needs changed.</summary>
    public const string NeedChange = "NeedChange";

    public static bool IsValid(string? value) => value is Breakdown or NeedChange;
}

/// <summary>Driver licence check (plan1.md Phần D, step 2): only Verified drivers can be assigned.</summary>
/// <summary>Who holds a <see cref="Entities.PersonLicense"/> (Phase 9).</summary>
public static class LicenceOwnerKinds
{
    public const string Driver = "Driver";
    public const string Customer = "Customer";
}

/// <summary>Review state of one licence (Phase 9): Pending / Approved / Rejected.</summary>
public static class PersonLicenseStatuses
{
    public const string Pending = "Pending";
    public const string Approved = "Approved";
    public const string Rejected = "Rejected";
}

public static class DriverVerificationStatuses
{
    public const string Pending = "Pending";
    public const string Verified = "Verified";
    public const string Rejected = "Rejected";
}

/// <summary>Sides of the documents a driver / self-drive customer photographs (plan1.md Phần F).</summary>
public static class UserDocumentTypes
{
    public const string LicenseFront = "LicenseFront";
    public const string LicenseBack = "LicenseBack";
    public const string IdCardFront = "IdCardFront";
    public const string IdCardBack = "IdCardBack";

    public static readonly IReadOnlyList<string> All = [LicenseFront, LicenseBack, IdCardFront, IdCardBack];

    /// <summary>Licence sides belong to one licence (Phase 9); ID-card sides belong to the person.</summary>
    public static bool IsLicence(string type) => type is LicenseFront or LicenseBack;

    public static bool TryResolve(string? value, out string resolved)
    {
        resolved = All.FirstOrDefault(t => string.Equals(t, value?.Trim(), StringComparison.OrdinalIgnoreCase)) ?? string.Empty;
        return resolved.Length > 0;
    }
}

public static class UserDocumentStatuses
{
    public const string Pending = "Pending";
    public const string Approved = "Approved";
    public const string Rejected = "Rejected";
}

public static class InspectionDisputeStatuses
{
    public const string Open = "Open";
    public const string Resolved = "Resolved";
}

public static class BookingFeeTypes
{
    public const string LateFee = "LateFee";
    public const string ExtraKm = "ExtraKm";
    public const string Fuel = "Fuel";
    public const string Damage = "Damage";
    public const string Other = "Other";
    /// <summary>Price difference when the car was changed to another type (plan1.md Phần I).</summary>
    public const string VehicleChange = "VehicleChange";

    public static bool IsIncludedInBase(string? feeType) =>
        feeType == ExtraKm;

    public static bool TryResolve(string? feeType, out string resolved)
    {
        if (string.IsNullOrWhiteSpace(feeType))
        {
            resolved = string.Empty;
            return false;
        }

        var trimmed = feeType.Trim();
        if (trimmed is LateFee or ExtraKm or Fuel or Damage or Other or VehicleChange)
        {
            resolved = trimmed;
            return true;
        }

        resolved = string.Empty;
        return false;
    }
}

public static class OtpPurposes
{
    public const string EmailVerification = "EmailVerification";
    public const string PasswordReset = "PasswordReset";
}
