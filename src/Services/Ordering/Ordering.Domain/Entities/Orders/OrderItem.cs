using BuildingBlocks.Domain;

namespace Ordering.Domain.Entities.Orders;

public class OrderItem : Entity<Guid>
{
	public Guid ProductId { get; private set; }

	public Money UnitPrice { get; private set; }

	public int Quantity { get; private set; }

	public Money Total => UnitPrice * Quantity;

	private OrderItem()
	{
		UnitPrice = null!;
	}

	internal OrderItem(
		Guid productId,
		Money unitPrice,
		int quantity)
	{
		if (productId == Guid.Empty)
			throw new ArgumentException(
				"ProductId is required.",
				nameof(productId));

		EnsurePositive(quantity);

		Id = Guid.CreateVersion7();
		ProductId = productId;
		UnitPrice = unitPrice
			?? throw new ArgumentNullException(nameof(unitPrice));
		Quantity = quantity;
	}

	internal void IncreaseQuantity(int quantity)
	{
		EnsurePositive(quantity);

		Quantity += quantity;
	}

	private static void EnsurePositive(int quantity)
	{
		if (quantity <= 0)
			throw new ArgumentException(
				"Quantity must be greater than zero.",
				nameof(quantity));
	}
}
