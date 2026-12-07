using System.Diagnostics;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Backend.DTOs.Auth;
using Backend.Services;
using Microsoft.AspNetCore.SignalR.Client;
using Xunit;

namespace Backend.Tests;

/// <summary>
/// Council review 2026-12-05, item C10: a dispatcher action reaches the customer's screen in ≤ 1.5 s.
/// Measured end to end (HTTP call sent → SignalR event received), 10 rounds, every round must pass.
/// The real-network measurement on Kestrel is recorded in artifacts/ChayLai_2026-12-06 (c10tool).
/// </summary>
public class C10RealtimeLatencyTests
{
    private const double LimitMs = 1500;

    [Fact]
    public async Task Confirm_reaches_customer_within_1_5_s_in_10_rounds()
    {
        using var factory = new IsolatedApiFactory();
        var http = factory.CreateClient();
        var customer = await LoginAsync(http, "customer1@gmail.com");
        var dispatcher = await LoginAsync(http, "dispatcher@carrental.vn");

        TaskCompletionSource<long>? waiter = null;
        var waitFor = -1;
        var clock = Stopwatch.StartNew();
        await using var hub = new HubConnectionBuilder()
            .WithUrl(new Uri(factory.Server.BaseAddress!, "hubs/realtime"), o =>
            {
                o.HttpMessageHandlerFactory = _ => factory.Server.CreateHandler();
                o.AccessTokenProvider = () => Task.FromResult<string?>(customer);
            })
            .Build();
        hub.On<JsonElement>(SignalRRealtimePublisher.ClientMethod, e =>
        {
            if (e.GetProperty("eventType").GetString() == "BookingStatusChanged"
                && e.TryGetProperty("bookingId", out var b) && b.ValueKind == JsonValueKind.Number
                && b.GetInt32() == waitFor)
                waiter?.TrySetResult(clock.ElapsedTicks);
        });
        await hub.StartAsync();

        var timings = new List<double>();
        for (var round = 0; round <= 10; round++) // round 0 warms up JIT, not counted
        {
            var start = DateTime.Today.AddDays(120 + round * 2).AddHours(8);
            var created = await http.SendAsync(Authed(HttpMethod.Post, "/api/bookings", customer, new
            {
                vehicleTypeId = 1, pickupAddress = "A", dropoffAddress = "B",
                startDate = start, endDate = start.AddHours(6), estimatedDistance = 20, rentalMode = "WithDriver"
            }));
            created.EnsureSuccessStatusCode();
            var id = (await created.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("bookingId").GetInt32();

            waiter = new TaskCompletionSource<long>(TaskCreationOptions.RunContinuationsAsynchronously);
            waitFor = id;
            var t0 = clock.ElapsedTicks;
            var confirm = await http.SendAsync(Authed(HttpMethod.Post, $"/api/dispatch/bookings/{id}/confirm", dispatcher));
            confirm.EnsureSuccessStatusCode();
            var tick = await waiter.Task.WaitAsync(TimeSpan.FromSeconds(5));
            if (round > 0)
                timings.Add((tick - t0) * 1000.0 / Stopwatch.Frequency);
        }

        Assert.Equal(10, timings.Count);
        Assert.All(timings, ms => Assert.True(ms <= LimitMs, $"Realtime latency {ms:F0} ms > {LimitMs} ms"));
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
}
