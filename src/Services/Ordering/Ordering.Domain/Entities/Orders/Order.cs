using BuildingBlocks.Domain;
using Ordering.Domain.Enums;
using Ordering.Domain.Events;
using Ordering.Domain.ValueObjects;

namespace Ordering.Domain.Entities.Orders;

public class Order : AggregateRoot<Guid>
{
	private readonly List<OrderItem> _items = new();

	public Guid CustomerId { get; private set; }

	public OrderStatus Status { get; private set; }

	public Address ShippingAddress { get; private set; }

	public string Currency { get; private set; }

	public IReadOnlyCollection<OrderItem> Items =>
		_items.AsReadOnly();

	public Money Subtotal =>
		_items.Aggregate(
			Money.Zero(Currency),
			(sum, item) => sum + item.Total);

	private Order()
	{
		ShippingAddress = null!;
		Currency = null!;
	}

	private Order(
		Guid customerId,
		Address shippingAddress,
		string currency)
	{
		if (customerId == Guid.Empty)
			throw new ArgumentException(
				"CustomerId is required.",
				nameof(customerId));

		ShippingAddress = shippingAddress
			?? throw new ArgumentNullException(
				nameof(shippingAddress));

		Id = Guid.NewGuid();
		CustomerId = customerId;
		Currency = Money.Zero(currency).Currency;
		Status = OrderStatus.Pending;
	}

	public static Order Create(
		Guid customerId,
		Address shippingAddress,
		string currency)
	{
		return new Order(
			customerId,
			shippingAddress,
			currency);
	}

	public void AddItem(
		Guid productId,
		Money unitPrice,
		int quantity)
	{
		EnsurePending();

		if (unitPrice.Currency != Currency)
			throw new DomainException(
				$"Order currency is {Currency} but the item is priced in {unitPrice.Currency}.");

		var item = new OrderItem(
			productId,
			unitPrice,
			quantity);

		_items.Add(item);
	}

	public void RemoveItem(Guid productId)
	{
		EnsurePending();

		var item = _items.FirstOrDefault(
			x => x.ProductId == productId);

		if (item is null)
			throw new DomainException(
				"Product does not exist in the order.");

		_items.Remove(item);
	}

	public void Confirm()
	{
		if (Status != OrderStatus.Pending)
			throw new DomainException(
				"Only pending orders can be confirmed.");

		if (_items.Count == 0)
			throw new DomainException(
				"An order must contain at least one item.");

		Status = OrderStatus.Confirmed;

		RaiseDomainEvent(
			new OrderConfirmedDomainEvent(Id));
	}

	public void Cancel()
	{
		if (Status == OrderStatus.Cancelled)
			return;

		if (Status != OrderStatus.Pending &&
			Status != OrderStatus.Confirmed)
			throw new DomainException(
				"Order cannot be cancelled.");

		Status = OrderStatus.Cancelled;

		RaiseDomainEvent(
			new OrderCancelledDomainEvent(Id));
	}

	private void EnsurePending()
	{
		if (Status != OrderStatus.Pending)
			throw new DomainException(
				"Only pending orders can be modified.");
	}
}
