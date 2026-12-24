using Accounting.Domain.Entities.CreditNotes;
using BuildingBlocks.Domain;

namespace Accounting.Domain.Entities.Cancellations;

/// <summary>
/// Records that an order was cancelled. <c>OrderCancelled</c> can reach Accounting before
/// <c>OrderConfirmed</c>; remembering the cancellation means the late confirmation issues no invoice.
/// An order that was never invoiced needs no credit note.
/// </summary>
public class OrderCancellation : AggregateRoot<Guid>
{
	private OrderCancellation()
	{
	}

	public Guid OrderId { get; private set; }

	public Guid CustomerId { get; private set; }

	/// <summary>The credit note issued because of this cancellation, when the order had been invoiced.</summary>
	public Guid? CreditNoteId { get; private set; }

	public DateTime CancelledOnUtc { get; private set; }

	public static OrderCancellation Record(
		Guid orderId,
		Guid customerId,
		CreditNote? creditNote,
		DateTime cancelledOnUtc)
	{
		if (orderId == Guid.Empty)
			throw new ArgumentException(
				"OrderId is required.",
				nameof(orderId));

		if (creditNote is not null && creditNote.OrderId != orderId)
			throw new ArgumentException(
				"The credit note belongs to another order.",
				nameof(creditNote));

		return new OrderCancellation
		{
			Id = Guid.CreateVersion7(),
			OrderId = orderId,
			CustomerId = customerId,
			CreditNoteId = creditNote?.Id,
			CancelledOnUtc = cancelledOnUtc
		};
	}
}
