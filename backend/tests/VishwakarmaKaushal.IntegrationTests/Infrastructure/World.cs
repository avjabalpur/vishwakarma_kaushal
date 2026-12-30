using System.Globalization;
using System.Net.Http.Headers;
using System.Text.Json;

namespace VishwakarmaKaushal.IntegrationTests.Infrastructure;

/// <summary>An approved (or registering) professional: their account, profile id, application id and first service id.</summary>
internal sealed record Professional(ApiUser User, Guid ProviderId, Guid ApplicationId, Guid ServiceId);

internal sealed record Customer(ApiUser User, Guid AddressId);

/// <summary>
/// Makes the people a test needs, through the API like real users. Every person gets a new phone number, so tests never
/// share data and need no clean-up. Names are clearly not real people.
/// </summary>
internal sealed class World(ApiFactory factory)
{
    public const string AdminPhone = "9999999999";
    public const string Otp = "010101";
    public const string TradeSlug = "gate-grill-fabrication";

    private static int _lastPhone;
    private static ApiUser? _admin;

    /// <summary>A small valid PNG, used for every upload.</summary>
    private static readonly byte[] Png = Convert.FromBase64String(
        "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mNk+M9QDwADhgGAWjR9awAAAABJRU5ErkJggg==");

    public ApiFactory Factory => factory;

    public ApiUser Nobody { get; } = new(factory.CreateClient());

    public static string NewPhone() => (7_000_000_000 + Interlocked.Increment(ref _lastPhone)).ToString(CultureInfo.InvariantCulture);

    /// <summary>A date from today in India, as the API writes it.</summary>
    public static string Day(int fromToday) =>
        DateOnly.FromDateTime(DateTime.UtcNow.AddHours(5.5)).AddDays(fromToday).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    public async Task<ApiUser> SignInAsync(string? phone = null, string? referralCode = null)
    {
        var login = await Nobody.PostAsync("auth/otp/verify", new { phone = phone ?? NewPhone(), code = Otp, referralCode });
        return new ApiUser(factory.CreateClient(), login.Text("accessToken")) { Id = login.Id("userId") };
    }

    /// <summary>The seeded Super Admin (one session for the whole run).</summary>
    public async Task<ApiUser> SuperAdminAsync() => _admin ??= await SignInAsync(AdminPhone);

    /// <summary>A new person given the plain admin role by the Super Admin.</summary>
    public async Task<ApiUser> AdminAsync()
    {
        var user = await SignInAsync();
        await (await SuperAdminAsync()).PutAsync($"admin/users/{user.Id}/roles", new { roles = new[] { "customer", "admin" } });
        return user;
    }

    public async Task<Guid> CityAsync(string name = "Jaipur") => (await (await SuperAdminAsync()).GetAsync("admin/regions")).EnumerateArray()
        .Single(r => r.Text("kind") == "city" && r.Text("nameEn") == name).Id();

    /// <summary>Adds a live city in Rajasthan, as an admin does.</summary>
    public async Task<Guid> NewLiveCityAsync(string name, double latitude, double longitude)
    {
        var admin = await SuperAdminAsync();
        var state = (await admin.GetAsync("admin/regions")).EnumerateArray().Single(r => r.Text("kind") == "state" && r.Text("nameEn") == "Rajasthan").Id();
        var city = (await admin.PostAsync("admin/regions/cities", new { stateId = state, nameEn = name, nameHi = name, latitude, longitude, serviceRadiusKm = 25 })).Id();
        await admin.PutAsync($"admin/regions/cities/{city}/status", new { status = "live" });
        return city;
    }

    public async Task<Guid> ServiceAsync(string slug = TradeSlug) =>
        (await (await SuperAdminAsync()).GetAsync("admin/categories")).EnumerateArray().Single(c => c.Text("slug") == slug).Id();

    /// <summary>Whether someone who is not signed in finds the professional in a city's search.</summary>
    public async Task<bool> IsFoundAsync(Professional professional, string city = "Jaipur")
    {
        var path = $"providers/search?categoryId={await ServiceAsync()}&regionId={await CityAsync(city)}&pageSize=50";
        for (var page = 1; ; page++)
        {
            var items = (await Nobody.GetAsync($"{path}&page={page}")).Items();
            if (items.Any(p => p.Id() == professional.ProviderId)) return true;
            if (items.Count < 50) return false;
        }
    }

    public async Task<Customer> CustomerAsync(string name = "Test Customer", string? referralCode = null)
    {
        var user = await SignInAsync(referralCode: referralCode);
        var city = await CityAsync();
        await user.PostAsync("me/onboarding", new { displayName = name, preferredLocale = "en", homeRegionId = city, acceptTerms = true });
        var address = await user.PostAsync("me/addresses",
            new { label = "Home", line1 = "Test House 9", locality = "Test Nagar", pincode = "302001", regionId = city, isDefault = true });
        return new Customer(user, address.Id());
    }

    public static object FixedPrice(Guid categoryId, long paise = 5000_00) => new { categoryId, pricingType = "fixed", priceMinPaise = paise };

    public static object OnInspection(Guid categoryId) => new { categoryId, pricingType = "on_inspection" };

    public async Task<object> ProfileAsync(string name = "Test Professional", bool business = false, string city = "Jaipur") => new
    {
        displayName = name,
        businessName = business ? "Test Fabricators" : null,
        bio = "Test data",
        experienceYears = 5,
        baseRegionId = await CityAsync(city),
        serviceRadiusKm = 25,
        languages = new[] { "hi", "en" },
        accountType = business ? "business" : "individual",
        teamSizeBand = business ? "1_10" : null,
        acceptBusinessTerms = business,
    };

    /// <summary>The required identity document. The same picture every time: never real evidence.</summary>
    public async Task<MultipartFormDataContent> DocumentAsync(bool consent = true, byte[]? content = null)
    {
        var types = await (await SuperAdminAsync()).GetAsync("admin/evidence-types");
        var file = new ByteArrayContent(content ?? Png);
        file.Headers.ContentType = new MediaTypeHeaderValue("image/png");
        return new MultipartFormDataContent
        {
            { new StringContent(types.EnumerateArray().Single(t => t.GetProperty("isLocked").GetBoolean()).Text("code")!), "evidenceType" },
            { new StringContent(consent ? "true" : "false"), "consent" },
            { file, "file", "document.png" },
        };
    }

    /// <summary>Someone who has registered and sent their application.</summary>
    public async Task<Professional> ApplicantAsync(object? service = null, bool business = false, long? visitFeePaise = null, string city = "Jaipur")
    {
        var user = await SignInAsync();
        await user.PostAsync("me/provider/start", new { displayName = "Test Professional" });
        await user.PutAsync("me/provider/profile", await ProfileAsync(business: business, city: city));
        if (visitFeePaise is not null) await user.PutAsync("me/provider/visit-fee", new { visitFeePaise });
        await user.PutAsync("me/provider/services", new { services = new[] { service ?? FixedPrice(await ServiceAsync()) } });
        await user.PutAsync("me/provider/application/community", new { subCommunity = "Test" });
        await user.PostAsync("me/provider/application/documents", await DocumentAsync());
        await user.PostAsync("me/provider/application/submit");
        var state = await user.GetAsync("me/provider/onboarding");
        return new Professional(user, state.GetProperty("profile").Id(), state.GetProperty("application").Id(),
            state.GetProperty("services")[0].Id());
    }

    public async Task DecideAsync(Professional applicant, string decision, string? reason = null) =>
        await (await SuperAdminAsync()).PostAsync($"admin/verification/applications/{applicant.ApplicationId}/decision", new { decision, reason });

    public async Task<Professional> ProfessionalAsync(object? service = null, bool business = false, long? visitFeePaise = null, string city = "Jaipur")
    {
        var applicant = await ApplicantAsync(service, business, visitFeePaise, city);
        await DecideAsync(applicant, "approve");
        return applicant;
    }

    public static object BookingOf(Customer customer, Professional professional, int day = 3, params string[] slots) => new
    {
        providerServiceId = professional.ServiceId,
        addressId = customer.AddressId,
        scheduledDate = Day(day),
        preferredSlots = slots.Length == 0 ? ["10-12", "14-16"] : slots,
        note = "Test booking",
    };

    public static async Task<Guid> BookAsync(Customer customer, Professional professional, int day = 3, params string[] slots) =>
        (await customer.User.PostAsync("bookings", BookingOf(customer, professional, day, slots))).Id();

    /// <summary>Accepts, starts and finishes a fixed-price booking of an individual.</summary>
    public static async Task CompleteAsync(Customer customer, Professional professional, Guid booking)
    {
        await professional.User.PostAsync($"bookings/{booking}/accept", new { timeSlot = "10-12" });
        await professional.User.PostAsync($"bookings/{booking}/start");
        var code = (await customer.User.GetAsync($"bookings/{booking}")).Text("completionCode");
        await professional.User.PostAsync($"bookings/{booking}/complete", new { code });
    }

    /// <summary>Changes an admin setting until the returned scope ends, then puts back the default.</summary>
    public async Task<IAsyncDisposable> SettingAsync(string key, object value)
    {
        var admin = await SuperAdminAsync();
        await admin.PutAsync($"admin/settings/{key}", new { value, version = await VersionAsync(admin, key) });
        return new SettingScope(admin, key);
    }

    public static async Task<int> VersionAsync(ApiUser admin, string key) => (await SettingsAsync(admin)).Single(s => s.Text("key") == key)
        .GetProperty("version").GetInt32();

    private static async Task<IReadOnlyList<JsonElement>> SettingsAsync(ApiUser admin) =>
        [.. (await admin.GetAsync("admin/settings")).EnumerateArray()];

    private sealed class SettingScope(ApiUser admin, string key) : IAsyncDisposable
    {
        public async ValueTask DisposeAsync() =>
            await admin.PostAsync($"admin/settings/{key}/reset", new { version = await VersionAsync(admin, key) });
    }
}

internal static class JsonReading
{
    public static string? Text(this JsonElement json, string name) => json.GetProperty(name).GetString();

    public static Guid Id(this JsonElement json, string name = "id") => json.GetProperty(name).GetGuid();

    public static long Paise(this JsonElement json, string name) => json.GetProperty(name).GetInt64();

    public static bool IsEmpty(this JsonElement json, string name) =>
        !json.TryGetProperty(name, out var value) || value.ValueKind == JsonValueKind.Null;

    public static IReadOnlyList<JsonElement> Items(this JsonElement page) => [.. page.GetProperty("items").EnumerateArray()];
}
