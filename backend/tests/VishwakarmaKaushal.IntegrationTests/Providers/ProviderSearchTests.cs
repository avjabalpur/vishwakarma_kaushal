using VishwakarmaKaushal.IntegrationTests.Infrastructure;

namespace VishwakarmaKaushal.IntegrationTests.Providers;

public sealed class ProviderSearchTests(ApiFactory factory)
{
    private readonly World _world = new(factory);

    [Fact]
    public async Task Only_available_approved_professionals_are_found()
    {
        var professional = await _world.ApplicantAsync();
        Assert.False(await _world.IsFoundAsync(professional));

        await _world.DecideAsync(professional, "approve");
        Assert.True(await _world.IsFoundAsync(professional));

        await professional.User.PutAsync("me/provider/availability", new { isAvailable = false });
        Assert.False(await _world.IsFoundAsync(professional));
        await professional.User.PutAsync("me/provider/availability", new { isAvailable = true });

        var admin = await _world.SuperAdminAsync();
        await admin.PostAsync($"admin/providers/{professional.ProviderId}/suspend", new { reason = "Test suspension" });
        Assert.False(await _world.IsFoundAsync(professional));
        await admin.PostAsync($"admin/providers/{professional.ProviderId}/reactivate");
        Assert.True(await _world.IsFoundAsync(professional));
    }

    // About 22 km north of the centre of Jaipur.
    [Theory]
    [InlineData(15, false)]
    [InlineData(30, true)]
    public async Task A_professional_is_found_only_within_their_own_travel_distance(int radiusKm, bool found)
    {
        var city = (await (await _world.SuperAdminAsync()).GetAsync("admin/regions")).EnumerateArray().Single(r => r.Text("nameEn") == "Jaipur");
        var professional = await _world.ProfessionalAsync();
        await professional.User.PutAsync("me/provider/profile", new
        {
            displayName = "Test Professional",
            experienceYears = 5,
            baseRegionId = city.Id(),
            latitude = city.GetProperty("latitude").GetDouble() + 0.2,
            longitude = city.GetProperty("longitude").GetDouble(),
            serviceRadiusKm = radiusKm,
            languages = new[] { "en" },
            accountType = "individual",
        });

        Assert.Equal(found, await _world.IsFoundAsync(professional));
    }

    [Fact]
    public async Task A_city_shows_professionals_only_while_it_is_live()
    {
        var admin = await _world.SuperAdminAsync();
        var city = await _world.NewLiveCityAsync("Testpur", 24.5, 72.7); // far from Jaipur
        var professional = await _world.ProfessionalAsync(city: "Testpur");
        Assert.True(await _world.IsFoundAsync(professional, "Testpur"));
        Assert.False(await _world.IsFoundAsync(professional));

        await admin.PutAsync($"admin/regions/cities/{city}/status", new { status = "onboarding" });

        var result = await _world.Nobody.GetAsync($"providers/search?categoryId={await _world.ServiceAsync()}&regionId={city}");
        Assert.False(result.GetProperty("cityLive").GetBoolean());
        Assert.Empty(result.Items());
        await admin.PutAsync($"admin/regions/cities/{city}/status", new { status = "live" });
        Assert.True(await _world.IsFoundAsync(professional, "Testpur"));
    }

    [Fact]
    public async Task Search_results_never_hold_a_phone_number()
    {
        await _world.ProfessionalAsync();

        var result = await _world.Nobody.GetAsync($"providers/search?categoryId={await _world.ServiceAsync()}&regionId={await _world.CityAsync()}");

        Assert.NotEmpty(result.Items());
        Assert.DoesNotContain("+91", result.GetRawText(), StringComparison.Ordinal);
        Assert.DoesNotContain("phone", result.GetRawText(), StringComparison.OrdinalIgnoreCase);
    }
}
