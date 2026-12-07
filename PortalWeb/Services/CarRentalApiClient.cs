using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using PortalWeb.Models;

namespace PortalWeb.Services;

public class CarRentalApiClient(HttpClient http, AuthSession auth)
{
    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };

    private static readonly JsonSerializerOptions WriteJson = new(JsonSerializerDefaults.Web)
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    private HttpRequestMessage CreateRequest(HttpMethod method, string url)
    {
        var request = new HttpRequestMessage(method, url);
        if (!string.IsNullOrEmpty(auth.Token))
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", auth.Token);
        return request;
    }

    private async Task<string?> GetErrorAsync(HttpResponseMessage response)
    {
        try
        {
            var error = await response.Content.ReadFromJsonAsync<ApiError>(JsonOptions);
            if (!string.IsNullOrEmpty(error?.Message)) return error.Message;
        }
        catch { }
        return $"Lỗi API ({(int)response.StatusCode})";
    }

    public async Task<(AuthResponse? Data, string? Error)> LoginAsync(LoginRequest request)
    {
        var response = await http.PostAsJsonAsync("/api/auth/login", request);
        if (!response.IsSuccessStatusCode) return (null, await GetErrorAsync(response) ?? "Đăng nhập thất bại.");
        return (await response.Content.ReadFromJsonAsync<AuthResponse>(JsonOptions), null);
    }

    public async Task<(RegisterPendingResponse? Data, string? Error)> RegisterAsync(RegisterCustomerRequest request)
    {
        var response = await http.PostAsJsonAsync("/api/auth/register", request);
        if (!response.IsSuccessStatusCode) return (null, await GetErrorAsync(response) ?? "Đăng ký thất bại.");
        return (await response.Content.ReadFromJsonAsync<RegisterPendingResponse>(JsonOptions), null);
    }

    public async Task<(AuthResponse? Data, string? Error)> VerifyEmailAsync(VerifyEmailRequest request)
    {
        var response = await http.PostAsJsonAsync("/api/auth/verify-email", request);
        if (!response.IsSuccessStatusCode) return (null, await GetErrorAsync(response) ?? "Xác minh email thất bại.");
        return (await response.Content.ReadFromJsonAsync<AuthResponse>(JsonOptions), null);
    }

    public async Task<(RegisterPendingResponse? Data, string? Error)> ResendVerificationAsync(string email)
    {
        var response = await http.PostAsJsonAsync("/api/auth/resend-verification-otp", new ResendVerificationRequest(email));
        if (!response.IsSuccessStatusCode) return (null, await GetErrorAsync(response) ?? "Không thể gửi lại mã OTP.");
        return (await response.Content.ReadFromJsonAsync<RegisterPendingResponse>(JsonOptions), null);
    }

    public async Task<(MessageResponse? Data, string? Error)> ForgotPasswordAsync(string email)
    {
        var response = await http.PostAsJsonAsync("/api/auth/forgot-password", new ForgotPasswordRequest(email));
        if (!response.IsSuccessStatusCode) return (null, await GetErrorAsync(response) ?? "Không thể gửi mã OTP.");
        return (await response.Content.ReadFromJsonAsync<MessageResponse>(JsonOptions), null);
    }

    public async Task<(bool Ok, string? Error)> ResetPasswordAsync(ResetPasswordRequest request)
    {
        var response = await http.PostAsJsonAsync("/api/auth/reset-password", request);
        if (!response.IsSuccessStatusCode) return (false, await GetErrorAsync(response) ?? "Không thể đặt lại mật khẩu.");
        return (true, null);
    }

    public async Task<List<VehicleTypeResponse>> GetVehicleTypesAsync()
    {
        var response = await http.GetAsync("/api/vehicle-types");
        return response.IsSuccessStatusCode ? await response.Content.ReadFromJsonAsync<List<VehicleTypeResponse>>(JsonOptions) ?? [] : [];
    }

    public async Task<(List<VehicleTypeRecommendationResponse> Data, string? Error)> GetRecommendedAsync(
        DateTime startDate, DateTime endDate, int? seats, decimal? priceMax, decimal? estimatedDistance)
    {
        var query = $"startDate={Uri.EscapeDataString(startDate.ToString("yyyy-MM-dd'T'HH:mm:ss"))}&endDate={Uri.EscapeDataString(endDate.ToString("yyyy-MM-dd'T'HH:mm:ss"))}";
        if (seats.HasValue) query += $"&seats={seats.Value}";
        if (priceMax.HasValue) query += $"&priceMax={priceMax.Value.ToString(System.Globalization.CultureInfo.InvariantCulture)}";
        if (estimatedDistance.HasValue) query += $"&estimatedDistance={estimatedDistance.Value.ToString(System.Globalization.CultureInfo.InvariantCulture)}";
        using var request = CreateRequest(HttpMethod.Get, $"/api/vehicle-types/recommended?{query}");
        var response = await http.SendAsync(request);
        if (!response.IsSuccessStatusCode)
            return ([], await GetErrorAsync(response));
        return (await response.Content.ReadFromJsonAsync<List<VehicleTypeRecommendationResponse>>(JsonOptions) ?? [], null);
    }

    public async Task<List<MaintenanceAlertResponse>> GetMaintenanceAlertsAsync()
    {
        using var request = CreateRequest(HttpMethod.Get, "/api/vehicles/maintenance-alerts");
        var response = await http.SendAsync(request);
        return response.IsSuccessStatusCode
            ? await response.Content.ReadFromJsonAsync<List<MaintenanceAlertResponse>>(JsonOptions) ?? []
            : [];
    }

    public async Task<(List<MaintenanceRecordResponse> Data, string? Error)> GetMaintenanceHistoryAsync(int vehicleId)
    {
        using var request = CreateRequest(HttpMethod.Get, $"/api/vehicles/{vehicleId}/maintenance-history");
        var response = await http.SendAsync(request);
        if (!response.IsSuccessStatusCode)
            return ([], await GetErrorAsync(response));
        return (await response.Content.ReadFromJsonAsync<List<MaintenanceRecordResponse>>(JsonOptions) ?? [], null);
    }

    public async Task<(MaintenanceRecordResponse? Data, string? Error)> CreateMaintenanceAsync(int vehicleId, CreateMaintenanceRequest body)
    {
        using var request = CreateRequest(HttpMethod.Post, $"/api/vehicles/{vehicleId}/maintenance");
        request.Content = JsonContent.Create(body);
        var response = await http.SendAsync(request);
        if (!response.IsSuccessStatusCode) return (null, await GetErrorAsync(response));
        return (await response.Content.ReadFromJsonAsync<MaintenanceRecordResponse>(JsonOptions), null);
    }

    public async Task<(MaintenanceRecordResponse? Data, string? Error)> CompleteMaintenanceAsync(
        int vehicleId, int maintenanceId, CompleteMaintenanceRequest body)
    {
        using var request = CreateRequest(
            HttpMethod.Patch, $"/api/vehicles/{vehicleId}/maintenance/{maintenanceId}/complete");
        request.Content = JsonContent.Create(body);
        var response = await http.SendAsync(request);
        if (!response.IsSuccessStatusCode) return (null, await GetErrorAsync(response));
        return (await response.Content.ReadFromJsonAsync<MaintenanceRecordResponse>(JsonOptions), null);
    }

    public async Task<List<VehicleResponse>> GetVehiclesAsync(string? status = null)
    {
        var (data, _) = await SearchVehiclesAsync(status);
        return data;
    }

    public async Task<(List<VehicleResponse> Data, string? Error)> SearchVehiclesAsync(
        string? status = null,
        IReadOnlyList<int>? typeIds = null,
        int? seats = null,
        decimal? priceMax = null,
        DateTime? startDate = null,
        DateTime? endDate = null)
    {
        var parts = new List<string>();
        if (!string.IsNullOrEmpty(status))
            parts.Add($"status={Uri.EscapeDataString(status)}");
        if (typeIds is not null)
        {
            foreach (var id in typeIds.Where(x => x > 0).Distinct())
                parts.Add($"typeId={id}");
        }
        if (seats is int seat)
            parts.Add($"seats={seat}");
        if (priceMax is decimal max)
            parts.Add($"priceMax={max.ToString(System.Globalization.CultureInfo.InvariantCulture)}");
        if (startDate is DateTime start)
            parts.Add($"startDate={Uri.EscapeDataString(start.ToString("yyyy-MM-dd'T'HH:mm:ss"))}");
        if (endDate is DateTime end)
            parts.Add($"endDate={Uri.EscapeDataString(end.ToString("yyyy-MM-dd'T'HH:mm:ss"))}");

        var url = parts.Count == 0 ? "/api/vehicles" : "/api/vehicles?" + string.Join("&", parts);
        using var request = CreateRequest(HttpMethod.Get, url);
        var response = await http.SendAsync(request);
        if (!response.IsSuccessStatusCode)
            return ([], await GetErrorAsync(response));
        return (await response.Content.ReadFromJsonAsync<List<VehicleResponse>>(JsonOptions) ?? [], null);
    }

    public async Task<VehicleResponse?> GetVehicleAsync(int id)
    {
        using var request = CreateRequest(HttpMethod.Get, $"/api/vehicles/{id}");
        var response = await http.SendAsync(request);
        return response.IsSuccessStatusCode ? await response.Content.ReadFromJsonAsync<VehicleResponse>(JsonOptions) : null;
    }

    public async Task<(List<VehicleBusyPeriodResponse>? Data, int StatusCode, string? Error)> GetVehicleBusyPeriodsAsync(
        int vehicleId, DateTime? from = null, DateTime? to = null)
    {
        var parts = new List<string>();
        if (from is DateTime start)
            parts.Add($"from={Uri.EscapeDataString(start.ToString("yyyy-MM-dd'T'HH:mm:ss"))}");
        if (to is DateTime end)
            parts.Add($"to={Uri.EscapeDataString(end.ToString("yyyy-MM-dd'T'HH:mm:ss"))}");
        var url = parts.Count == 0
            ? $"/api/vehicles/{vehicleId}/busy-periods"
            : $"/api/vehicles/{vehicleId}/busy-periods?" + string.Join("&", parts);
        using var request = CreateRequest(HttpMethod.Get, url);
        var response = await http.SendAsync(request);
        if (!response.IsSuccessStatusCode)
            return (null, (int)response.StatusCode, await GetErrorAsync(response));
        return (await response.Content.ReadFromJsonAsync<List<VehicleBusyPeriodResponse>>(JsonOptions) ?? [], (int)response.StatusCode, null);
    }

    public async Task<(VehicleOperationalProfileResponse? Data, string? Error)> GetVehicleOperationalProfileAsync(int id)
    {
        using var request = CreateRequest(HttpMethod.Get, $"/api/vehicles/{id}/operational-profile");
        var response = await http.SendAsync(request);
        if (!response.IsSuccessStatusCode) return (null, await GetErrorAsync(response));
        return (await response.Content.ReadFromJsonAsync<VehicleOperationalProfileResponse>(JsonOptions), null);
    }

    public async Task<(VehicleResponse? Data, string? Error)> CreateVehicleAsync(CreateVehicleRequest body)
    {
        using var request = CreateRequest(HttpMethod.Post, "/api/vehicles");
        request.Content = JsonContent.Create(body);
        var response = await http.SendAsync(request);
        if (!response.IsSuccessStatusCode) return (null, await GetErrorAsync(response));
        return (await response.Content.ReadFromJsonAsync<VehicleResponse>(JsonOptions), null);
    }

    public async Task<(VehicleResponse? Data, string? Error)> UpdateVehicleAsync(int id, UpdateVehicleRequest body)
    {
        using var request = CreateRequest(HttpMethod.Put, $"/api/vehicles/{id}");
        request.Content = JsonContent.Create(body);
        var response = await http.SendAsync(request);
        if (!response.IsSuccessStatusCode) return (null, await GetErrorAsync(response));
        return (await response.Content.ReadFromJsonAsync<VehicleResponse>(JsonOptions), null);
    }

    public async Task<(bool Success, string? Error)> DeleteVehicleAsync(int id)
    {
        using var request = CreateRequest(HttpMethod.Delete, $"/api/vehicles/{id}");
        var response = await http.SendAsync(request);
        return response.IsSuccessStatusCode ? (true, null) : (false, await GetErrorAsync(response));
    }

    public async Task<List<BookingResponse>> GetBookingsAsync(string? status = null)
    {
        var (data, _) = await GetBookingsWithStatusAsync(status);
        return data;
    }

    public async Task<(List<BookingResponse> Data, int StatusCode)> GetBookingsWithStatusAsync(string? status = null)
    {
        var url = string.IsNullOrEmpty(status) ? "/api/bookings" : $"/api/bookings?status={Uri.EscapeDataString(status)}";
        using var request = CreateRequest(HttpMethod.Get, url);
        var response = await http.SendAsync(request);
        var code = (int)response.StatusCode;
        if (!response.IsSuccessStatusCode) return ([], code);
        return (await response.Content.ReadFromJsonAsync<List<BookingResponse>>(JsonOptions) ?? [], code);
    }

    public async Task<(BookingResponse? Data, string? Error)> CreateBookingAsync(
        CreateBookingRequest request, bool fromRecommendation = false)
    {
        var url = fromRecommendation ? "/api/bookings?fromRecommendation=true" : "/api/bookings";
        using var httpRequest = CreateRequest(HttpMethod.Post, url);
        httpRequest.Content = JsonContent.Create(request);
        var response = await http.SendAsync(httpRequest);
        if (!response.IsSuccessStatusCode) return (null, await GetErrorAsync(response) ?? "Đặt xe thất bại.");
        return (await response.Content.ReadFromJsonAsync<BookingResponse>(JsonOptions), null);
    }

    public async Task<(List<CustomerDriverOptionResponse> Data, string? Error)> GetAvailableDriversAsync(
        int? vehicleId, int? vehicleTypeId, DateTime startDate, DateTime endDate)
    {
        var query = $"startDate={Uri.EscapeDataString(startDate.ToString("yyyy-MM-dd'T'HH:mm:ss"))}" +
                    $"&endDate={Uri.EscapeDataString(endDate.ToString("yyyy-MM-dd'T'HH:mm:ss"))}";
        if (vehicleId is int id)
            query += $"&vehicleId={id}";
        if (vehicleTypeId is int typeId)
            query += $"&vehicleTypeId={typeId}";

        using var request = CreateRequest(HttpMethod.Get, $"/api/drivers/available?{query}");
        var response = await http.SendAsync(request);
        if (!response.IsSuccessStatusCode)
            return ([], await GetErrorAsync(response) ?? "Không tải được danh sách tài xế.");
        var data = await response.Content.ReadFromJsonAsync<List<CustomerDriverOptionResponse>>(JsonOptions);
        return (data ?? [], null);
    }

    public async Task<(DriverScheduleResponse? Data, string? Error)> GetDriverScheduleAsync(
        int driverId, DateTime startDate, DateTime endDate)
    {
        var query = $"startDate={Uri.EscapeDataString(startDate.ToString("yyyy-MM-dd'T'HH:mm:ss"))}" +
                    $"&endDate={Uri.EscapeDataString(endDate.ToString("yyyy-MM-dd'T'HH:mm:ss"))}";
        using var request = CreateRequest(HttpMethod.Get, $"/api/drivers/{driverId}/schedule?{query}");
        var response = await http.SendAsync(request);
        if (!response.IsSuccessStatusCode)
            return (null, await GetErrorAsync(response) ?? "Không tải được lịch tài xế.");
        return (await response.Content.ReadFromJsonAsync<DriverScheduleResponse>(JsonOptions), null);
    }

    public async Task<BookingResponse?> GetBookingAsync(int id)
    {
        var (data, _) = await GetBookingWithStatusAsync(id);
        return data;
    }

    public async Task<(BookingResponse? Data, int StatusCode)> GetBookingWithStatusAsync(int id)
    {
        using var request = CreateRequest(HttpMethod.Get, $"/api/bookings/{id}");
        var response = await http.SendAsync(request);
        var code = (int)response.StatusCode;
        if (!response.IsSuccessStatusCode) return (null, code);
        return (await response.Content.ReadFromJsonAsync<BookingResponse>(JsonOptions), code);
    }

    /// <summary>C8: customer reports an item lost in the car (Backend allows it up to 7 days after the trip).</summary>
    public async Task<string?> ReportLostItemAsync(int bookingId, string description)
    {
        using var request = CreateRequest(HttpMethod.Post, $"/api/bookings/{bookingId}/lost-items");
        request.Content = JsonContent.Create(new { description });
        var response = await http.SendAsync(request);
        return response.IsSuccessStatusCode ? null : await GetErrorAsync(response) ?? "Không gửi được báo thất lạc.";
    }

    public async Task<(BookingResponse? Data, string? Error)> CancelBookingAsync(int id, string cancellationReason)
    {
        using var request = CreateRequest(HttpMethod.Post, $"/api/bookings/{id}/cancel");
        request.Content = JsonContent.Create(new CancelBookingRequest(cancellationReason));
        var response = await http.SendAsync(request);
        if (!response.IsSuccessStatusCode)
            return (null, await GetErrorAsync(response) ?? "Không thể hủy đơn thuê.");
        return (await response.Content.ReadFromJsonAsync<BookingResponse>(JsonOptions), null);
    }

    public async Task<(BookingQuoteResponse? Data, string? Error)> GetQuoteAsync(
        int vehicleTypeId, DateTime startDate, DateTime endDate, string rentalMode, decimal? estimatedDistance)
    {
        var query = $"vehicleTypeId={vehicleTypeId}" +
                    $"&startDate={Uri.EscapeDataString(startDate.ToString("yyyy-MM-dd'T'HH:mm:ss"))}" +
                    $"&endDate={Uri.EscapeDataString(endDate.ToString("yyyy-MM-dd'T'HH:mm:ss"))}" +
                    $"&rentalMode={Uri.EscapeDataString(rentalMode)}";
        if (estimatedDistance.HasValue)
            query += $"&estimatedDistance={estimatedDistance.Value.ToString(System.Globalization.CultureInfo.InvariantCulture)}";

        using var request = CreateRequest(HttpMethod.Get, $"/api/bookings/quote?{query}");
        var response = await http.SendAsync(request);
        if (!response.IsSuccessStatusCode) return (null, await GetErrorAsync(response) ?? "Không lấy được báo giá.");
        return (await response.Content.ReadFromJsonAsync<BookingQuoteResponse>(JsonOptions), null);
    }

    public async Task<List<PaymentResponse>> GetBookingPaymentsAsync(int bookingId)
    {
        using var request = CreateRequest(HttpMethod.Get, $"/api/bookings/{bookingId}/payments");
        var response = await http.SendAsync(request);
        return response.IsSuccessStatusCode
            ? await response.Content.ReadFromJsonAsync<List<PaymentResponse>>(JsonOptions) ?? []
            : [];
    }

    public async Task<(PaymentResponse? Data, string? Error)> CreateDepositAsync(CreatePaymentRequest body)
    {
        using var request = CreateRequest(HttpMethod.Post, "/api/payments");
        request.Content = JsonContent.Create(body);
        var response = await http.SendAsync(request);
        if (!response.IsSuccessStatusCode) return (null, await GetErrorAsync(response) ?? "Không tạo được yêu cầu cọc.");
        return (await response.Content.ReadFromJsonAsync<PaymentResponse>(JsonOptions), null);
    }

    public async Task<ContractResponse?> GetContractAsync(int bookingId)
    {
        var (data, _) = await GetContractWithStatusAsync(bookingId);
        return data;
    }

    public async Task<(ContractResponse? Data, int StatusCode)> GetContractWithStatusAsync(int bookingId)
    {
        using var request = CreateRequest(HttpMethod.Get, $"/api/bookings/{bookingId}/contract");
        var response = await http.SendAsync(request);
        var code = (int)response.StatusCode;
        if (!response.IsSuccessStatusCode) return (null, code);
        return (await response.Content.ReadFromJsonAsync<ContractResponse>(JsonOptions), code);
    }

    public async Task<(ContractResponse? Data, string? Error)> CreateContractAsync(int bookingId)
    {
        using var request = CreateRequest(HttpMethod.Post, $"/api/bookings/{bookingId}/contract");
        var response = await http.SendAsync(request);
        if (!response.IsSuccessStatusCode)
            return (null, await GetErrorAsync(response) ?? "Không tạo được hợp đồng.");
        return (await response.Content.ReadFromJsonAsync<ContractResponse>(JsonOptions), null);
    }

    public async Task<(ContractResponse? Data, string? Error)> SimulateSignContractAsync(int contractId)
    {
        using var request = CreateRequest(HttpMethod.Post, $"/api/contracts/{contractId}/simulate-sign");
        var response = await http.SendAsync(request);
        if (!response.IsSuccessStatusCode)
            return (null, await GetErrorAsync(response) ?? "Không ký được hợp đồng.");
        return (await response.Content.ReadFromJsonAsync<ContractResponse>(JsonOptions), null);
    }

    public async Task<(PaymentResponse? Data, string? Error)> SimulatePaymentSuccessAsync(int paymentId)
    {
        using var request = CreateRequest(HttpMethod.Post, $"/api/payments/{paymentId}/simulate-success");
        var response = await http.SendAsync(request);
        if (!response.IsSuccessStatusCode)
            return (null, await GetErrorAsync(response) ?? "Không mô phỏng thanh toán.");
        return (await response.Content.ReadFromJsonAsync<PaymentResponse>(JsonOptions), null);
    }

    public async Task<(PaymentResponse? Data, string? Error)> SimulatePaymentFailureAsync(int paymentId)
    {
        using var request = CreateRequest(HttpMethod.Post, $"/api/payments/{paymentId}/simulate-failure");
        var response = await http.SendAsync(request);
        if (!response.IsSuccessStatusCode)
            return (null, await GetErrorAsync(response) ?? "Không mô phỏng thanh toán.");
        return (await response.Content.ReadFromJsonAsync<PaymentResponse>(JsonOptions), null);
    }

    public async Task<(List<ContractResponse>? Data, string? Error)> GetAdminContractsAsync(
        int? bookingId = null, string? status = null)
    {
        var query = new List<string>();
        if (bookingId is not null) query.Add($"bookingId={bookingId.Value}");
        if (!string.IsNullOrWhiteSpace(status)) query.Add($"status={Uri.EscapeDataString(status)}");
        var url = query.Count == 0 ? "/api/admin/contracts" : "/api/admin/contracts?" + string.Join("&", query);
        using var request = CreateRequest(HttpMethod.Get, url);
        var response = await http.SendAsync(request);
        if (!response.IsSuccessStatusCode) return (null, await GetErrorAsync(response));
        return (await response.Content.ReadFromJsonAsync<List<ContractResponse>>(JsonOptions) ?? [], null);
    }

    public async Task<List<VehicleInspectionResponse>> GetBookingInspectionsAsync(int bookingId)
    {
        using var request = CreateRequest(HttpMethod.Get, $"/api/bookings/{bookingId}/inspections");
        var response = await http.SendAsync(request);
        return response.IsSuccessStatusCode
            ? await response.Content.ReadFromJsonAsync<List<VehicleInspectionResponse>>(JsonOptions) ?? []
            : [];
    }

    public async Task<(BookingResponse? Data, string? Error)> UpdateBookingStatusAsync(int id, string status, string? note)
    {
        using var request = CreateRequest(HttpMethod.Patch, $"/api/bookings/{id}/status");
        request.Content = JsonContent.Create(new UpdateBookingStatusRequest(status, note));
        var response = await http.SendAsync(request);
        if (!response.IsSuccessStatusCode) return (null, await GetErrorAsync(response));
        return (await response.Content.ReadFromJsonAsync<BookingResponse>(JsonOptions), null);
    }

    public async Task<(ReviewResponse? Data, string? Error, int StatusCode)> CreateReviewAsync(
        int bookingId, CreateReviewRequest request)
    {
        using var httpRequest = CreateRequest(HttpMethod.Post, $"/api/bookings/{bookingId}/reviews");
        httpRequest.Content = JsonContent.Create(request);
        var response = await http.SendAsync(httpRequest);
        var code = (int)response.StatusCode;
        if (!response.IsSuccessStatusCode)
            return (null, await GetErrorAsync(response), code);
        var data = await response.Content.ReadFromJsonAsync<ReviewResponse>(JsonOptions);
        return data is null ? (null, "Phản hồi không hợp lệ.", code) : (data, null, code);
    }

    public async Task<(BookingResponse? Data, string? Error)> ConfirmBookingAsync(int id)
    {
        using var request = CreateRequest(HttpMethod.Post, $"/api/dispatch/bookings/{id}/confirm");
        var response = await http.SendAsync(request);
        if (!response.IsSuccessStatusCode) return (null, await GetErrorAsync(response));
        return (await response.Content.ReadFromJsonAsync<BookingResponse>(JsonOptions), null);
    }

    public async Task<(DispatchFleetStatusResponse? Data, string? Error)> GetFleetStatusAsync()
    {
        using var request = CreateRequest(HttpMethod.Get, "/api/dispatch/fleet-status");
        var response = await http.SendAsync(request);
        if (!response.IsSuccessStatusCode) return (null, await GetErrorAsync(response));
        return (await response.Content.ReadFromJsonAsync<DispatchFleetStatusResponse>(JsonOptions), null);
    }

    public async Task<(DispatchAssignableResponse? Data, string? Error)> GetAssignableAsync(int bookingId)
    {
        using var request = CreateRequest(HttpMethod.Get, $"/api/dispatch/bookings/{bookingId}/assignable");
        var response = await http.SendAsync(request);
        if (!response.IsSuccessStatusCode) return (null, await GetErrorAsync(response));
        return (await response.Content.ReadFromJsonAsync<DispatchAssignableResponse>(JsonOptions), null);
    }

    public async Task<(BookingResponse? Data, string? Error, AssignConflictResponse? Conflict)> AssignTripAsync(int id, AssignTripRequest body)
    {
        using var request = CreateRequest(HttpMethod.Post, $"/api/dispatch/bookings/{id}/assign");
        request.Content = JsonContent.Create(body);
        var response = await http.SendAsync(request);
        if (response.IsSuccessStatusCode)
            return (await response.Content.ReadFromJsonAsync<BookingResponse>(JsonOptions), null, null);

        var json = await response.Content.ReadAsStringAsync();
        try
        {
            var conflict = JsonSerializer.Deserialize<AssignConflictResponse>(json, JsonOptions);
            if (conflict is not null && !string.IsNullOrEmpty(conflict.ConflictType))
                return (null, conflict.Message, conflict);
        }
        catch { /* not a conflict payload */ }

        try
        {
            var error = JsonSerializer.Deserialize<ApiError>(json, JsonOptions);
            if (!string.IsNullOrEmpty(error?.Message))
                return (null, error.Message, null);
        }
        catch { }

        return (null, $"Loi API ({(int)response.StatusCode})", null);
    }

    public async Task<(BookingResponse? Data, string? Error)> HandoverBookingAsync(int id, VehicleConditionRequest? condition = null)
    {
        using var request = CreateRequest(HttpMethod.Post, $"/api/dispatch/bookings/{id}/handover");
        ApplyConditionBody(request, condition);
        var response = await http.SendAsync(request);
        if (!response.IsSuccessStatusCode) return (null, await GetErrorAsync(response));
        return (await response.Content.ReadFromJsonAsync<BookingResponse>(JsonOptions), null);
    }

    public async Task<(BookingResponse? Data, string? Error)> CompleteSelfDriveAsync(int id, VehicleConditionRequest? condition = null)
    {
        using var request = CreateRequest(HttpMethod.Post, $"/api/dispatch/bookings/{id}/complete");
        ApplyConditionBody(request, condition);
        var response = await http.SendAsync(request);
        if (!response.IsSuccessStatusCode) return (null, await GetErrorAsync(response));
        return (await response.Content.ReadFromJsonAsync<BookingResponse>(JsonOptions), null);
    }

    /// <summary>Deposit receipts + trip invoice of a booking (owner / admin / dispatcher).</summary>
    public async Task<List<InvoiceDocumentResponse>> GetBookingInvoicesAsync(int bookingId)
    {
        using var request = CreateRequest(HttpMethod.Get, $"/api/bookings/{bookingId}/invoices");
        var response = await http.SendAsync(request);
        return response.IsSuccessStatusCode
            ? await response.Content.ReadFromJsonAsync<List<InvoiceDocumentResponse>>(JsonOptions) ?? []
            : [];
    }

    /// <summary>Admin: email the deposit receipt of a paid payment again.</summary>
    public async Task<(InvoiceSendResponse? Data, string? Error)> ResendDepositReceiptAsync(int paymentId)
    {
        using var request = CreateRequest(HttpMethod.Post, $"/api/admin/invoices/deposit/{paymentId}/send");
        var response = await http.SendAsync(request);
        if (!response.IsSuccessStatusCode) return (null, await GetErrorAsync(response));
        return (await response.Content.ReadFromJsonAsync<InvoiceSendResponse>(JsonOptions), null);
    }

    /// <summary>Public chatbot (anonymous allowed): vehicle search via real availability + written FAQ.</summary>
    /// <summary>Customer: favourite cars, newest first; null when the API call fails.</summary>
    public async Task<List<VehicleResponse>?> GetFavoritesAsync()
    {
        using var request = CreateRequest(HttpMethod.Get, "/api/favorites");
        var response = await http.SendAsync(request);
        return response.IsSuccessStatusCode
            ? await response.Content.ReadFromJsonAsync<List<VehicleResponse>>(JsonOptions)
            : null;
    }

    public async Task<bool> SetFavoriteAsync(int vehicleId, bool on)
    {
        using var request = CreateRequest(on ? HttpMethod.Put : HttpMethod.Delete, $"/api/favorites/{vehicleId}");
        var response = await http.SendAsync(request);
        return response.IsSuccessStatusCode;
    }

    /// <summary>Customer: saved chat with the assistant, oldest first (empty for guests / on error).</summary>
    public async Task<List<ChatbotHistoryItem>> GetChatbotHistoryAsync()
    {
        using var request = CreateRequest(HttpMethod.Get, "/api/chatbot/history");
        var response = await http.SendAsync(request);
        return response.IsSuccessStatusCode
            ? await response.Content.ReadFromJsonAsync<List<ChatbotHistoryItem>>(JsonOptions) ?? []
            : [];
    }

    public async Task<bool> ClearChatbotHistoryAsync()
    {
        using var request = CreateRequest(HttpMethod.Delete, "/api/chatbot/history");
        var response = await http.SendAsync(request);
        return response.IsSuccessStatusCode;
    }

    public async Task<(ChatbotAskResponse? Data, string? Error)> AskChatbotAsync(string message)
    {
        using var request = CreateRequest(HttpMethod.Post, "/api/chatbot/ask");
        request.Content = JsonContent.Create(new { message });
        var response = await http.SendAsync(request);
        if (!response.IsSuccessStatusCode) return (null, await GetErrorAsync(response));
        return (await response.Content.ReadFromJsonAsync<ChatbotAskResponse>(JsonOptions), null);
    }

    public async Task<(List<NotificationResponse> Data, string? Error)> GetNotificationsAsync()
    {
        using var request = CreateRequest(HttpMethod.Get, "/api/notifications");
        var response = await http.SendAsync(request);
        if (!response.IsSuccessStatusCode) return ([], await GetErrorAsync(response));
        return (await response.Content.ReadFromJsonAsync<List<NotificationResponse>>(JsonOptions) ?? [], null);
    }

    public async Task<(NotificationResponse? Data, string? Error)> MarkNotificationReadAsync(int id)
    {
        using var request = CreateRequest(HttpMethod.Patch, $"/api/notifications/{id}/read");
        var response = await http.SendAsync(request);
        if (!response.IsSuccessStatusCode) return (null, await GetErrorAsync(response));
        return (await response.Content.ReadFromJsonAsync<NotificationResponse>(JsonOptions), null);
    }

    public async Task<(int Updated, string? Error)> MarkAllNotificationsReadAsync()
    {
        using var request = CreateRequest(HttpMethod.Patch, "/api/notifications/read-all");
        var response = await http.SendAsync(request);
        if (!response.IsSuccessStatusCode) return (0, await GetErrorAsync(response));
        var body = await response.Content.ReadFromJsonAsync<MarkAllReadResponse>(JsonOptions);
        return (body?.Updated ?? 0, null);
    }

    public async Task<(List<IncidentResponse> Data, string? Error)> GetDispatchIncidentsAsync(
        int? bookingId = null, string? status = null)
    {
        var parts = new List<string>();
        if (bookingId is int bid) parts.Add($"bookingId={bid}");
        if (!string.IsNullOrWhiteSpace(status)) parts.Add($"status={Uri.EscapeDataString(status)}");
        var url = parts.Count == 0 ? "/api/dispatch/incidents" : "/api/dispatch/incidents?" + string.Join("&", parts);
        using var request = CreateRequest(HttpMethod.Get, url);
        var response = await http.SendAsync(request);
        if (!response.IsSuccessStatusCode) return ([], await GetErrorAsync(response));
        return (await response.Content.ReadFromJsonAsync<List<IncidentResponse>>(JsonOptions) ?? [], null);
    }

    // ---- Licence / ID-card photos (plan1.md Phần F) ----

    public async Task<List<UserDocumentResponse>> GetMyDocumentsAsync()
    {
        using var request = CreateRequest(HttpMethod.Get, "/api/documents/me");
        var response = await http.SendAsync(request);
        return response.IsSuccessStatusCode
            ? await response.Content.ReadFromJsonAsync<List<UserDocumentResponse>>(JsonOptions) ?? []
            : [];
    }

    public async Task<List<UserDocumentResponse>> GetDocumentsAsync(int? userId = null, string? status = null)
    {
        var parts = new List<string>();
        if (userId is int uid) parts.Add($"userId={uid}");
        if (!string.IsNullOrWhiteSpace(status)) parts.Add($"status={Uri.EscapeDataString(status)}");
        using var request = CreateRequest(HttpMethod.Get, "/api/documents" + (parts.Count == 0 ? "" : "?" + string.Join("&", parts)));
        var response = await http.SendAsync(request);
        return response.IsSuccessStatusCode
            ? await response.Content.ReadFromJsonAsync<List<UserDocumentResponse>>(JsonOptions) ?? []
            : [];
    }

    public async Task<(UserDocumentResponse? Data, string? Error)> UploadDocumentAsync(
        string type, Stream file, string fileName, string? contentType, int? licenseId = null)
    {
        using var request = CreateRequest(HttpMethod.Post, "/api/documents");
        var content = new StreamContent(file);
        content.Headers.ContentType = new MediaTypeHeaderValue(string.IsNullOrWhiteSpace(contentType) ? "application/octet-stream" : contentType);
        var form = new MultipartFormDataContent { { new StringContent(type), "type" }, { content, "file", fileName } };
        if (licenseId is int lid)
            form.Add(new StringContent(lid.ToString()), "licenseId");
        request.Content = form;
        var response = await http.SendAsync(request);
        if (!response.IsSuccessStatusCode) return (null, await GetErrorAsync(response) ?? "Không tải được ảnh lên.");
        return (await response.Content.ReadFromJsonAsync<UserDocumentResponse>(JsonOptions), null);
    }

    /// <summary>The photo bytes, fetched with the signed-in user's token (Backend decides who may see it).</summary>
    public async Task<(byte[]? Bytes, string? ContentType, int Status)> GetDocumentFileAsync(int documentId)
    {
        using var request = CreateRequest(HttpMethod.Get, $"/api/documents/{documentId}/file");
        var response = await http.SendAsync(request);
        if (!response.IsSuccessStatusCode) return (null, null, (int)response.StatusCode);
        return (await response.Content.ReadAsByteArrayAsync(), response.Content.Headers.ContentType?.MediaType, 200);
    }

    public async Task<(UserDocumentResponse? Data, string? Error)> ReviewDocumentAsync(int documentId, bool approve, string? reason)
    {
        using var request = CreateRequest(HttpMethod.Post, $"/api/documents/{documentId}/review");
        request.Content = JsonContent.Create(new { approve, reason });
        var response = await http.SendAsync(request);
        if (!response.IsSuccessStatusCode) return (null, await GetErrorAsync(response) ?? "Không lưu được kết quả duyệt.");
        return (await response.Content.ReadFromJsonAsync<UserDocumentResponse>(JsonOptions), null);
    }

    // ---- Self-drive customer licence (plan1.md Phần E) ----

    public async Task<CustomerLicenseResponse?> GetMyLicenseAsync(DateTime? endDate = null)
    {
        var url = "/api/customers/me/license" + (endDate is DateTime e ? $"?endDate={Uri.EscapeDataString(e.ToString("yyyy-MM-ddTHH:mm:ss"))}" : "");
        using var request = CreateRequest(HttpMethod.Get, url);
        var response = await http.SendAsync(request);
        return response.IsSuccessStatusCode ? await response.Content.ReadFromJsonAsync<CustomerLicenseResponse>(JsonOptions) : null;
    }

    public async Task<(CustomerLicenseResponse? Data, string? Error)> UpdateMyLicenseAsync(
        string? number, string? licenseClass, DateOnly? issueDate, DateOnly? expiry)
    {
        using var request = CreateRequest(HttpMethod.Put, "/api/customers/me/license");
        request.Content = JsonContent.Create(new { licenseNumber = number, licenseClass, licenseIssueDate = issueDate, licenseExpiry = expiry });
        var response = await http.SendAsync(request);
        if (!response.IsSuccessStatusCode) return (null, await GetErrorAsync(response) ?? "Không lưu được thông tin bằng lái.");
        return (await response.Content.ReadFromJsonAsync<CustomerLicenseResponse>(JsonOptions), null);
    }

    /// <summary>Phase 9: add a licence (licenseId null) or correct one licence of the signed-in customer.</summary>
    public async Task<(CustomerLicenseResponse? Data, string? Error)> SaveMyLicenceAsync(
        int? licenseId, string? number, string? licenseClass, DateOnly? issueDate, DateOnly? expiry)
    {
        using var request = licenseId is int id
            ? CreateRequest(HttpMethod.Put, $"/api/customers/me/licenses/{id}")
            : CreateRequest(HttpMethod.Post, "/api/customers/me/licenses");
        request.Content = JsonContent.Create(new { licenseNumber = number, licenseClass, licenseIssueDate = issueDate, licenseExpiry = expiry });
        var response = await http.SendAsync(request);
        if (!response.IsSuccessStatusCode) return (null, await GetErrorAsync(response) ?? "Không lưu được bằng lái.");
        return (await response.Content.ReadFromJsonAsync<CustomerLicenseResponse>(JsonOptions), null);
    }

    /// <summary>Phase 9: approve / reject one licence of a customer (dispatcher or admin).</summary>
    public async Task<(CustomerLicenseResponse? Data, string? Error)> ReviewCustomerLicenceAsync(
        int customerId, int licenseId, bool approve, string? reason, bool asAdmin = false)
    {
        using var request = CreateRequest(HttpMethod.Post, asAdmin
            ? $"/api/admin/customers/{customerId}/licenses/{licenseId}/review"
            : $"/api/dispatch/customer-licenses/{customerId}/licenses/{licenseId}/review");
        request.Content = JsonContent.Create(new { approve, reason });
        var response = await http.SendAsync(request);
        if (!response.IsSuccessStatusCode) return (null, await GetErrorAsync(response) ?? "Không duyệt được bằng lái.");
        return (await response.Content.ReadFromJsonAsync<CustomerLicenseResponse>(JsonOptions), null);
    }

    /// <summary>Phase 9: step 1 (photos) or step 2 (original) for one licence of a driver.</summary>
    public async Task<(DriverVerificationResponse? Data, string? Error)> ReviewDriverLicenceAsync(
        int driverId, int licenseId, bool photosStep, bool ok, string? reason)
    {
        using var request = CreateRequest(HttpMethod.Post,
            $"/api/dispatch/driver-verifications/{driverId}/licenses/{licenseId}/{(photosStep ? "photos" : "verify")}");
        request.Content = photosStep ? JsonContent.Create(new { accept = ok, reason }) : JsonContent.Create(new { verified = ok, reason });
        var response = await http.SendAsync(request);
        if (!response.IsSuccessStatusCode) return (null, await GetErrorAsync(response) ?? "Không duyệt được bằng lái.");
        return (await response.Content.ReadFromJsonAsync<DriverVerificationResponse>(JsonOptions), null);
    }

    public async Task<List<LicenseClassOption>> GetLicenseClassesAsync()
    {
        using var request = CreateRequest(HttpMethod.Get, "/api/drivers/license-classes");
        var response = await http.SendAsync(request);
        return response.IsSuccessStatusCode
            ? await response.Content.ReadFromJsonAsync<List<LicenseClassOption>>(JsonOptions) ?? []
            : [];
    }

    /// <param name="asAdmin">Admin reviews through /api/admin/customers (same rules, same service).</param>
    public async Task<List<CustomerLicenseResponse>> GetCustomerLicensesAsync(string? status, bool asAdmin = false)
    {
        var url = (asAdmin ? "/api/admin/customers/licenses" : "/api/dispatch/customer-licenses")
            + (string.IsNullOrWhiteSpace(status) ? "" : $"?status={Uri.EscapeDataString(status)}");
        using var request = CreateRequest(HttpMethod.Get, url);
        var response = await http.SendAsync(request);
        return response.IsSuccessStatusCode
            ? await response.Content.ReadFromJsonAsync<List<CustomerLicenseResponse>>(JsonOptions) ?? []
            : [];
    }

    public async Task<CustomerLicenseResponse?> GetCustomerLicenseAsync(int customerId, bool asAdmin = false)
    {
        using var request = CreateRequest(HttpMethod.Get, asAdmin
            ? $"/api/admin/customers/{customerId}/license"
            : $"/api/dispatch/customer-licenses/{customerId}");
        var response = await http.SendAsync(request);
        return response.IsSuccessStatusCode ? await response.Content.ReadFromJsonAsync<CustomerLicenseResponse>(JsonOptions) : null;
    }

    public async Task<(CustomerLicenseResponse? Data, string? Error)> ReviewCustomerLicenseAsync(
        int customerId, bool approve, string? reason, bool asAdmin = false)
    {
        using var request = CreateRequest(HttpMethod.Post, asAdmin
            ? $"/api/admin/customers/{customerId}/license/review"
            : $"/api/dispatch/customer-licenses/{customerId}/review");
        request.Content = JsonContent.Create(new { approve, reason });
        var response = await http.SendAsync(request);
        if (!response.IsSuccessStatusCode) return (null, await GetErrorAsync(response) ?? "Không lưu được kết quả duyệt bằng lái.");
        return (await response.Content.ReadFromJsonAsync<CustomerLicenseResponse>(JsonOptions), null);
    }

    // ---- Driver licence verification (plan1.md Phần D) ----

    public async Task<List<DriverVerificationResponse>> GetDriverVerificationsAsync(string? status)
    {
        var url = "/api/dispatch/driver-verifications" + (string.IsNullOrWhiteSpace(status) ? "" : $"?status={Uri.EscapeDataString(status)}");
        using var request = CreateRequest(HttpMethod.Get, url);
        var response = await http.SendAsync(request);
        return response.IsSuccessStatusCode
            ? await response.Content.ReadFromJsonAsync<List<DriverVerificationResponse>>(JsonOptions) ?? []
            : [];
    }

    public async Task<(DriverVerificationResponse? Data, string? Error)> ReviewDriverPhotosAsync(int driverId, bool accept, string? reason)
    {
        using var request = CreateRequest(HttpMethod.Post, $"/api/dispatch/driver-verifications/{driverId}/photos");
        request.Content = JsonContent.Create(new { accept, reason });
        var response = await http.SendAsync(request);
        if (!response.IsSuccessStatusCode) return (null, await GetErrorAsync(response) ?? "Không lưu được kết quả duyệt ảnh.");
        return (await response.Content.ReadFromJsonAsync<DriverVerificationResponse>(JsonOptions), null);
    }

    public async Task<(DriverVerificationResponse? Data, string? Error)> VerifyDriverAsync(int driverId, bool verified, string? reason)
    {
        using var request = CreateRequest(HttpMethod.Post, $"/api/dispatch/driver-verifications/{driverId}/verify");
        request.Content = JsonContent.Create(new { verified, reason });
        var response = await http.SendAsync(request);
        if (!response.IsSuccessStatusCode) return (null, await GetErrorAsync(response) ?? "Không lưu được kết quả xác minh.");
        return (await response.Content.ReadFromJsonAsync<DriverVerificationResponse>(JsonOptions), null);
    }

    // ---- Two-sided vehicle check on with-driver trips (plan1.md Phần A) ----

    public async Task<(VehicleInspectionResponse? Data, string? Error)> SavePreHandoverAsync(int bookingId, VehicleConditionRequest condition)
    {
        using var request = CreateRequest(HttpMethod.Post, $"/api/dispatch/bookings/{bookingId}/pre-handover");
        request.Content = JsonContent.Create(condition);
        var response = await http.SendAsync(request);
        if (!response.IsSuccessStatusCode) return (null, await GetErrorAsync(response) ?? "Không lưu được biên bản trước giao.");
        return (await response.Content.ReadFromJsonAsync<VehicleInspectionResponse>(JsonOptions), null);
    }

    public async Task<(IncidentResponse? Data, string? Error)> ReportIncidentAsDispatcherAsync(int bookingId, CreateIncidentRequest body)
    {
        using var request = CreateRequest(HttpMethod.Post, $"/api/dispatch/bookings/{bookingId}/incidents");
        request.Content = JsonContent.Create(body);
        var response = await http.SendAsync(request);
        if (!response.IsSuccessStatusCode) return (null, await GetErrorAsync(response) ?? "Không ghi được sự cố.");
        return (await response.Content.ReadFromJsonAsync<IncidentResponse>(JsonOptions), null);
    }

    public async Task<(BookingResponse? Data, string? Error)> SettleBookingAsync(int bookingId, SettleBookingRequest body)
    {
        using var request = CreateRequest(HttpMethod.Post, $"/api/dispatch/bookings/{bookingId}/settle");
        request.Content = JsonContent.Create(body);
        var response = await http.SendAsync(request);
        if (!response.IsSuccessStatusCode) return (null, await GetErrorAsync(response) ?? "Không chốt được quyết toán.");
        return (await response.Content.ReadFromJsonAsync<BookingResponse>(JsonOptions), null);
    }

    // ---- Vehicle change (plan1.md Phần I) ----

    /// <summary>C6 demo: what if this running trip came back N hours late? (nothing is saved)</summary>
    public async Task<(LateReturnRiskResponse? Data, string? Error)> SimulateLateReturnAsync(int bookingId, double hours)
    {
        using var request = CreateRequest(HttpMethod.Post, $"/api/dispatch/bookings/{bookingId}/simulate-late-return");
        request.Content = JsonContent.Create(new { hours });
        var response = await http.SendAsync(request);
        if (!response.IsSuccessStatusCode) return (null, await GetErrorAsync(response) ?? "Không giả lập được trả trễ.");
        return (await response.Content.ReadFromJsonAsync<LateReturnRiskResponse>(JsonOptions), null);
    }

    /// <summary>C6: running trips already past their planned end and the next trips they block.</summary>
    public async Task<List<LateReturnRiskResponse>> GetLateReturnRisksAsync()
    {
        using var request = CreateRequest(HttpMethod.Get, "/api/dispatch/late-return-risks");
        var response = await http.SendAsync(request);
        if (!response.IsSuccessStatusCode) return [];
        return await response.Content.ReadFromJsonAsync<List<LateReturnRiskResponse>>(JsonOptions) ?? [];
    }

    public async Task<(VehicleChangeOptionsResponse? Data, string? Error)> GetVehicleChangeOptionsAsync(int bookingId)
    {
        using var request = CreateRequest(HttpMethod.Get, $"/api/dispatch/bookings/{bookingId}/vehicle-change-options");
        var response = await http.SendAsync(request);
        if (!response.IsSuccessStatusCode) return (null, await GetErrorAsync(response) ?? "Không tải được danh sách xe thay thế.");
        return (await response.Content.ReadFromJsonAsync<VehicleChangeOptionsResponse>(JsonOptions), null);
    }

    public async Task<(VehicleChangeResponse? Data, string? Error)> ChangeVehicleAsync(int bookingId, ChangeVehicleRequest body)
    {
        using var request = CreateRequest(HttpMethod.Post, $"/api/dispatch/bookings/{bookingId}/vehicle-change");
        request.Content = JsonContent.Create(body);
        var response = await http.SendAsync(request);
        if (!response.IsSuccessStatusCode) return (null, await GetErrorAsync(response) ?? "Không đổi được xe.");
        return (await response.Content.ReadFromJsonAsync<VehicleChangeResponse>(JsonOptions), null);
    }

    public async Task<List<VehicleChangeResponse>> GetVehicleChangesAsync(int bookingId)
    {
        using var request = CreateRequest(HttpMethod.Get, $"/api/bookings/{bookingId}/vehicle-changes");
        var response = await http.SendAsync(request);
        return response.IsSuccessStatusCode
            ? await response.Content.ReadFromJsonAsync<List<VehicleChangeResponse>>(JsonOptions) ?? []
            : [];
    }

    public async Task<List<InspectionDisputeResponse>> GetInspectionDisputesAsync(int? bookingId = null, string? status = null)
    {
        var parts = new List<string>();
        if (bookingId is int bid) parts.Add($"bookingId={bid}");
        if (!string.IsNullOrWhiteSpace(status)) parts.Add($"status={Uri.EscapeDataString(status)}");
        var url = "/api/dispatch/inspection-disputes" + (parts.Count == 0 ? "" : "?" + string.Join("&", parts));
        using var request = CreateRequest(HttpMethod.Get, url);
        var response = await http.SendAsync(request);
        if (!response.IsSuccessStatusCode) return [];
        return await response.Content.ReadFromJsonAsync<List<InspectionDisputeResponse>>(JsonOptions) ?? [];
    }

    public async Task<(InspectionDisputeResponse? Data, string? Error)> ResolveInspectionDisputeAsync(int disputeId, string? note)
    {
        using var request = CreateRequest(HttpMethod.Post, $"/api/dispatch/inspection-disputes/{disputeId}/resolve");
        request.Content = JsonContent.Create(new { note });
        var response = await http.SendAsync(request);
        if (!response.IsSuccessStatusCode) return (null, await GetErrorAsync(response) ?? "Không cập nhật được báo sai lệch.");
        return (await response.Content.ReadFromJsonAsync<InspectionDisputeResponse>(JsonOptions), null);
    }

    public async Task<(VehicleInspectionResponse? Data, string? Error)> VerifyReturnAsync(int inspectionId, string result, string? note)
    {
        using var request = CreateRequest(HttpMethod.Post, $"/api/dispatch/inspections/{inspectionId}/verify");
        request.Content = JsonContent.Create(new { result, note });
        var response = await http.SendAsync(request);
        if (!response.IsSuccessStatusCode) return (null, await GetErrorAsync(response) ?? "Không lưu được kết quả đối chiếu.");
        return (await response.Content.ReadFromJsonAsync<VehicleInspectionResponse>(JsonOptions), null);
    }

    public async Task<(IncidentResponse? Data, string? Error)> ResolveIncidentAsync(int incidentId, string? note)
    {
        using var request = CreateRequest(HttpMethod.Post, $"/api/dispatch/incidents/{incidentId}/resolve");
        request.Content = JsonContent.Create(new ResolveIncidentRequest(note));
        var response = await http.SendAsync(request);
        if (!response.IsSuccessStatusCode) return (null, await GetErrorAsync(response) ?? "Không thể cập nhật sự cố.");
        return (await response.Content.ReadFromJsonAsync<IncidentResponse>(JsonOptions), null);
    }

    public async Task<(List<MaintenanceAlertResponse>? Data, string? Error)> GetMaintenanceAlertsWithStatusAsync()
    {
        using var request = CreateRequest(HttpMethod.Get, "/api/vehicles/maintenance-alerts");
        var response = await http.SendAsync(request);
        if (!response.IsSuccessStatusCode)
            return (null, await GetErrorAsync(response) ?? "Không thể tải cảnh báo bảo dưỡng.");
        return (await response.Content.ReadFromJsonAsync<List<MaintenanceAlertResponse>>(JsonOptions) ?? [], null);
    }

    public async Task<(List<IncidentResponse>? Data, string? Error)> GetAdminIncidentsAsync(
        int? bookingId = null, string? status = null)
    {
        var parts = new List<string>();
        if (bookingId is int bid) parts.Add($"bookingId={bid}");
        if (!string.IsNullOrWhiteSpace(status)) parts.Add($"status={Uri.EscapeDataString(status)}");
        var url = parts.Count == 0 ? "/api/admin/incidents" : "/api/admin/incidents?" + string.Join("&", parts);
        using var request = CreateRequest(HttpMethod.Get, url);
        var response = await http.SendAsync(request);
        if (!response.IsSuccessStatusCode)
            return (null, await GetErrorAsync(response) ?? "Không thể tải dữ liệu sự cố.");
        return (await response.Content.ReadFromJsonAsync<List<IncidentResponse>>(JsonOptions) ?? [], null);
    }

    public async Task<(List<VehicleInspectionResponse> Data, string? Error)> GetDispatchInspectionsAsync(int? bookingId = null)
    {
        var url = bookingId is int bid
            ? $"/api/dispatch/inspections?bookingId={bid}"
            : "/api/dispatch/inspections";
        using var request = CreateRequest(HttpMethod.Get, url);
        var response = await http.SendAsync(request);
        if (!response.IsSuccessStatusCode) return ([], await GetErrorAsync(response));
        return (await response.Content.ReadFromJsonAsync<List<VehicleInspectionResponse>>(JsonOptions) ?? [], null);
    }

    private static void ApplyConditionBody(HttpRequestMessage request, VehicleConditionRequest? condition)
    {
        var body = condition?.ForApi() ?? new VehicleConditionRequest();
        request.Content = JsonContent.Create(body, options: WriteJson);
    }

    public async Task<List<DriverResponse>> GetDriversAsync(string? status = "Available")
    {
        // null/empty => all drivers (GET /api/drivers); default remains Available for callers that omit status.
        var url = string.IsNullOrWhiteSpace(status)
            ? "/api/drivers"
            : $"/api/drivers?status={Uri.EscapeDataString(status)}";
        using var request = CreateRequest(HttpMethod.Get, url);
        var response = await http.SendAsync(request);
        return response.IsSuccessStatusCode ? await response.Content.ReadFromJsonAsync<List<DriverResponse>>(JsonOptions) ?? [] : [];
    }

    public async Task<List<AdminVehicleTypeResponse>> GetAdminVehicleTypesAsync()
    {
        using var request = CreateRequest(HttpMethod.Get, "/api/admin/vehicle-types");
        var response = await http.SendAsync(request);
        return response.IsSuccessStatusCode
            ? await response.Content.ReadFromJsonAsync<List<AdminVehicleTypeResponse>>(JsonOptions) ?? []
            : [];
    }

    public async Task<AdminVehicleTypeResponse?> GetAdminVehicleTypeAsync(int id)
    {
        using var request = CreateRequest(HttpMethod.Get, $"/api/admin/vehicle-types/{id}");
        var response = await http.SendAsync(request);
        return response.IsSuccessStatusCode
            ? await response.Content.ReadFromJsonAsync<AdminVehicleTypeResponse>(JsonOptions)
            : null;
    }

    public async Task<(AdminVehicleTypeResponse? Data, string? Error)> UpdateVehicleTypePricingAsync(
        int id, UpdateVehicleTypePricingRequest body)
    {
        using var request = CreateRequest(HttpMethod.Put, $"/api/admin/vehicle-types/{id}");
        request.Content = JsonContent.Create(body);
        var response = await http.SendAsync(request);
        if (!response.IsSuccessStatusCode) return (null, await GetErrorAsync(response));
        return (await response.Content.ReadFromJsonAsync<AdminVehicleTypeResponse>(JsonOptions), null);
    }

    public async Task<(DashboardResponse? Data, string? Error)> GetAdminDashboardAsync(
        DateTime? from = null, DateTime? to = null)
    {
        var query = new List<string>();
        if (from is not null)
            query.Add($"from={Uri.EscapeDataString(from.Value.ToUniversalTime().ToString("o"))}");
        if (to is not null)
            query.Add($"to={Uri.EscapeDataString(to.Value.ToUniversalTime().ToString("o"))}");
        var url = query.Count == 0 ? "/api/admin/dashboard" : "/api/admin/dashboard?" + string.Join("&", query);
        using var request = CreateRequest(HttpMethod.Get, url);
        var response = await http.SendAsync(request);
        if (!response.IsSuccessStatusCode) return (null, await GetErrorAsync(response));
        return (await response.Content.ReadFromJsonAsync<DashboardResponse>(JsonOptions), null);
    }

    public async Task<(List<PaymentResponse>? Data, string? Error)> GetAdminPaymentsAsync(
        int? bookingId = null, string? status = null, string? paymentType = null)
    {
        var query = new List<string>();
        if (bookingId is not null) query.Add($"bookingId={bookingId.Value}");
        if (!string.IsNullOrWhiteSpace(status)) query.Add($"status={Uri.EscapeDataString(status)}");
        if (!string.IsNullOrWhiteSpace(paymentType)) query.Add($"paymentType={Uri.EscapeDataString(paymentType)}");
        var url = query.Count == 0 ? "/api/admin/payments" : "/api/admin/payments?" + string.Join("&", query);
        using var request = CreateRequest(HttpMethod.Get, url);
        var response = await http.SendAsync(request);
        if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
            return (null, await GetErrorAsync(response) ?? "Không tìm thấy đơn.");
        if (!response.IsSuccessStatusCode) return (null, await GetErrorAsync(response));
        return (await response.Content.ReadFromJsonAsync<List<PaymentResponse>>(JsonOptions) ?? [], null);
    }

    public async Task<(UserProfileResponse? Data, int StatusCode)> GetProfileWithStatusAsync()
    {
        using var request = CreateRequest(HttpMethod.Get, "/api/auth/me");
        var response = await http.SendAsync(request);
        var code = (int)response.StatusCode;
        if (!response.IsSuccessStatusCode) return (null, code);
        return (await response.Content.ReadFromJsonAsync<UserProfileResponse>(JsonOptions), code);
    }

    public async Task<(CustomerProfileResponse? Data, string? Error, int StatusCode)> GetCustomerProfileAsync()
    {
        using var request = CreateRequest(HttpMethod.Get, "/api/customers/me");
        var response = await http.SendAsync(request);
        var code = (int)response.StatusCode;
        if (!response.IsSuccessStatusCode)
            return (null, await GetErrorAsync(response) ?? "Không thể tải hồ sơ khách hàng.", code);
        return (await response.Content.ReadFromJsonAsync<CustomerProfileResponse>(JsonOptions), null, code);
    }

    public async Task<(CustomerProfileResponse? Data, string? Error, int StatusCode)> UpdateCustomerProfileAsync(
        UpdateCustomerProfileRequest body)
    {
        using var request = CreateRequest(HttpMethod.Put, "/api/customers/me");
        request.Content = JsonContent.Create(body);
        var response = await http.SendAsync(request);
        var code = (int)response.StatusCode;
        if (!response.IsSuccessStatusCode)
            return (null, await GetErrorAsync(response) ?? "Không thể cập nhật hồ sơ.", code);
        return (await response.Content.ReadFromJsonAsync<CustomerProfileResponse>(JsonOptions), null, code);
    }

    public async Task<(bool Success, string? Error)> ChangePasswordAsync(string oldPassword, string newPassword)
    {
        var (ok, error, _) = await ChangePasswordWithStatusAsync(oldPassword, newPassword);
        return (ok, error);
    }

    public async Task<(bool Success, string? Error, int StatusCode)> ChangePasswordWithStatusAsync(
        string oldPassword, string newPassword)
    {
        using var request = CreateRequest(HttpMethod.Post, "/api/auth/change-password");
        request.Content = JsonContent.Create(new ChangePasswordRequest(oldPassword, newPassword));
        var response = await http.SendAsync(request);
        var code = (int)response.StatusCode;
        return response.IsSuccessStatusCode
            ? (true, null, code)
            : (false, await GetErrorAsync(response), code);
    }

    public async Task<(AdminVehicleTypeResponse? Data, string? Error)> CreateVehicleTypeAsync(CreateVehicleTypeRequest body)
    {
        using var request = CreateRequest(HttpMethod.Post, "/api/admin/vehicle-types");
        request.Content = JsonContent.Create(body);
        var response = await http.SendAsync(request);
        if (!response.IsSuccessStatusCode) return (null, await GetErrorAsync(response));
        return (await response.Content.ReadFromJsonAsync<AdminVehicleTypeResponse>(JsonOptions), null);
    }

    public async Task<(bool Success, string? Error)> DeleteVehicleTypeAsync(int id)
    {
        using var request = CreateRequest(HttpMethod.Delete, $"/api/admin/vehicle-types/{id}");
        var response = await http.SendAsync(request);
        return response.IsSuccessStatusCode ? (true, null) : (false, await GetErrorAsync(response));
    }

    public async Task<List<AdminDriverResponse>> GetAdminDriversAsync()
    {
        var (data, _) = await GetAdminDriversWithStatusAsync();
        return data ?? [];
    }

    public async Task<(List<AdminDriverResponse>? Data, string? Error)> GetAdminDriversWithStatusAsync()
    {
        using var request = CreateRequest(HttpMethod.Get, "/api/admin/drivers");
        var response = await http.SendAsync(request);
        if (!response.IsSuccessStatusCode)
            return (null, await GetErrorAsync(response) ?? "Không thể tải dữ liệu tài xế.");
        var data = await response.Content.ReadFromJsonAsync<List<AdminDriverResponse>>(JsonOptions) ?? [];
        return (data, null);
    }

    public async Task<AdminDriverResponse?> GetAdminDriverAsync(int id)
    {
        using var request = CreateRequest(HttpMethod.Get, $"/api/admin/drivers/{id}");
        var response = await http.SendAsync(request);
        return response.IsSuccessStatusCode
            ? await response.Content.ReadFromJsonAsync<AdminDriverResponse>(JsonOptions)
            : null;
    }

    public async Task<(AdminDriverResponse? Data, string? Error)> CreateAdminDriverAsync(CreateAdminDriverRequest body)
    {
        using var request = CreateRequest(HttpMethod.Post, "/api/admin/drivers");
        request.Content = JsonContent.Create(body);
        var response = await http.SendAsync(request);
        if (!response.IsSuccessStatusCode) return (null, await GetErrorAsync(response));
        return (await response.Content.ReadFromJsonAsync<AdminDriverResponse>(JsonOptions), null);
    }

    public async Task<(AdminDriverResponse? Data, string? Error)> UpdateAdminDriverAsync(int id, UpdateAdminDriverRequest body)
    {
        using var request = CreateRequest(HttpMethod.Put, $"/api/admin/drivers/{id}");
        request.Content = JsonContent.Create(body);
        var response = await http.SendAsync(request);
        if (!response.IsSuccessStatusCode) return (null, await GetErrorAsync(response));
        return (await response.Content.ReadFromJsonAsync<AdminDriverResponse>(JsonOptions), null);
    }

    public async Task<(bool Success, string? Error)> DeleteAdminDriverAsync(int id)
    {
        using var request = CreateRequest(HttpMethod.Delete, $"/api/admin/drivers/{id}");
        var response = await http.SendAsync(request);
        return response.IsSuccessStatusCode ? (true, null) : (false, await GetErrorAsync(response));
    }

    public async Task<AdminCustomerListResponse> GetAdminCustomersAsync(
        string? keyword = null, int page = 1, int pageSize = 20)
    {
        var (data, _) = await GetAdminCustomersWithStatusAsync(keyword, page, pageSize);
        return data ?? new AdminCustomerListResponse([], 0, page, pageSize);
    }

    public async Task<(AdminCustomerListResponse? Data, string? Error)> GetAdminCustomersWithStatusAsync(
        string? keyword = null, int page = 1, int pageSize = 20)
    {
        var url = $"/api/admin/customers?page={page}&pageSize={pageSize}";
        if (!string.IsNullOrWhiteSpace(keyword))
            url += $"&keyword={Uri.EscapeDataString(keyword)}";
        using var request = CreateRequest(HttpMethod.Get, url);
        var response = await http.SendAsync(request);
        if (!response.IsSuccessStatusCode)
            return (null, await GetErrorAsync(response) ?? "Không thể tải dữ liệu khách hàng.");
        var data = await response.Content.ReadFromJsonAsync<AdminCustomerListResponse>(JsonOptions)
                   ?? new AdminCustomerListResponse([], 0, page, pageSize);
        return (data, null);
    }

    public async Task<(List<AdminCustomerResponse>? Items, string? Error)> GetAllAdminCustomersAsync(
        string? keyword = null)
    {
        var all = new List<AdminCustomerResponse>();
        var page = 1;
        const int pageSize = 100;
        while (true)
        {
            var (data, error) = await GetAdminCustomersWithStatusAsync(keyword, page, pageSize);
            if (error is not null) return (null, error);
            if (data is null) return (null, "Không thể tải dữ liệu khách hàng.");
            all.AddRange(data.Items);
            if (all.Count >= data.Total || data.Items.Count == 0) break;
            page++;
            if (page > 500) break;
        }
        return (all, null);
    }

    public async Task<AdminCustomerResponse?> GetAdminCustomerAsync(int id)
    {
        using var request = CreateRequest(HttpMethod.Get, $"/api/admin/customers/{id}");
        var response = await http.SendAsync(request);
        return response.IsSuccessStatusCode
            ? await response.Content.ReadFromJsonAsync<AdminCustomerResponse>(JsonOptions)
            : null;
    }

    public async Task<(AdminCustomerResponse? Data, string? Error)> CreateAdminCustomerAsync(CreateAdminCustomerRequest body)
    {
        using var request = CreateRequest(HttpMethod.Post, "/api/admin/customers");
        request.Content = JsonContent.Create(body);
        var response = await http.SendAsync(request);
        if (!response.IsSuccessStatusCode) return (null, await GetErrorAsync(response));
        return (await response.Content.ReadFromJsonAsync<AdminCustomerResponse>(JsonOptions), null);
    }

    public async Task<(AdminCustomerResponse? Data, string? Error)> UpdateAdminCustomerAsync(int id, UpdateAdminCustomerRequest body)
    {
        using var request = CreateRequest(HttpMethod.Put, $"/api/admin/customers/{id}");
        request.Content = JsonContent.Create(body);
        var response = await http.SendAsync(request);
        if (!response.IsSuccessStatusCode) return (null, await GetErrorAsync(response));
        return (await response.Content.ReadFromJsonAsync<AdminCustomerResponse>(JsonOptions), null);
    }

    public async Task<(bool Success, string? Error)> DeactivateAdminCustomerAsync(int id, string reason)
    {
        using var request = CreateRequest(HttpMethod.Delete, $"/api/admin/customers/{id}");
        request.Content = JsonContent.Create(new DeactivateCustomerRequest(reason));
        var response = await http.SendAsync(request);
        return response.IsSuccessStatusCode ? (true, null) : (false, await GetErrorAsync(response));
    }

    public async Task<(AdminCustomerResponse? Data, string? Error)> SetCustomerLockedAsync(int id, bool isLocked, string? reason = null)
    {
        using var request = CreateRequest(HttpMethod.Put, $"/api/admin/customers/{id}/lock");
        request.Content = JsonContent.Create(new LockCustomerRequest(isLocked, reason));
        var response = await http.SendAsync(request);
        if (!response.IsSuccessStatusCode) return (null, await GetErrorAsync(response));
        return (await response.Content.ReadFromJsonAsync<AdminCustomerResponse>(JsonOptions), null);
    }

    /// <summary>
    /// Step 4.2: Customer JWT → GET /api/recommendations?topK=…
    /// Does not send customerId (Backend reads it from JWT).
    /// </summary>
    public async Task<(RecommendationResponse? Data, string? Error, int StatusCode)> GetRecommendationsAsync(
        int topK = 5, DateTime? start = null, DateTime? end = null)
    {
        if (topK is < 1 or > 10)
            topK = 5;

        // Rental window (council review C3): Backend then drops cars already booked in that window.
        var url = $"/api/recommendations?topK={topK}";
        if (start is DateTime s && end is DateTime e && e > s)
            url += $"&startDate={Uri.EscapeDataString(s.ToString("yyyy-MM-ddTHH:mm:ss"))}&endDate={Uri.EscapeDataString(e.ToString("yyyy-MM-ddTHH:mm:ss"))}";
        using var request = CreateRequest(HttpMethod.Get, url);
        HttpResponseMessage response;
        try
        {
            response = await http.SendAsync(request);
        }
        catch (HttpRequestException)
        {
            return (null, "Không kết nối được Backend recommendation.", StatusCodes.Status503ServiceUnavailable);
        }
        catch (TaskCanceledException)
        {
            return (null, "Hết thời gian chờ dịch vụ recommendation.", StatusCodes.Status503ServiceUnavailable);
        }

        var code = (int)response.StatusCode;
        if (code == StatusCodes.Status401Unauthorized || code == StatusCodes.Status403Forbidden)
            return (null, await GetErrorAsync(response) ?? "Phiên đăng nhập hết hạn.", code);

        if (code == StatusCodes.Status503ServiceUnavailable)
            return (null, await GetErrorAsync(response) ?? "Dịch vụ Recommendation V7 tạm thời không khả dụng.", code);

        if (!response.IsSuccessStatusCode)
            return (null, await GetErrorAsync(response) ?? "Không lấy được gợi ý xe.", code);

        try
        {
            var data = await response.Content.ReadFromJsonAsync<RecommendationResponse>(JsonOptions);
            if (data is null)
                return (null, "Phản hồi recommendation trống.", StatusCodes.Status502BadGateway);
            return (data, null, StatusCodes.Status200OK);
        }
        catch (JsonException)
        {
            return (null, "Phản hồi recommendation không hợp lệ.", StatusCodes.Status502BadGateway);
        }
    }

    /// <summary>
    /// Step 4.5: POST /api/customer-vehicle-interactions — CustomerId from JWT only.
    /// History data; does not retrain V7 / Random Forest.
    /// </summary>
    public async Task<(CustomerVehicleInteractionResponse? Data, string? Error, int StatusCode)>
        CreateCustomerVehicleInteractionAsync(int vehicleId, string interactionType)
    {
        using var request = CreateRequest(HttpMethod.Post, "/api/customer-vehicle-interactions");
        request.Content = JsonContent.Create(new { vehicleId, interactionType });
        var response = await http.SendAsync(request);
        var code = (int)response.StatusCode;
        if (!response.IsSuccessStatusCode)
            return (null, await GetErrorAsync(response), code);

        var data = await response.Content.ReadFromJsonAsync<CustomerVehicleInteractionResponse>(JsonOptions);
        return (data, null, code);
    }

    // ---------- Admin CSV + reports (plan1.md Giai đoạn 3) ----------

    /// <summary>Admin: a CSV file from the Backend (template, export or report) with its file name.</summary>
    public async Task<(byte[]? Bytes, string? FileName, string? Error)> DownloadAdminCsvAsync(string path)
    {
        using var request = CreateRequest(HttpMethod.Get, path);
        var response = await http.SendAsync(request);
        if (!response.IsSuccessStatusCode) return (null, null, await GetErrorAsync(response));
        var name = response.Content.Headers.ContentDisposition?.FileNameStar
            ?? response.Content.Headers.ContentDisposition?.FileName?.Trim('"')
            ?? "du-lieu.csv";
        return (await response.Content.ReadAsByteArrayAsync(), name, null);
    }

    /// <summary>Admin: import a CSV of vehicles / customers / drivers; valid rows are created, the others reported.</summary>
    public async Task<(CsvImportResult? Data, string? Error)> ImportAdminCsvAsync(string entity, Stream file, string fileName)
    {
        using var request = CreateRequest(HttpMethod.Post, $"/api/admin/csv/{entity}/import");
        var content = new StreamContent(file);
        content.Headers.ContentType = new MediaTypeHeaderValue("text/csv");
        request.Content = new MultipartFormDataContent { { content, "file", fileName } };
        var response = await http.SendAsync(request);
        if (!response.IsSuccessStatusCode) return (null, await GetErrorAsync(response));
        return (await response.Content.ReadFromJsonAsync<CsvImportResult>(JsonOptions), null);
    }

    // ---------- Vehicle photos (plan1.md Giai đoạn 5) ----------

    public async Task<List<VehicleImageResponse>> GetVehicleImagesAsync(int vehicleId)
    {
        using var request = CreateRequest(HttpMethod.Get, $"/api/vehicles/{vehicleId}/images");
        var response = await http.SendAsync(request);
        return response.IsSuccessStatusCode
            ? await response.Content.ReadFromJsonAsync<List<VehicleImageResponse>>(JsonOptions) ?? []
            : [];
    }

    /// <summary>Admin: attach a photo URL to a vehicle; isPrimary makes it the car's main photo.</summary>
    public async Task<(VehicleImageResponse? Data, string? Error)> SaveVehicleImageAsync(
        int vehicleId, int? imageId, string imageUrl, string? imageType, bool isPrimary)
    {
        using var request = CreateRequest(imageId is null ? HttpMethod.Post : HttpMethod.Put,
            imageId is null ? $"/api/vehicles/{vehicleId}/images" : $"/api/vehicles/{vehicleId}/images/{imageId}");
        request.Content = JsonContent.Create(new { imageUrl, imageType, isPrimary, displayOrder = 0 }, options: WriteJson);
        var response = await http.SendAsync(request);
        if (!response.IsSuccessStatusCode) return (null, await GetErrorAsync(response));
        return (await response.Content.ReadFromJsonAsync<VehicleImageResponse>(JsonOptions), null);
    }
}