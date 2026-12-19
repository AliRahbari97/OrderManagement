using BuildingBlocks.Application.Commands;
using Discount.Application.Interfaces;

namespace Discount.Application.Promotions.Commands;

public sealed class ActivatePromotionCommandHandler : ICommandHandler<ActivatePromotionCommand>
{
	private readonly IPromotionRepository _promotionRepository;

	public ActivatePromotionCommandHandler(
		IPromotionRepository promotionRepository)
	{
		_promotionRepository = promotionRepository;
	}

	public async Task Handle(
		ActivatePromotionCommand command,
		CancellationToken cancellationToken = default)
	{
		var promotion = await _promotionRepository.GetRequiredAsync(
			command.PromotionId,
			cancellationToken);

		promotion.Activate();
	}
}
