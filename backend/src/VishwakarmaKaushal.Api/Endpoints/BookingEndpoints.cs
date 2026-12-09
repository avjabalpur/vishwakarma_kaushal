using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using VishwakarmaKaushal.Api.Auth;
using VishwakarmaKaushal.Api.Errors;
using VishwakarmaKaushal.Application.Auth;
using VishwakarmaKaushal.Application.Bookings;
using VishwakarmaKaushal.Application.Common;
using static VishwakarmaKaushal.Api.Errors.EndpointResults;

namespace VishwakarmaKaushal.Api.Endpoints;

/// <summary>ScheduledDate: yyyy-MM-dd, today to 60 days ahead (India). TimeSlot: morning, afternoon, evening or flexible.</summary>
public sealed record CreateBookingRequest(Guid ProviderServiceId, Guid AddressId, DateOnly ScheduledDate, string? TimeSlot, string? Note);

public sealed record CreatedBookingResponse(Guid Id);

public sealed record BookingReasonRequest(string? Reason);

/// <summary>AmountPaise: the price of the work in paise (₹1 = 100).</summary>
public sealed record QuotationRequest(long AmountPaise, bool IncludesMaterial, string? Notes);

public sealed record QuotationAnswerRequest(bool Accept);

/// <summary>Code: the 4-digit code shown in the customer's booking.</summary>
public sealed record CompleteBookingRequest(string? Code);

/// <summary>
/// Bookings: a customer books one professional's service; the price is agreed in the booking (listed fixed price or
/// the professional's quotation). Both sides open the booking at /bookings/{id}; each action checks who is asking.
/// </summary>
internal static class BookingEndpoints
{
    public static RouteGroupBuilder MapBookingEndpoints(this RouteGroupBuilder api)
    {
        var bookings = api.MapGroup("/bookings").WithTags("Bookings").RequireAuthorization();

        // customer
        bookings.MapPost("", async Task<Results<Ok<CreatedBookingResponse>, ProblemHttpResult>> (CreateBookingRequest b, CustomerBookings c,
                HttpContext http, CancellationToken ct) =>
            {
                var result = await c.CreateAsync(new BookingInput(b.ProviderServiceId, b.AddressId, b.ScheduledDate, b.TimeSlot, b.Note), ct);
                return result.IsSuccess ? TypedResults.Ok(new CreatedBookingResponse(result.Value)) : result.Error!.ToProblem(http);
            })
            .RequirePermission(Permissions.BookingCreate)
            .WithSummary("Books a professional's service (from search) at one of your saved addresses. The professional accepts or declines.");

        api.MapGet("/me/bookings", (bool? past, int? page, CustomerBookings c, CancellationToken ct) => c.ListAsync(past != true, page, ct))
            .WithTags("Bookings")
            .RequireAuthorization()
            .WithSummary("Your bookings as a customer: open ones (soonest first) or, with past=true, finished and cancelled ones.");

        bookings.MapPost("/{id:guid}/cancel", async Task<Results<NoContent, ProblemHttpResult>> (Guid id, BookingReasonRequest b,
                CustomerBookings c, HttpContext http, CancellationToken ct) => NoContentOr(await c.CancelAsync(id, b.Reason, ct), http))
            .WithSummary("Customer: cancels before the work starts (reason required).");

        bookings.MapPost("/{id:guid}/quotation/answer", async Task<Results<NoContent, ProblemHttpResult>> (Guid id, QuotationAnswerRequest b,
                CustomerBookings c, HttpContext http, CancellationToken ct) => NoContentOr(await c.RespondToQuotationAsync(id, b.Accept, ct), http))
            .WithSummary("Customer: accepts or declines the professional's quotation.");

        // professional
        api.MapGet("/me/provider/bookings", async Task<Results<Ok<PagedResult<BookingListItem>>, ProblemHttpResult>> (bool? past, int? page,
                ProviderBookings p, HttpContext http, CancellationToken ct) =>
            {
                var result = await p.ListAsync(past != true, page, ct);
                return result.IsSuccess ? TypedResults.Ok(result.Value) : result.Error!.ToProblem(http);
            })
            .WithTags("Bookings")
            .RequirePermission(Permissions.BookingFulfil)
            .WithSummary("Your bookings as a professional: open ones (soonest first) or, with past=true, finished ones.");

        bookings.MapPost("/{id:guid}/accept", async Task<Results<NoContent, ProblemHttpResult>> (Guid id, ProviderBookings p, HttpContext http,
                CancellationToken ct) => NoContentOr(await p.AcceptAsync(id, ct), http))
            .RequirePermission(Permissions.BookingFulfil)
            .WithSummary("Professional: accepts a booking request. Phone numbers and the address are then shared.");

        bookings.MapPost("/{id:guid}/decline", async Task<Results<NoContent, ProblemHttpResult>> (Guid id, BookingReasonRequest b,
                ProviderBookings p, HttpContext http, CancellationToken ct) => NoContentOr(await p.DeclineAsync(id, b.Reason, ct), http))
            .RequirePermission(Permissions.BookingFulfil)
            .WithSummary("Professional: declines a booking request (reason optional).");

        bookings.MapPost("/{id:guid}/provider-cancel", async Task<Results<NoContent, ProblemHttpResult>> (Guid id, BookingReasonRequest b,
                ProviderBookings p, HttpContext http, CancellationToken ct) => NoContentOr(await p.CancelAsync(id, b.Reason, ct), http))
            .RequirePermission(Permissions.BookingFulfil)
            .WithSummary("Professional: cancels an accepted booking before starting (reason required).");

        bookings.MapPost("/{id:guid}/start", async Task<Results<NoContent, ProblemHttpResult>> (Guid id, ProviderBookings p, HttpContext http,
                CancellationToken ct) => NoContentOr(await p.StartAsync(id, ct), http))
            .RequirePermission(Permissions.BookingFulfil)
            .WithSummary("Professional: has arrived and starts the visit or work.");

        bookings.MapPost("/{id:guid}/quotation", async Task<Results<NoContent, ProblemHttpResult>> (Guid id, QuotationRequest b,
                ProviderBookings p, HttpContext http, CancellationToken ct) =>
                NoContentOr(await p.SendQuotationAsync(id, new QuotationInput(b.AmountPaise, b.IncludesMaterial, b.Notes), ct), http))
            .RequirePermission(Permissions.QuotationCreate)
            .WithSummary("Professional: sends (or revises) the price of the work for the customer to accept.");

        bookings.MapPost("/{id:guid}/complete", async Task<Results<NoContent, ProblemHttpResult>> (Guid id, CompleteBookingRequest b,
                ProviderBookings p, HttpContext http, CancellationToken ct) => NoContentOr(await p.CompleteAsync(id, b.Code, ct), http))
            .RequirePermission(Permissions.BookingFulfil)
            .WithSummary("Professional: finishes the work with the customer's 4-digit code. The price must be agreed (per-visit: visit only is allowed).");

        // both sides
        bookings.MapGet("/{id:guid}", async Task<Results<Ok<BookingDetail>, ProblemHttpResult>> (Guid id, BookingViews v, HttpContext http,
                CancellationToken ct) =>
            {
                var result = await v.GetAsync(id, ct);
                return result.IsSuccess ? TypedResults.Ok(result.Value) : result.Error!.ToProblem(http);
            })
            .WithSummary("One booking, for its customer or professional. Contacts and the exact address appear once accepted.");

        bookings.MapPost("/{id:guid}/photos", AddPhotoAsync)
            .DisableAntiforgery() // cookie requests are protected by the X-VK-Client header check instead
            .WithMetadata(new RequestSizeLimitAttribute(FileRules.MaxPhotoBytes + 64 * 1024))
            .WithSummary("Adds a photo (multipart: file; JPG, PNG or WebP up to 5 MB). Customer: photos of the job until work starts. "
                + "Professional: kind=before (once accepted) or kind=after (while working). Up to 5 of each.");

        bookings.MapGet("/{id:guid}/photos/{fileId:guid}", OpenPhotoAsync)
            .WithSummary("A photo of the booking, for its customer and professional only.");

        return api;
    }

    private static async Task<Results<NoContent, ProblemHttpResult>> AddPhotoAsync(Guid id, [FromForm] string? kind, IFormFile? file,
        BookingViews v, HttpContext http, CancellationToken ct)
    {
        await using var stream = file?.OpenReadStream();
        return NoContentOr(await v.AddPhotoAsync(id, kind, stream, file?.Length ?? 0, ct), http);
    }

    private static async Task<Results<FileStreamHttpResult, ProblemHttpResult>> OpenPhotoAsync(Guid id, Guid fileId, BookingViews v,
        HttpContext http, CancellationToken ct)
    {
        var result = await v.OpenPhotoAsync(id, fileId, ct);
        if (result.IsFailure) return result.Error!.ToProblem(http);
        http.Response.Headers.CacheControl = "private, max-age=3600";
        http.Response.Headers.XContentTypeOptions = "nosniff";
        return TypedResults.File(result.Value.Content, result.Value.ContentType);
    }
}
