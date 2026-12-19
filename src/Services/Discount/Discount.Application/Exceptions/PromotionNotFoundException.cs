namespace Discount.Application.Exceptions;

public sealed class PromotionNotFoundException : Exception
{
	public PromotionNotFoundException(Guid promotionId)
		: base($"Promotion '{promotionId}' was not found.")
	{
		PromotionId = promotionId;
	}

	public Guid PromotionId { get; }
}
