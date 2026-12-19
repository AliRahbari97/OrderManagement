using BuildingBlocks.Application.Commands;
using Discount.Application.Common;
using Discount.Application.Interfaces;
using Discount.Domain.Entities.Promotions;

namespace Discount.Application.Promotions.Commands;

public sealed class CreatePromotionCommandHandler : ICommandHandler<CreatePromotionCommand, Guid>
{
	private readonly IPromotionRepository _promotionRepository;
	private readonly TimeProvider _timeProvider;

	public CreatePromotionCommandHandler(
		IPromotionRepository promotionRepository,
		TimeProvider timeProvider)
	{
		_promotionRepository = promotionRepository;
		_timeProvider = timeProvider;
	}

	public async Task<Guid> Handle(
		CreatePromotionCommand command,
		CancellationToken cancellationToken = default)
	{
		var nowUtc = _timeProvider.GetUtcNow().UtcDateTime;

		var promotion = Promotion.Create(
			command.Name,
			DiscountInput.ToDiscountValue(
				command.DiscountType,
				command.Value,
				command.Currency),
			DiscountInput.ToValidityPeriod(
				command.StartsOnUtc,
				command.EndsOnUtc,
				nowUtc),
			DiscountInput.ToMinimumOrderAmount(
				command.MinimumOrderAmount,
				command.Currency),
			nowUtc);

		await _promotionRepository.AddAsync(
			promotion,
			cancellationToken);

		return promotion.Id;
	}
}
