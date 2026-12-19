namespace Ordering.Application.Orders.Commands;

public sealed record CreateOrderCommand(
	Guid CustomerId,
	string Currency,
	string Country,
	string City,
	string Street,
	string PostalCode);
