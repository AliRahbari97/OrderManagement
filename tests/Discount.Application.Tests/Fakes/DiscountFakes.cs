using BuildingBlocks.Application.Persistence;
using Discount.Application.Interfaces;
using Discount.Domain.Entities.Cancellations;
using Discount.Domain.Entities.Coupons;
using Discount.Domain.Entities.Evaluations;
using Discount.Domain.Entities.Promotions;
using Discount.Domain.Enums;
using Discount.Domain.ValueObjects;

namespace Discount.Application.Tests.Fakes;

public sealed class FakeCouponRepository : ICouponRepository
{
	public List<Coupon> Coupons { get; } = new();

	public Task<Coupon?> GetByIdAsync(Guid couponId, CancellationToken cancellationToken = default)
	{
		return Task.FromResult(Coupons.SingleOrDefault(coupon => coupon.Id == couponId));
	}

	public Task<Coupon?> LockByCodeAsync(CouponCode code, CancellationToken cancellationToken = default)
	{
		return Task.FromResult(Coupons.SingleOrDefault(coupon => coupon.Code == code));
	}

	public Task<Coupon?> LockByIdAsync(Guid couponId, CancellationToken cancellationToken = default)
	{
		return GetByIdAsync(couponId, cancellationToken);
	}

	public Task<bool> ExistsWithCodeAsync(CouponCode code, CancellationToken cancellationToken = default)
	{
		return Task.FromResult(Coupons.Any(coupon => coupon.Code == code));
	}

	public Task AddAsync(Coupon coupon, CancellationToken cancellationToken = default)
	{
		Coupons.Add(coupon);

		return Task.CompletedTask;
	}
}

public sealed class FakeCouponRedemptionRepository : ICouponRedemptionRepository
{
	public List<CouponRedemption> Redemptions { get; } = new();

	public Task<int> CountRedeemedAsync(Guid couponId, Guid customerId, CancellationToken cancellationToken = default)
	{
		return Task.FromResult(Redemptions.Count(redemption =>
			redemption.CouponId == couponId &&
			redemption.CustomerId == customerId &&
			redemption.Status == RedemptionStatus.Redeemed));
	}

	public Task<CouponRedemption?> GetByOrderAsync(Guid orderId, CancellationToken cancellationToken = default)
	{
		return Task.FromResult(Redemptions.SingleOrDefault(redemption => redemption.OrderId == orderId));
	}

	public Task AddAsync(CouponRedemption redemption, CancellationToken cancellationToken = default)
	{
		Redemptions.Add(redemption);

		return Task.CompletedTask;
	}
}

public sealed class FakePromotionRepository : IPromotionRepository
{
	public List<Promotion> Promotions { get; } = new();

	public Task<Promotion?> GetByIdAsync(Guid promotionId, CancellationToken cancellationToken = default)
	{
		return Task.FromResult(Promotions.SingleOrDefault(promotion => promotion.Id == promotionId));
	}

	public Task<IReadOnlyList<Promotion>> ListActiveAsync(DateTime nowUtc, CancellationToken cancellationToken = default)
	{
		IReadOnlyList<Promotion> active = Promotions
			.Where(promotion => promotion.IsActive && promotion.Validity.Contains(nowUtc))
			.ToList();

		return Task.FromResult(active);
	}

	public Task AddAsync(Promotion promotion, CancellationToken cancellationToken = default)
	{
		Promotions.Add(promotion);

		return Task.CompletedTask;
	}
}

public sealed class FakeDiscountEvaluationRepository : IDiscountEvaluationRepository
{
	public List<DiscountEvaluation> Evaluations { get; } = new();

	public Task<bool> ExistsForOrderAsync(Guid orderId, CancellationToken cancellationToken = default)
	{
		return Task.FromResult(Evaluations.Any(evaluation => evaluation.OrderId == orderId));
	}

	public Task AddAsync(DiscountEvaluation evaluation, CancellationToken cancellationToken = default)
	{
		Evaluations.Add(evaluation);

		return Task.CompletedTask;
	}
}

public sealed class FakeOrderCancellationRepository : IOrderCancellationRepository
{
	public List<OrderCancellation> Cancellations { get; } = new();

	public Task<bool> ExistsForOrderAsync(Guid orderId, CancellationToken cancellationToken = default)
	{
		return Task.FromResult(Cancellations.Any(cancellation => cancellation.OrderId == orderId));
	}

	public Task AddAsync(OrderCancellation cancellation, CancellationToken cancellationToken = default)
	{
		Cancellations.Add(cancellation);

		return Task.CompletedTask;
	}
}

public sealed class FakeTransactionLock : ITransactionLock
{
	public List<Guid> AcquiredKeys { get; } = new();

	public Task AcquireAsync(Guid key, CancellationToken cancellationToken = default)
	{
		AcquiredKeys.Add(key);

		return Task.CompletedTask;
	}
}

public sealed class FixedTimeProvider : TimeProvider
{
	private readonly DateTimeOffset _now;

	public FixedTimeProvider(DateTimeOffset now)
	{
		_now = now;
	}

	public override DateTimeOffset GetUtcNow()
	{
		return _now;
	}
}
