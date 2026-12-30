using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using VishwakarmaKaushal.Api.Auth;
using VishwakarmaKaushal.Api.Errors;
using VishwakarmaKaushal.Application.Auth;
using VishwakarmaKaushal.Application.Bookings;
using VishwakarmaKaushal.Application.Common;
using static VishwakarmaKaushal.Api.Errors.EndpointResults;

namespace VishwakarmaKaushal.Api.Endpoints;

/// <summary>
/// ScheduledDate: yyyy-MM-dd, today to 60 days ahead (India). PreferredSlots: every 2-hour slot that suits the customer
/// (08-10, 10-12, 12-14, 14-16, 16-18, 18-20); each must be free. The professional confirms one.
/// </summary>
public sealed record CreateBookingRequest(Guid ProviderServiceId, Guid AddressId, DateOnly ScheduledDate, IReadOnlyList<string?>? PreferredSlots,
    string? Note);

/// <summary>TimeSlot: one of the customer's preferred slots (may be left out when they chose only one).</summary>
public sealed record AcceptBookingRequest(string? TimeSlot);

/// <summary>Date: yyyy-MM-dd. TimeSlot: 08-10, 10-12, 12-14, 14-16, 16-18 or 18-20. Note: shown to the customer.</summary>
public sealed record TimeProposalRequest(DateOnly Date, string? TimeSlot, string? Note);

public sealed record TimeProposalAnswerRequest(bool Accept);

/// <summary>Capacity: confirmed jobs you take in one time slot, 1 to 10.</summary>
public sealed record SlotCapacityRequest(int Capacity);

/// <summary>Date: yyyy-MM-dd, today to 60 days ahead. Note: private to you.</summary>
public sealed record BlockDateRequest(DateOnly Date, string? Note);

public sealed record CreatedBookingResponse(Guid Id);

public sealed record BookingReasonRequest(string? Reason);

/// <summary>
/// AmountPaise: the price in paise (₹1 = 100). Before a price is agreed this is the main price (ExpectedFinishDate:
/// optional, yyyy-MM-dd); afterwards it is extra work, added once the customer accepts.
/// </summary>
public sealed record QuotationRequest(long AmountPaise, bool IncludesMaterial, string? Notes, DateOnly? ExpectedFinishDate = null);

/// <summary>Date: the new expected finish date. Reason: shown to the customer.</summary>
public sealed record FinishDateRequest(DateOnly Date, string? Reason);

/// <summary>Method: cash, upi, bank_transfer or other. AmountPaise in paise.</summary>
public sealed record PaymentRequest(long AmountPaise, string? Method, string? Note);

public sealed record PaymentAnswerRequest(bool Confirm);

public sealed record QuotationAnswerRequest(bool Accept);

/// <summary>Code: the 4-digit code shown in the customer's booking.</summary>
public sealed record CompleteBookingRequest(string? Code);

/// <summary>Code: the customer's 4-digit start code; required for a business account, not used otherwise.</summary>
public sealed record StartBookingRequest(string? Code);

/// <summary>The worker a business will send: name (2-100 characters) and mobile number. Shown to the customer.</summary>
public sealed record AssignWorkerRequest(string? Name, string? Phone);

/// <summary>Confirm the worker, or (false) ask for someone else with an optional reason (up to 300 characters).</summary>
public sealed record WorkerAnswerRequest(bool Confirm, string? Note = null);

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
                var result = await c.CreateAsync(new BookingInput(b.ProviderServiceId, b.AddressId, b.ScheduledDate, b.PreferredSlots, b.Note), ct);
                return result.IsSuccess ? TypedResults.Ok(new CreatedBookingResponse(result.Value)) : result.Error!.ToProblem(http);
            })
            .RequirePermission(Permissions.BookingCreate)
            .WithSummary("Books a professional's service (from search) at one of your saved addresses, for every time that suits you. "
                + "The professional accepts one of them, declines, or suggests another time before the answer deadline.");

        api.MapGet("/me/bookings", (bool? past, string? search, string? sort, string? dir, int? page, int? pageSize, PaginationPolicy paging,
                CustomerBookings c, CancellationToken ct) =>
                c.ListAsync(past != true, ListSorts.MyBookings.Query(search, sort, dir), paging.Request(page, pageSize), ct))
            .WithTags("Bookings")
            .RequireAuthorization()
            .WithSummary("Your bookings as a customer: open ones (soonest first) or, with past=true, finished and cancelled ones. "
                + "search: booking code, service, professional, city or area; sort: scheduled, createdAt, total or code, dir: asc or desc.");

        bookings.MapPost("/{id:guid}/cancel", async Task<Results<NoContent, ProblemHttpResult>> (Guid id, BookingReasonRequest b,
                CustomerBookings c, HttpContext http, CancellationToken ct) => NoContentOr(await c.CancelAsync(id, b.Reason, ct), http))
            .WithSummary("Customer: cancels before the work starts (reason required).");

        bookings.MapPost("/{id:guid}/quotation/answer", async Task<Results<NoContent, ProblemHttpResult>> (Guid id, QuotationAnswerRequest b,
                CustomerBookings c, HttpContext http, CancellationToken ct) => NoContentOr(await c.RespondToQuotationAsync(id, b.Accept, ct), http))
            .WithSummary("Customer: accepts or declines the professional's quotation.");

        bookings.MapPost("/{id:guid}/time-proposal/answer", async Task<Results<NoContent, ProblemHttpResult>> (Guid id,
                TimeProposalAnswerRequest b, CustomerBookings c, HttpContext http, CancellationToken ct) =>
                NoContentOr(await c.RespondToTimeProposalAsync(id, b.Accept, ct), http))
            .WithSummary("Customer: accepts or declines the time the professional suggested. Accepting confirms (or moves) the booking; "
                + "declining a request ends it.");

        api.MapGet("/providers/{id:guid}/availability", async Task<Results<Ok<IReadOnlyList<DayAvailability>>, ProblemHttpResult>> (Guid id,
                DateOnly? from, int? days, BookingSchedule s, HttpContext http, CancellationToken ct) =>
            {
                var result = await s.GetAvailabilityAsync(id, from, days, ct);
                return result.IsSuccess ? TypedResults.Ok(result.Value) : result.Error!.ToProblem(http);
            })
            .WithTags("Bookings")
            .AllowAnonymous()
            .WithSummary("An approved professional's 2-hour slots from a date (default today) for up to 14 days (default 7): "
                + "available, busy (full), blocked (away) or past.");

        // professional
        api.MapGet("/me/provider/bookings", async Task<Results<Ok<PagedResult<BookingListItem>>, ProblemHttpResult>> (bool? past,
                string? search, string? sort, string? dir, int? page, int? pageSize, PaginationPolicy paging, ProviderBookings p, HttpContext http,
                CancellationToken ct) =>
            {
                var result = await p.ListAsync(past != true, ListSorts.MyBookings.Query(search, sort, dir), paging.Request(page, pageSize), ct);
                return result.IsSuccess ? TypedResults.Ok(result.Value) : result.Error!.ToProblem(http);
            })
            .WithTags("Bookings")
            .RequirePermission(Permissions.BookingFulfil)
            .WithSummary("Your bookings as a professional: open ones (soonest first) or, with past=true, finished ones. "
                + "search: booking code, service, customer, city or area; sort: scheduled, createdAt, total or code, dir: asc or desc.");

        bookings.MapPost("/{id:guid}/accept", async Task<Results<NoContent, ProblemHttpResult>> (Guid id, AcceptBookingRequest b,
                ProviderBookings p, HttpContext http, CancellationToken ct) => NoContentOr(await p.AcceptAsync(id, b.TimeSlot, ct), http))
            .RequirePermission(Permissions.BookingFulfil)
            .WithSummary("Professional: accepts a booking request for one of the customer's times (it must have room). "
                + "Phone numbers and the address are then shared.");

        bookings.MapPost("/{id:guid}/time-proposal", async Task<Results<NoContent, ProblemHttpResult>> (Guid id, TimeProposalRequest b,
                ProviderBookings p, HttpContext http, CancellationToken ct) =>
                NoContentOr(await p.ProposeTimeAsync(id, b.Date, b.TimeSlot, b.Note, ct), http))
            .RequirePermission(Permissions.BookingFulfil)
            .WithSummary("Professional: suggests another date and time, instead of accepting a request or to move an accepted booking. "
                + "Replaces a suggestion still waiting; the customer accepts or declines.");

        var schedule = api.MapGroup("/me/provider/schedule").WithTags("Bookings").RequirePermission(Permissions.BookingFulfil);

        schedule.MapGet("", async Task<Results<Ok<ProviderScheduleSettings>, ProblemHttpResult>> (BookingSchedule s, HttpContext http,
                CancellationToken ct) =>
            {
                var result = await s.GetOwnAsync(ct);
                return result.IsSuccess ? TypedResults.Ok(result.Value) : result.Error!.ToProblem(http);
            })
            .WithSummary("Your jobs per time slot and the upcoming days you are away.");

        schedule.MapPut("/capacity", async Task<Results<NoContent, ProblemHttpResult>> (SlotCapacityRequest b, BookingSchedule s,
                HttpContext http, CancellationToken ct) => NoContentOr(await s.SetCapacityAsync(b.Capacity, ct), http))
            .WithSummary("Sets how many confirmed jobs you take in one time slot (1 to 10).");

        schedule.MapPost("/blocked-dates", async Task<Results<NoContent, ProblemHttpResult>> (BlockDateRequest b, BookingSchedule s,
                HttpContext http, CancellationToken ct) => NoContentOr(await s.BlockDateAsync(b.Date, b.Note, ct), http))
            .WithSummary("Blocks a day (leave, festival): customers cannot request it. Bookings already made stay.");

        schedule.MapDelete("/blocked-dates/{date}", async Task<Results<NoContent, ProblemHttpResult>> (DateOnly date, BookingSchedule s,
                HttpContext http, CancellationToken ct) => NoContentOr(await s.UnblockDateAsync(date, ct), http))
            .WithSummary("Opens a blocked day again (date: yyyy-MM-dd).");

        bookings.MapPost("/{id:guid}/decline", async Task<Results<NoContent, ProblemHttpResult>> (Guid id, BookingReasonRequest b,
                ProviderBookings p, HttpContext http, CancellationToken ct) => NoContentOr(await p.DeclineAsync(id, b.Reason, ct), http))
            .RequirePermission(Permissions.BookingFulfil)
            .WithSummary("Professional: declines a booking request (reason optional).");

        bookings.MapPost("/{id:guid}/provider-cancel", async Task<Results<NoContent, ProblemHttpResult>> (Guid id, BookingReasonRequest b,
                ProviderBookings p, HttpContext http, CancellationToken ct) => NoContentOr(await p.CancelAsync(id, b.Reason, ct), http))
            .RequirePermission(Permissions.BookingFulfil)
            .WithSummary("Professional: cancels an accepted booking before starting (reason required).");

        bookings.MapPost("/{id:guid}/start", async Task<Results<NoContent, ProblemHttpResult>> (Guid id, [FromBody] StartBookingRequest? b,
                ProviderBookings p, HttpContext http, CancellationToken ct) => NoContentOr(await p.StartAsync(id, b?.Code, ct), http))
            .RequirePermission(Permissions.BookingFulfil)
            .WithSummary("Professional: has arrived and starts the visit or work. A business needs a confirmed worker and the customer's start code.");

        bookings.MapPut("/{id:guid}/worker", async Task<Results<NoContent, ProblemHttpResult>> (Guid id, AssignWorkerRequest b,
                ProviderBookings p, HttpContext http, CancellationToken ct) => NoContentOr(await p.AssignWorkerAsync(id, b.Name, b.Phone, ct), http))
            .RequirePermission(Permissions.BookingFulfil)
            .WithSummary("Business: names (or replaces) the worker it will send, after accepting and before starting. The customer confirms.");

        bookings.MapPost("/{id:guid}/worker/answer", async Task<Results<NoContent, ProblemHttpResult>> (Guid id, WorkerAnswerRequest b,
                CustomerBookings c, HttpContext http, CancellationToken ct) => NoContentOr(await c.RespondToWorkerAsync(id, b.Confirm, b.Note, ct), http))
            .WithSummary("Customer: confirms the worker the business named, or asks for someone else (up to 3 times).");

        bookings.MapPost("/{id:guid}/quotation", async Task<Results<NoContent, ProblemHttpResult>> (Guid id, QuotationRequest b,
                ProviderBookings p, HttpContext http, CancellationToken ct) =>
                NoContentOr(await p.SendQuotationAsync(id, new QuotationInput(b.AmountPaise, b.IncludesMaterial, b.Notes, b.ExpectedFinishDate), ct), http))
            .RequirePermission(Permissions.QuotationCreate)
            .WithSummary("Professional: sends (or revises) a price for the customer to accept: the main price of the work, or extra work once a price is agreed.");

        bookings.MapPost("/{id:guid}/updates", PostUpdateAsync)
            .RequirePermission(Permissions.BookingFulfil)
            .DisableAntiforgery() // cookie requests are protected by the X-VK-Client header check instead
            .WithMetadata(new RequestSizeLimitAttribute(3 * FileRules.MaxPhotoBytes + 64 * 1024))
            .WithSummary("Professional: a work update for the customer (multipart: note, optional nextVisitDate yyyy-MM-dd, up to 3 photos as files).");

        bookings.MapPut("/{id:guid}/finish-date", async Task<Results<NoContent, ProblemHttpResult>> (Guid id, FinishDateRequest b,
                ProviderBookings p, HttpContext http, CancellationToken ct) => NoContentOr(await p.ChangeFinishDateAsync(id, b.Date, b.Reason, ct), http))
            .RequirePermission(Permissions.BookingFulfil)
            .WithSummary("Professional: changes the expected finish date, with a reason the customer sees.");

        bookings.MapPost("/{id:guid}/payments", async Task<Results<NoContent, ProblemHttpResult>> (Guid id, PaymentRequest b,
                ProviderBookings p, HttpContext http, CancellationToken ct) =>
                NoContentOr(await p.RecordPaymentAsync(id, new PaymentInput(b.AmountPaise, b.Method, b.Note), ct), http))
            .RequirePermission(Permissions.BookingFulfil)
            .WithSummary("Professional: records money the customer paid (advance, instalment or final). The customer confirms or disputes it.");

        bookings.MapPost("/{id:guid}/payments/{paymentId:guid}/answer", async Task<Results<NoContent, ProblemHttpResult>> (Guid id,
                Guid paymentId, PaymentAnswerRequest b, CustomerBookings c, HttpContext http, CancellationToken ct) =>
                NoContentOr(await c.RespondToPaymentAsync(id, paymentId, b.Confirm, ct), http))
            .WithSummary("Customer: confirms or disputes a payment the professional recorded.");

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

        // Admins: every booking, with contacts and history; cancel an open one.
        var admin = api.MapGroup("/admin/bookings").WithTags("Admin").RequirePermission(Permissions.BookingManage);

        admin.MapGet("", (string? status, string? search, string? view, string? sort, string? dir, int? page, int? pageSize,
                PaginationPolicy paging, AdminBookings b, CancellationToken ct) =>
                b.ListAsync(status, view, ListSorts.Bookings.Query(search, sort, dir), paging.Request(page, pageSize), ct))
            .WithSummary("Bookings, a page at a time. view: current (in progress, or due today or overdue), upcoming (later days) or past "
                + "(closed), sorted by schedule; none: every booking, newest first. status: requested, confirmed, in_progress, completed, "
                + "declined, cancelled or expired. search: booking code, phone number (last digits) or part of a name. sort (replaces the view's order): scheduled, "
                + "createdAt, total or code; dir: asc or desc.");

        admin.MapGet("/counts", (AdminBookings b, CancellationToken ct) => b.CountsAsync(ct))
            .WithSummary("How many bookings are current, upcoming, past and overdue (India's date).");

        admin.MapGet("/{id:guid}", async Task<Results<Ok<AdminBookingView>, ProblemHttpResult>> (Guid id, AdminBookings b, HttpContext http,
                CancellationToken ct) => Respond(await b.GetAsync(id, ct), http))
            .WithSummary("One booking with both sides' contacts, the full address and its status history (never the completion code).");

        admin.MapGet("/{id:guid}/photos/{fileId:guid}", async Task<Results<FileStreamHttpResult, ProblemHttpResult>> (Guid id, Guid fileId,
                AdminBookings b, HttpContext http, CancellationToken ct) =>
            {
                var result = await b.OpenPhotoAsync(id, fileId, ct);
                if (result.IsFailure) return result.Error!.ToProblem(http);
                http.Response.Headers.CacheControl = "private, max-age=3600";
                http.Response.Headers.XContentTypeOptions = "nosniff";
                return TypedResults.File(result.Value.Content, result.Value.ContentType);
            })
            .WithSummary("A photo of the booking.");

        admin.MapPost("/{id:guid}/cancel", async Task<Results<NoContent, ProblemHttpResult>> (Guid id, BookingReasonRequest b,
                AdminBookings m, HttpContext http, CancellationToken ct) => NoContentOr(await m.CancelAsync(id, b.Reason, ct), http))
            .WithSummary("Cancels a requested, confirmed or in-progress booking. Both sides are notified with the reason. Audited.");

        return api;
    }

    private static async Task<Results<NoContent, ProblemHttpResult>> AddPhotoAsync(Guid id, [FromForm] string? kind, IFormFile? file,
        BookingViews v, HttpContext http, CancellationToken ct)
    {
        await using var stream = file?.OpenReadStream();
        return NoContentOr(await v.AddPhotoAsync(id, kind, stream, file?.Length ?? 0, ct), http);
    }

    private static async Task<Results<NoContent, ProblemHttpResult>> PostUpdateAsync(Guid id, [FromForm] string? note,
        [FromForm] DateOnly? nextVisitDate, IFormFileCollection files, ProviderBookings p, HttpContext http, CancellationToken ct)
    {
        var streams = files.Select(f => (Content: f.OpenReadStream(), f.Length)).ToList();
        try
        {
            return NoContentOr(await p.PostUpdateAsync(id, note, nextVisitDate, streams, ct), http);
        }
        finally
        {
            foreach (var (content, _) in streams) await content.DisposeAsync();
        }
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
