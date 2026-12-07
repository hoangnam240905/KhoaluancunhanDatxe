using PortalWeb.Display;
using PortalWeb.Models;
using PortalWeb.Services;
using Microsoft.AspNetCore.Mvc;

namespace PortalWeb.Pages.Customer.Bookings;

public class DetailsModel(CarRentalApiClient api, AuthSession auth) : RolePageModel
{
    public BookingResponse? Booking { get; set; }
    public List<PaymentResponse> Payments { get; set; } = [];
    public ContractResponse? Contract { get; set; }
    public IReadOnlyList<VehicleInspectionResponse> Inspections { get; set; } = [];
    public IReadOnlyList<VehicleChangeResponse> VehicleChanges { get; set; } = [];
    /// <summary>Deposit receipts / trip invoice (same HTML as the emails).</summary>
    public IReadOnlyList<InvoiceDocumentResponse> Invoices { get; private set; } = [];
    public string? ErrorMessage { get; set; }
    public string? InfoMessage { get; set; }
    public bool IsLoggedIn => auth.IsLoggedIn;
    public string? UserName => auth.FullName;
    public BookingDetailView? Presentation { get; private set; }
    public bool AccessDenied { get; private set; }
    public bool NotFoundBooking { get; private set; }
    public bool NeedsLogin { get; private set; }

    [BindProperty] public string Method { get; set; } = "BankTransfer";
    [BindProperty] public string? TransactionRef { get; set; }
    [BindProperty] public string? CancellationReason { get; set; }
    /// <summary>C8: "Báo thất lạc đồ" text.</summary>
    [BindProperty] public string? LostItemDescription { get; set; }

    public static readonly string[] PaymentMethods = ["Cash", "BankTransfer", "MoMo", "VNPay"];

    public static bool IsSelfDrive(string? mode) => mode == "SelfDrive";
    public static string RentalModeLabel(string? mode) => mode == "SelfDrive" ? "Tự lái" : "Có tài xế";

    public static string FeeTypeLabel(string type) => type switch
    {
        "LateFee" => "Phí trễ hạn",
        "ExtraKm" => "Km vượt",
        "Fuel" => "Nhiên liệu",
        "Damage" => "Hư hỏng",
        "Other" => "Khác",
        _ => type
    };

    public static string InspectionTypeLabel(string type) => type switch
    {
        "Handover" => "Tình trạng xe khi nhận",
        "Return" => "Tình trạng xe khi trả",
        _ => type
    };

    public static decimal? ActualKm(IReadOnlyList<VehicleInspectionResponse> inspections)
    {
        var handover = inspections.LastOrDefault(i => i.InspectionType == "Handover")?.OdometerKm;
        var ret = inspections.LastOrDefault(i => i.InspectionType == "Return")?.OdometerKm;
        if (handover is null || ret is null) return null;
        return Math.Max(0, ret.Value - handover.Value);
    }

    public static string PaymentTypeLabel(string? type) => type switch
    {
        "Deposit" => "Tiền cọc",
        "Balance" => "Phần còn lại",
        "Refund" => "Hoàn tiền",
        _ => "Thanh toán cũ"
    };

    public static string PaymentStatusLabel(string status) => status switch
    {
        "Pending" => "Chờ thanh toán",
        "Paid" => "Đã thanh toán",
        "Failed" => "Thất bại",
        "Refunded" => "Đã hoàn tiền",
        _ => status
    };

    public static string PaymentMethodLabel(string method) => method switch
    {
        "Cash" => "Tiền mặt",
        "BankTransfer" => "Chuyển khoản",
        "MoMo" => "MoMo",
        "VNPay" => "VNPay",
        _ => method
    };

    public static string ContractStatusLabel(string status) => status switch
    {
        "Issued" => "Đã lập",
        "Signed" => "Đã ký (mô phỏng)",
        "Voided" => "Đã hủy hiệu lực",
        _ => status
    };

    /// <summary>Backend decides the cancel window (Vietnam time); the page never recomputes it.</summary>
    public bool CanCancel => Booking?.CustomerCanCancel == true;

    public string? CancelDeadlineNote => Booking is { Status: "Assigned", CustomerCancelDeadline: DateTime deadline }
        ? $"Đơn đã phân công xe/tài xế: bạn tự hủy được đến {deadline:dd/MM/yyyy HH:mm}."
        : null;

    public string? CancelClosedMessage =>
        Booking is { Status: "Assigned", CustomerCanCancel: false, CustomerCancelDeadline: DateTime deadline }
            ? $"Đã quá hạn tự hủy (hạn chót {deadline:dd/MM/yyyy HH:mm}). Vui lòng liên hệ điều phối để được hỗ trợ."
            : null;

    public bool HasBlockingDeposit =>
        Payments.Any(p => p.PaymentType == "Deposit" && (p.Status is "Pending" or "Paid"));

    public bool IsAwaitingDispatcher => BookingDetailUi.IsAwaitingDispatcher(Booking?.Status);

    public bool CanViewContract =>
        Booking is not null &&
        BookingDetailUi.AllowsContract(Booking.Status) &&
        Booking.Status != "Cancelled";

    public bool CanPayDeposit =>
        Booking is not null &&
        Booking.QuotedDepositAmount is not null &&
        BookingDetailUi.AllowsDeposit(Booking.Status) &&
        !HasBlockingDeposit;

    public bool CanIssueContract =>
        Booking is not null &&
        Contract is null &&
        BookingDetailUi.AllowsDeposit(Booking.Status);

    public bool CanSignContract => false;

    public bool CanSimulate(PaymentResponse p) =>
        p.Status == "Pending" && Booking?.Status != "Cancelled";

    public bool HasPriceSnapshot =>
        Booking is not null &&
        (Booking.QuotedPricePerDay is not null ||
         Booking.QuotedPricePerKm is not null ||
         Booking.QuotedDays is not null ||
         Booking.QuotedDriverFeePerDay is not null ||
         Booking.QuotedSelfDriveIncludedKmPerDay is not null ||
         Booking.QuotedSelfDriveExtraKmPrice is not null ||
         Booking.QuotedDepositAmount is not null);

    public async Task<IActionResult> OnGetAsync(int id)
    {
        var denied = RequireRole(auth, "Customer");
        if (denied is not null) return denied;
        await LoadDetailAsync(id);
        if (NeedsLogin) return RedirectToPage("/Account/Login");
        return Page();
    }

    public async Task<IActionResult> OnPostDepositAsync(int id)
    {
        var denied = RequireRole(auth, "Customer");
        if (denied is not null) return denied;
        if (!await LoadAsync(id)) return RedirectToPage("Index");

        if (!CanPayDeposit)
        {
            ErrorMessage = IsAwaitingDispatcher
                ? BookingDetailUi.WaitingBody
                : "Không thể tạo khoản cọc cho đơn này.";
            return Page();
        }

        if (!PaymentMethods.Contains(Method))
            Method = "BankTransfer";

        var (payment, error) = await api.CreateDepositAsync(new CreatePaymentRequest(
            id, "Deposit", Method, string.IsNullOrWhiteSpace(TransactionRef) ? null : TransactionRef.Trim()));

        if (payment is null)
        {
            ErrorMessage = error;
            await LoadAsync(id);
            return Page();
        }

        InfoMessage = "Đã tạo yêu cầu thanh toán cọc. Trạng thái đang chờ thanh toán.";
        await LoadAsync(id);
        return Page();
    }

    public IActionResult OnPostIssueContract(int id)
    {
        var denied = RequireRole(auth, "Customer");
        if (denied is not null) return denied;
        return RedirectToPage("Contract", new { id });
    }

    public IActionResult OnPostSignContract(int id)
    {
        var denied = RequireRole(auth, "Customer");
        if (denied is not null) return denied;
        return RedirectToPage("Contract", new { id });
    }

    /// <summary>C8: lost item in the car, up to 7 days after the trip (Backend checks the window).</summary>
    public async Task<IActionResult> OnPostLostItemAsync(int id)
    {
        var denied = RequireRole(auth, "Customer");
        if (denied is not null) return denied;
        if (!await LoadAsync(id)) return RedirectToPage("Index");

        if (string.IsNullOrWhiteSpace(LostItemDescription))
        {
            ErrorMessage = "Vui lòng mô tả món đồ bị thất lạc.";
            return Page();
        }

        var error = await api.ReportLostItemAsync(id, LostItemDescription.Trim());
        if (error is not null)
            ErrorMessage = error;
        else
        {
            InfoMessage = "Đã gửi báo thất lạc đồ. Điều phối sẽ liên hệ bạn sớm.";
            LostItemDescription = null;
        }
        return Page();
    }

    public async Task<IActionResult> OnPostCancelAsync(int id)
    {
        var denied = RequireRole(auth, "Customer");
        if (denied is not null) return denied;
        if (!await LoadAsync(id)) return RedirectToPage("Index");

        if (!CanCancel)
        {
            ErrorMessage = "Không thể hủy đơn thuê này.";
            return Page();
        }

        if (string.IsNullOrWhiteSpace(CancellationReason))
        {
            ErrorMessage = "Vui lòng nhập lý do hủy đơn.";
            return Page();
        }

        var (booking, error) = await api.CancelBookingAsync(id, CancellationReason.Trim());
        if (booking is null)
        {
            ErrorMessage = error ?? "Không thể hủy đơn thuê.";
            await LoadAsync(id);
            return Page();
        }

        InfoMessage = "Đã hủy đơn thuê.";
        await LoadAsync(id);
        return Page();
    }

    public async Task<IActionResult> OnPostSimulateSuccessAsync(int id, int paymentId)
    {
        var denied = RequireRole(auth, "Customer");
        if (denied is not null) return denied;
        if (!await LoadAsync(id)) return RedirectToPage("Index");
        var (payment, error) = await api.SimulatePaymentSuccessAsync(paymentId);
        if (payment is null)
        {
            ErrorMessage = error;
            await LoadAsync(id);
            return Page();
        }
        InfoMessage = "Mô phỏng thanh toán thành công. Cọc đã được ghi nhận Paid.";
        await LoadAsync(id);
        return Page();
    }

    public async Task<IActionResult> OnPostSimulateFailureAsync(int id, int paymentId)
    {
        var denied = RequireRole(auth, "Customer");
        if (denied is not null) return denied;
        if (!await LoadAsync(id)) return RedirectToPage("Index");
        var (payment, error) = await api.SimulatePaymentFailureAsync(paymentId);
        if (payment is null)
        {
            ErrorMessage = error;
            await LoadAsync(id);
            return Page();
        }
        InfoMessage = "Mô phỏng thanh toán thất bại. Cọc không chuyển sang Paid.";
        await LoadAsync(id);
        return Page();
    }

    private async Task LoadDetailAsync(int id)
    {
        try
        {
            var (data, status) = await api.GetBookingWithStatusAsync(id);
            if (status is 401)
            {
                NeedsLogin = true;
                return;
            }

            if (status is 403)
            {
                AccessDenied = true;
                ErrorMessage = BookingDetailUi.AccessDenied;
                return;
            }

            if (data is null)
            {
                NotFoundBooking = true;
                ErrorMessage = status >= 500 ? BookingDetailUi.LoadFailure : BookingDetailUi.NotFound;
                return;
            }

            Booking = data;
            Presentation = BookingDetailUi.FromBooking(data);
            Payments = await api.GetBookingPaymentsAsync(id);
            Contract = await api.GetContractAsync(id);
            Invoices = await LoadInvoicesAsync(id);
            VehicleChanges = await api.GetVehicleChangesAsync(id);
        }
        catch
        {
            ErrorMessage = BookingDetailUi.LoadFailure;
        }
    }

    private async Task<bool> LoadAsync(int id)
    {
        Booking = await api.GetBookingAsync(id);
        if (Booking is null) return false;
        Payments = await api.GetBookingPaymentsAsync(id);
        Contract = await api.GetContractAsync(id);
        Invoices = await LoadInvoicesAsync(id);
        Inspections = Booking.Inspections is { Count: > 0 }
            ? Booking.Inspections
            : await api.GetBookingInspectionsAsync(id);
        VehicleChanges = await api.GetVehicleChangesAsync(id);
        Presentation = BookingDetailUi.FromBooking(Booking);
        return true;
    }

    // Only ask when a document can exist: a paid deposit or a completed trip.
    private async Task<IReadOnlyList<InvoiceDocumentResponse>> LoadInvoicesAsync(int id)
        => Payments.Any(p => p.Status == "Paid") || Booking?.Status == "Completed"
            ? await api.GetBookingInvoicesAsync(id)
            : [];
}
