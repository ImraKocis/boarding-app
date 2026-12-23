using System.ComponentModel.DataAnnotations;
using Boarding.Application.Validations.Commands;
using Boarding.Application.Validations.Queries;
using Microsoft.AspNetCore.Mvc;

namespace Boarding.Api.Controllers;

public sealed record PassRequest(
    [Required, MaxLength(TicketCodeLimit.MaxLength)] string TicketCode, [Required] string VehicleCode);

// A ticket code is at most 12 characters: a letter, a dash and up to 10 digits.
// Longer input is rejected with 400 before it is decided or saved
public static class TicketCodeLimit
{
    public const int MaxLength = 12;
}

[ApiController]
[Route("api/v1/validations")]
public sealed class ValidationsController(ValidateTicketCommandHandler validate, GetHistoryQueryHandler history)
    : ControllerBase
{
    [HttpPost]
    public Task<Decision> Validate(PassRequest request, CancellationToken cancellationToken) =>
        validate.Handle(new(request.TicketCode, request.VehicleCode), cancellationToken);

    // Without limit/before this returns every attempt, exactly as before pagination existed.
    [HttpGet("{ticketCode}")]
    public async Task<IReadOnlyList<HistoryItem>> History([MaxLength(TicketCodeLimit.MaxLength)] string ticketCode,
        [FromQuery, Range(1, 200)] int? limit, [FromQuery] long? before, CancellationToken cancellationToken) =>
        (await history.Handle(new(ticketCode, limit, before), cancellationToken)).WithNextBeforeHeader(Response);
}
