namespace BuildingBlocks.Contracts.Ordering;

public sealed record OrderLineV1(
	Guid ProductId,
	decimal UnitPrice,
	int Quantity);
