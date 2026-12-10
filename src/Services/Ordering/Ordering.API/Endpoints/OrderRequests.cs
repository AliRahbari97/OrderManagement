namespace Ordering.API.Endpoints;

public sealed record CreateOrderRequest(
	Guid CustomerId,
	string Currency,
	ShippingAddressRequest ShippingAddress);

public sealed record ShippingAddressRequest(
	string Country,
	string City,
	string Street,
	string PostalCode);

public sealed record AddOrderItemRequest(
	Guid ProductId,
	decimal UnitPrice,
	string Currency,
	int Quantity);

public sealed record PlaceOrderRequest(
	string? CouponCode);

public sealed record OrderCreatedResponse(
	Guid OrderId);
