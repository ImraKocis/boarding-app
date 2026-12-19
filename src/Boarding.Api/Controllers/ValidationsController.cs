using System.ComponentModel.DataAnnotations;
using Boarding.Application.Validations.Commands;
using Boarding.Application.Validations.Queries;
using Microsoft.AspNetCore.Mvc;

namespace Boarding.Api.Controllers;

public sealed record PassRequest([Required] string TicketCode, [Required] string VehicleCode);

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
    public async Task<IReadOnlyList<HistoryItem>> History(string ticketCode,
        [FromQuery, Range(1, 200)] int? limit, [FromQuery] long? before, CancellationToken cancellationToken) =>
        (await history.Handle(new(ticketCode, limit, before), cancellationToken)).WithNextBeforeHeader(Response);
}
