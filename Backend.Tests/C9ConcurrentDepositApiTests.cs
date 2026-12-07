using System.Diagnostics;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Backend.Constants;
using Backend.Data;
using Backend.DTOs.Auth;
using Backend.DTOs.Bookings;
using Backend.DTOs.Payments;
using Backend.Services;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Backend.Tests;

/// <summary>
/// Council review 2026-12-05, item C9: two different customers pay the deposit for the same car at the same
/// moment through the real HTTP API → exactly one 201 and one 400, one deposit row, one booking holding the car.
/// Each test run plays 5 independent rounds (different dates) so a lucky interleaving cannot hide a race.
/// </summary>
public class C9ConcurrentDepositApiTests : IClassFixture<IsolatedApiFactory>
{
    private const int VehicleId = 2; // Type 1 (4-seat) car from DbSeeder
    private const string ConflictError = "Xe đã có lịch thuê khác trong khoảng thời gian này.";
    private readonly IsolatedApiFactory _factory;

    public C9ConcurrentDepositApiTests(IsolatedApiFactory factory) => _factory = factory;

    private static async Task<string> LoginAsync(HttpClient client, string email)
    {
        var response = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest(email, "Password123!"));
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<AuthResponse>())!.Token;
    }

    private CarRentalDbContext OpenDb()
        => new(new DbContextOptionsBuilder<CarRentalDbContext>()
            .UseSqlite($"Data Source={_factory.DbPath}").Options);

    private async Task<int> CreateConfirmedBookingAsync(int customerId, DateTime start)
    {
        await using var db = OpenDb();
        var bookings = new BookingService(db, new PricingService());
        var created = await bookings.CreateBookingAsync(customerId, new CreateBookingRequest(
            1, "A", "B", null, null, null, null, start, start.AddHours(4), 20, null, RentalModes.WithDriver, null));
        Assert.NotNull(created);
        var confirmed = await bookings.ConfirmPendingAsync(created!.BookingId, 2, "C9 test confirm");
        Assert.Equal(200, confirmed.StatusCode);
        return created.BookingId;
    }

    [Fact]
    public async Task Two_customers_deposit_same_vehicle_at_once_exactly_one_wins_5_rounds()
    {
        using var warmup = _factory.CreateClient(); // starts the host → schema + seed
        var token1 = await LoginAsync(warmup, "customer1@gmail.com");
        var token2 = await LoginAsync(warmup, "customer2@gmail.com");

        int customer1, customer2;
        await using (var db = OpenDb())
        {
            customer1 = db.Users.Single(u => u.Email == "customer1@gmail.com").UserId;
            customer2 = db.Users.Single(u => u.Email == "customer2@gmail.com").UserId;
        }

        for (var round = 1; round <= 5; round++)
        {
            var start = DateTime.Today.AddDays(90 + round * 3).AddHours(8);
            var bookingA = await CreateConfirmedBookingAsync(customer1, start);
            var bookingB = await CreateConfirmedBookingAsync(customer2, start);

            using var client1 = _factory.CreateClient();
            using var client2 = _factory.CreateClient();
            var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

            async Task<(int Status, string Body, long Ms)> PayAsync(HttpClient client, string token, int bookingId)
            {
                using var request = new HttpRequestMessage(HttpMethod.Post, "/api/payments")
                {
                    Content = JsonContent.Create(new CreatePaymentRequest(
                        bookingId, PaymentTypes.Deposit, PaymentMethods.Cash, null, VehicleId))
                };
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
                await gate.Task; // both requests leave together
                var sw = Stopwatch.StartNew();
                using var response = await client.SendAsync(request);
                var body = await response.Content.ReadAsStringAsync();
                return ((int)response.StatusCode, body, sw.ElapsedMilliseconds);
            }

            var total = Stopwatch.StartNew();
            var t1 = PayAsync(client1, token1, bookingA);
            var t2 = PayAsync(client2, token2, bookingB);
            gate.SetResult();
            var results = await Task.WhenAll(t1, t2);
            total.Stop();

            Assert.True(total.ElapsedMilliseconds < 1000, $"Round {round}: both deposits took {total.ElapsedMilliseconds} ms (> 1 s).");
            Assert.Equal(1, results.Count(r => r.Status == 201));
            Assert.Equal(1, results.Count(r => r.Status == 400));
            Assert.Contains(results, r => r.Status == 400 && r.Body.Contains(ConflictError));

            await using var check = OpenDb();
            Assert.Equal(1, check.Payments.Count(p =>
                (p.BookingId == bookingA || p.BookingId == bookingB) && p.PaymentType == PaymentTypes.Deposit));
            Assert.Equal(1, check.Bookings.Count(b =>
                (b.BookingId == bookingA || b.BookingId == bookingB) && b.AssignedVehicleId == VehicleId));
            Assert.Equal(VehicleStatuses.Available, check.Vehicles.Single(v => v.VehicleId == VehicleId).Status);
        }
    }
}
