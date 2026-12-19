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

	public string? CouponCode { get; private set; }

	public AppliedDiscount? AppliedDiscount { get; private set; }

	public string? RejectionReason { get; private set; }

	public IReadOnlyCollection<OrderItem> Items =>
		_items.AsReadOnly();

	public Money Subtotal =>
		_items.Aggregate(
			Money.Zero(Currency),
			(sum, item) => sum + item.Total);

	public Money Discount =>
		AppliedDiscount?.Amount ?? Money.Zero(Currency);

	public Money Total =>
		Subtotal - Discount;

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

		Id = Guid.CreateVersion7();
		CustomerId = customerId;
		Currency = Money.Zero(currency).Currency;
		Status = OrderStatus.Draft;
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
		EnsureDraft();

		if (unitPrice.Currency != Currency)
			throw new DomainException(
				$"Order currency is {Currency} but the item is priced in {unitPrice.Currency}.");

		var existingItem = _items.FirstOrDefault(
			x => x.ProductId == productId);

		if (existingItem is null)
		{
			_items.Add(new OrderItem(
				productId,
				unitPrice,
				quantity));

			return;
		}

		if (existingItem.UnitPrice != unitPrice)
			throw new DomainException(
				"Product is already in the order with a different unit price.");

		existingItem.IncreaseQuantity(quantity);
	}

	public void RemoveItem(Guid productId)
	{
		EnsureDraft();

		var item = _items.FirstOrDefault(
			x => x.ProductId == productId);

		if (item is null)
			throw new DomainException(
				"Product does not exist in the order.");

		_items.Remove(item);
	}

	public void Place(string? couponCode)
	{
		EnsureDraft();

		if (_items.Count == 0)
			throw new DomainException(
				"An order must contain at least one item.");

		CouponCode = CouponCodeFormat.Normalize(couponCode);
		Status = OrderStatus.Placed;

		RaiseDomainEvent(
			new OrderPlacedDomainEvent(Id));
	}

	public void ApplyDiscount(AppliedDiscount discount)
	{
		ArgumentNullException.ThrowIfNull(discount);

		if (Status == OrderStatus.Cancelled)
			return;

		if (Status == OrderStatus.Confirmed && discount == AppliedDiscount)
			return;

		if (Status != OrderStatus.Placed)
			throw new DomainException(
				"A discount can only be applied to a placed order.");

		if (discount.Amount.Currency != Currency)
			throw new DomainException(
				$"Order currency is {Currency} but the discount is in {discount.Amount.Currency}.");

		if (discount.Amount.IsGreaterThan(Subtotal))
			throw new DomainException(
				"Discount cannot be greater than the order subtotal.");

		AppliedDiscount = discount;
		Status = OrderStatus.Confirmed;

		RaiseDomainEvent(
			new OrderConfirmedDomainEvent(Id));
	}

	public void RejectCoupon(string reason)
	{
		if (string.IsNullOrWhiteSpace(reason))
			throw new ArgumentException(
				"Reason is required.",
				nameof(reason));

		if (Status is OrderStatus.Cancelled or OrderStatus.Rejected)
			return;

		if (Status != OrderStatus.Placed)
			throw new DomainException(
				"Only a placed order can be rejected.");

		RejectionReason = reason.Trim();
		Status = OrderStatus.Rejected;

		RaiseDomainEvent(
			new OrderRejectedDomainEvent(
				Id,
				RejectionReason));
	}

	public void Cancel()
	{
		if (Status == OrderStatus.Cancelled)
			return;

		if (Status == OrderStatus.Rejected)
			throw new DomainException(
				"A rejected order cannot be cancelled.");

		var wasConfirmed = Status == OrderStatus.Confirmed;

		Status = OrderStatus.Cancelled;

		RaiseDomainEvent(
			new OrderCancelledDomainEvent(
				Id,
				wasConfirmed));
	}

	private void EnsureDraft()
	{
		if (Status != OrderStatus.Draft)
			throw new DomainException(
				"Only draft orders can be modified.");
	}
}
