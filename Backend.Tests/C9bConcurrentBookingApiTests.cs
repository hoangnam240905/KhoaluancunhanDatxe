using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Backend.Constants;
using Backend.Data;
using Backend.DTOs.Auth;
using Backend.DTOs.Payments;
using Backend.Services;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Backend.Tests;

/// <summary>
/// Council review item C9b (plan 2026-12-07): two customers BOOK the same car at the same moment through the HTTP API.
/// Rule (unchanged): creating a booking does not lock or hold the car — only Assigned/InProgress or a deposit does
/// (ScheduleConflictService.OccupyingBookings). So both bookings are created; the deposit then decides (C9).
/// </summary>
public class C9bConcurrentBookingApiTests : IClassFixture<IsolatedApiFactory>
{
    private const int VehicleId = 2; // 4-seat car from DbSeeder
    private const string ConflictError = "Xe đã có lịch thuê khác trong khoảng thời gian này.";
    private readonly IsolatedApiFactory _factory;

    public C9bConcurrentBookingApiTests(IsolatedApiFactory factory) => _factory = factory;

    [Fact]
    public async Task T01_same_car_same_window_both_bookings_created_none_holds_then_one_deposit_wins()
    {
        var (token1, token2, dispatcher) = await LoginAllAsync();
        var start = DateTime.Today.AddDays(60).AddHours(8);

        // 1–2: both bookings leave at the same moment.
        var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var t1 = BookAsync(token1, start, gate.Task);
        var t2 = BookAsync(token2, start, gate.Task);
        gate.SetResult();
        var results = await Task.WhenAll(t1, t2);

        // 3: both 201 + Pending, and neither holds the car.
        Assert.All(results, r => Assert.True(r.Status == 201, $"booking → {r.Status} {r.Body}"));
        var ids = results.Select(r => r.BookingId!.Value).ToArray();
        await using (var db = OpenDb())
        {
            Assert.All(ids, id => Assert.Equal(BookingStatuses.Pending, db.Bookings.Single(b => b.BookingId == id).Status));
            var holding = await new ScheduleConflictService(db).ListOccupyingBookingsAsync();
            Assert.DoesNotContain(holding, b => ids.Contains(b.BookingId));
            Assert.False(await new ScheduleConflictService(db).HasVehicleConflictAsync(VehicleId, start, start.AddHours(4)));
        }

        // 4: bridge to C9 — the dispatcher confirms both; customer1 pays the deposit → holds the car; customer2 → 400.
        foreach (var id in ids)
            Assert.True((await Send(HttpMethod.Post, $"/api/dispatch/bookings/{id}/confirm", dispatcher)).IsSuccessStatusCode);
        var pay1 = await Send(HttpMethod.Post, "/api/payments", token1, Deposit(ids[0]));
        var pay2 = await Send(HttpMethod.Post, "/api/payments", token2, Deposit(ids[1]));
        Assert.Equal(201, (int)pay1.StatusCode);
        Assert.Equal(400, (int)pay2.StatusCode);
        Assert.Contains(ConflictError, await pay2.Content.ReadAsStringAsync());

        await using var check = OpenDb();
        Assert.Equal(1, check.Payments.Count(p => ids.Contains(p.BookingId) && p.PaymentType == PaymentTypes.Deposit));
        // The chosen car is stored on both bookings as intent (AssignedVehicleId); only the deposit makes a hold.
        var held = (await new ScheduleConflictService(check).ListOccupyingBookingsAsync()).Select(b => b.BookingId).ToList();
        Assert.Contains(ids[0], held);
        Assert.DoesNotContain(ids[1], held);
    }

    [Fact]
    public async Task T02_same_car_different_windows_both_bookings_and_both_deposits_succeed()
    {
        var (token1, token2, dispatcher) = await LoginAllAsync();
        var morning = DateTime.Today.AddDays(70).AddHours(6);
        var evening = morning.AddHours(10); // 6:00–10:00 and 16:00–20:00, far beyond the 2 h buffer

        var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var t1 = BookAsync(token1, morning, gate.Task);
        var t2 = BookAsync(token2, evening, gate.Task);
        gate.SetResult();
        var results = await Task.WhenAll(t1, t2);
        Assert.All(results, r => Assert.True(r.Status == 201, $"booking → {r.Status} {r.Body}"));
        var ids = results.Select(r => r.BookingId!.Value).ToArray();

        foreach (var id in ids)
            Assert.True((await Send(HttpMethod.Post, $"/api/dispatch/bookings/{id}/confirm", dispatcher)).IsSuccessStatusCode);
        Assert.Equal(201, (int)(await Send(HttpMethod.Post, "/api/payments", token1, Deposit(ids[0]))).StatusCode);
        Assert.Equal(201, (int)(await Send(HttpMethod.Post, "/api/payments", token2, Deposit(ids[1]))).StatusCode);

        await using var check = OpenDb();
        var held = (await new ScheduleConflictService(check).ListOccupyingBookingsAsync()).Select(b => b.BookingId).ToList();
        Assert.All(ids, id => Assert.Contains(id, held)); // each holds the car for its own window
    }

    // ---------- helpers ----------

    private async Task<(int Status, int? BookingId, string Body)> BookAsync(string token, DateTime start, Task gate)
    {
        using var request = Authed(HttpMethod.Post, "/api/bookings", token, new
        {
            vehicleTypeId = 1, pickupAddress = "A", dropoffAddress = "B",
            startDate = start, endDate = start.AddHours(4), estimatedDistance = 20,
            rentalMode = RentalModes.WithDriver, vehicleId = VehicleId
        });
        using var client = _factory.CreateClient();
        await gate;
        using var response = await client.SendAsync(request);
        var body = await response.Content.ReadAsStringAsync();
        int? id = response.IsSuccessStatusCode ? JsonDocument.Parse(body).RootElement.GetProperty("bookingId").GetInt32() : null;
        return ((int)response.StatusCode, id, body);
    }

    private static object Deposit(int bookingId)
        => new CreatePaymentRequest(bookingId, PaymentTypes.Deposit, PaymentMethods.Cash, null, VehicleId);

    private async Task<HttpResponseMessage> Send(HttpMethod method, string url, string token, object? body = null)
    {
        using var client = _factory.CreateClient();
        return await client.SendAsync(Authed(method, url, token, body));
    }

    private async Task<(string Customer1, string Customer2, string Dispatcher)> LoginAllAsync()
    {
        using var client = _factory.CreateClient();
        return (await LoginAsync(client, "customer1@gmail.com"), await LoginAsync(client, "customer2@gmail.com"),
            await LoginAsync(client, "dispatcher@carrental.vn"));
    }

    private static async Task<string> LoginAsync(HttpClient client, string email)
    {
        var response = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest(email, "Password123!"));
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<AuthResponse>())!.Token;
    }

    private static HttpRequestMessage Authed(HttpMethod method, string url, string token, object? body = null)
    {
        var request = new HttpRequestMessage(method, url);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        if (body is not null)
            request.Content = JsonContent.Create(body);
        return request;
    }

    private CarRentalDbContext OpenDb()
        => new(new DbContextOptionsBuilder<CarRentalDbContext>().UseSqlite($"Data Source={_factory.DbPath}").Options);
}
