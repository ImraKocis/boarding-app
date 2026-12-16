namespace Boarding.Core.Tickets;

public enum TicketKind { Single, Timed, Monthly }

public sealed class Ticket
{
    public required string Code { get; init; }
    public TicketKind Kind { get; init; }
    public DateTime? FirstUseUtc { get; set; }
    public int? Year { get; init; }
    public int? Month { get; init; }
}
