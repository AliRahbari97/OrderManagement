using BuildingBlocks.Domain;

namespace Accounting.Domain.Entities.Invoices;

public class InvoiceLine : Entity<Guid>
{
	private InvoiceLine()
	{
		UnitPrice = null!;
	}

	internal InvoiceLine(
		Guid productId,
		Money unitPrice,
		int quantity)
	{
		if (productId == Guid.Empty)
			throw new ArgumentException(
				"ProductId is required.",
				nameof(productId));

		if (quantity <= 0)
			throw new ArgumentException(
				"Quantity must be greater than zero.",
				nameof(quantity));

		Id = Guid.CreateVersion7();
		ProductId = productId;
		UnitPrice = unitPrice
			?? throw new ArgumentNullException(nameof(unitPrice));
		Quantity = quantity;
	}

	public Guid ProductId { get; private set; }

	public Money UnitPrice { get; private set; }

	public int Quantity { get; private set; }

	public Money Total => UnitPrice * Quantity;
}
