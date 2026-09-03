namespace OrderManagement.Application.Orders.Commands;

public sealed record CreateOrderCommand(
	Guid CustomerId,
	string Country,
	string City,
	string Street,
	string PostalCode);