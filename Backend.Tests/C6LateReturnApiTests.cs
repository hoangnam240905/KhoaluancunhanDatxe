using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Backend.DTOs.Auth;
using Xunit;

namespace Backend.Tests;

/// <summary>C6 endpoints: dispatcher only; unknown booking → 404; overdue list works on a fresh database.</summary>
public class C6LateReturnApiTests : IClassFixture<IsolatedApiFactory>
{
    private readonly IsolatedApiFactory _factory;

    public C6LateReturnApiTests(IsolatedApiFactory factory) => _factory = factory;

    [Fact]
    public async Task Endpoints_are_dispatcher_only_and_validate_the_booking()
    {
        var client = _factory.CreateClient();
        var dispatcher = await LoginAsync(client, "dispatcher@carrental.vn");
        var customer = await LoginAsync(client, "customer1@gmail.com");

        Assert.Equal(HttpStatusCode.Forbidden,
            (await client.SendAsync(Authed(HttpMethod.Get, "/api/dispatch/late-return-risks", customer))).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized,
            (await client.GetAsync("/api/dispatch/late-return-risks")).StatusCode);

        var list = await client.SendAsync(Authed(HttpMethod.Get, "/api/dispatch/late-return-risks", dispatcher));
        Assert.Equal(HttpStatusCode.OK, list.StatusCode);

        var missing = Authed(HttpMethod.Post, "/api/dispatch/bookings/999999/simulate-late-return", dispatcher);
        missing.Content = JsonContent.Create(new { hours = 1 });
        Assert.Equal(HttpStatusCode.NotFound, (await client.SendAsync(missing)).StatusCode);
    }

    private static async Task<string> LoginAsync(HttpClient client, string email)
    {
        var response = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest(email, "Password123!"));
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<AuthResponse>())!.Token;
    }

    private static HttpRequestMessage Authed(HttpMethod method, string url, string token)
    {
        var request = new HttpRequestMessage(method, url);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return request;
    }
}
