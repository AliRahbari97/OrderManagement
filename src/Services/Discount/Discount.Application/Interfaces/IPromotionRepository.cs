using Discount.Domain.Entities.Promotions;

namespace Discount.Application.Interfaces;

public interface IPromotionRepository
{
	Task<Promotion?> GetByIdAsync(
		Guid promotionId,
		CancellationToken cancellationToken = default);

	/// <summary>Active promotions whose validity period contains <paramref name="nowUtc"/>.</summary>
	Task<IReadOnlyList<Promotion>> ListActiveAsync(
		DateTime nowUtc,
		CancellationToken cancellationToken = default);

	Task AddAsync(
		Promotion promotion,
		CancellationToken cancellationToken = default);
}
