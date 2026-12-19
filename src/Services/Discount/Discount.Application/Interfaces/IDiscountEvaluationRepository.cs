using Discount.Domain.Entities.Evaluations;

namespace Discount.Application.Interfaces;

public interface IDiscountEvaluationRepository
{
	Task<bool> ExistsForOrderAsync(
		Guid orderId,
		CancellationToken cancellationToken = default);

	Task AddAsync(
		DiscountEvaluation evaluation,
		CancellationToken cancellationToken = default);
}
