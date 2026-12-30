using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace VishwakarmaKaushal.IntegrationTests.Infrastructure;

internal sealed record ApiResult(HttpStatusCode Status, JsonElement Body)
{
    public string? ErrorCode => Body.ValueKind == JsonValueKind.Object && Body.TryGetProperty("errorCode", out var code) ? code.GetString() : null;
}

/// <summary>Someone using the API with their own access token (or nobody signed in). Paths are relative to /api/v1/.</summary>
internal sealed class ApiUser(HttpClient http, string? accessToken = null)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public Guid Id { get; init; }

    public async Task<ApiResult> SendAsync(HttpMethod method, string path, object? body = null)
    {
        using var request = new HttpRequestMessage(method, "/api/v1/" + path);
        if (accessToken is not null) request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        if (body is not null) request.Content = body as HttpContent ?? JsonContent.Create(body);
        using var response = await http.SendAsync(request, Ct);
        var text = await response.Content.ReadAsStringAsync(Ct);
        var isJson = response.Content.Headers.ContentType?.MediaType?.EndsWith("json", StringComparison.Ordinal) == true;
        return new ApiResult(response.StatusCode, isJson && text.Length > 0 ? JsonSerializer.Deserialize<JsonElement>(text) : default);
    }

    /// <summary>The call must succeed.</summary>
    public async Task<JsonElement> DoAsync(HttpMethod method, string path, object? body = null)
    {
        var result = await SendAsync(method, path, body);
        Assert.True((int)result.Status is >= 200 and < 300, $"{method} {path}: {(int)result.Status} {result.Body}");
        return result.Body;
    }

    public Task<JsonElement> GetAsync(string path) => DoAsync(HttpMethod.Get, path);

    public Task<JsonElement> PostAsync(string path, object? body = null) => DoAsync(HttpMethod.Post, path, body);

    public Task<JsonElement> PutAsync(string path, object? body = null) => DoAsync(HttpMethod.Put, path, body);

    /// <summary>The call must be refused with this status and error code.</summary>
    public async Task RefusedAsync(HttpStatusCode status, string? errorCode, HttpMethod method, string path, object? body = null)
    {
        var result = await SendAsync(method, path, body);
        Assert.True(result.Status == status && (errorCode is null || result.ErrorCode == errorCode),
            $"{method} {path}: expected {(int)status} {errorCode}, got {(int)result.Status} {result.Body}");
    }

    /// <summary>A POST that breaks a rule: 400 for a wrong value, 409 for the wrong moment.</summary>
    public Task RefusedAsync(HttpStatusCode status, string? errorCode, string path, object? body = null) =>
        RefusedAsync(status, errorCode, HttpMethod.Post, path, body);
}
