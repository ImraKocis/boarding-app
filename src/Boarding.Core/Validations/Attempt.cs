namespace Boarding.Core.Validations;

public sealed class Attempt
{
    public long Id { get; init; }
    public required string TicketCode { get; init; }
    public required string VehicleCode { get; init; }
    public DateTime AtUtc { get; init; }
    public bool Allowed { get; init; }
    public string? Reason { get; init; }
}
