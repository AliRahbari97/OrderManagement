using BuildingBlocks.Application.Commands;
using Discount.Application.Interfaces;

namespace Discount.Application.Promotions.Commands;

public sealed class DeactivatePromotionCommandHandler : ICommandHandler<DeactivatePromotionCommand>
{
	private readonly IPromotionRepository _promotionRepository;

	public DeactivatePromotionCommandHandler(
		IPromotionRepository promotionRepository)
	{
		_promotionRepository = promotionRepository;
	}

	public async Task Handle(
		DeactivatePromotionCommand command,
		CancellationToken cancellationToken = default)
	{
		var promotion = await _promotionRepository.GetRequiredAsync(
			command.PromotionId,
			cancellationToken);

		promotion.Deactivate();
	}
}
