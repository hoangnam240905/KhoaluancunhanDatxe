using Backend.DTOs.Interactions;
using Backend.Entities;
using Backend.Services;
using Xunit;

namespace Backend.Tests;

/// <summary>
/// Council review 2026-12-05, item C4: web + app log VIEW (car page opened) and CLICK_BOOK ("Đặt xe" pressed).
/// Repeats of the same signal for the same car within 30 minutes are not written twice.
/// </summary>
public class C4InteractionLoggingTests
{
    private const int Customer = 3;

    [Theory]
    [InlineData("VIEW")]
    [InlineData("CLICK_BOOK")]
    public async Task Same_signal_within_30_minutes_is_written_once(string type)
    {
        using var iso = new IsolatedCarRentalDb();
        var service = new CustomerVehicleInteractionService(iso.Db);

        var first = await service.CreateAsync(Customer, new CreateCustomerVehicleInteractionRequest(2, type));
        var second = await service.CreateAsync(Customer, new CreateCustomerVehicleInteractionRequest(2, type.ToLowerInvariant()));

        Assert.Equal(201, first.Status);
        Assert.Equal(200, second.Status);
        Assert.Equal(first.Data!.InteractionId, second.Data!.InteractionId);
        Assert.Equal(1, iso.Db.CustomerVehicleInteractions.Count(i => i.CustomerId == Customer && i.VehicleId == 2 && i.InteractionType == type));
    }

    [Fact]
    public async Task Other_car_or_older_than_window_is_a_new_row()
    {
        using var iso = new IsolatedCarRentalDb();
        iso.Db.CustomerVehicleInteractions.Add(new CustomerVehicleInteraction
        {
            CustomerId = Customer, VehicleId = 2, InteractionType = "VIEW", CreatedAt = DateTime.UtcNow.AddMinutes(-31)
        });
        iso.Db.SaveChanges();
        var service = new CustomerVehicleInteractionService(iso.Db);

        Assert.Equal(201, (await service.CreateAsync(Customer, new CreateCustomerVehicleInteractionRequest(2, "VIEW"))).Status);
        Assert.Equal(201, (await service.CreateAsync(Customer, new CreateCustomerVehicleInteractionRequest(1, "VIEW"))).Status);
        Assert.Equal(3, iso.Db.CustomerVehicleInteractions.Count(i => i.CustomerId == Customer && i.InteractionType == "VIEW"));
    }

    [Fact]
    public async Task Server_only_types_are_still_refused()
    {
        using var iso = new IsolatedCarRentalDb();
        var result = await new CustomerVehicleInteractionService(iso.Db)
            .CreateAsync(Customer, new CreateCustomerVehicleInteractionRequest(2, "BOOK"));
        Assert.Equal(400, result.Status);
    }
}
