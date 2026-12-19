using BuildingBlocks.Application.Commands;
using Discount.Application.Common;
using Discount.Application.Exceptions;
using Discount.Application.Interfaces;
using Discount.Domain.Entities.Coupons;
using Discount.Domain.ValueObjects;

namespace Discount.Application.Coupons.Commands;

public sealed class CreateCouponCommandHandler : ICommandHandler<CreateCouponCommand, Guid>
{
	private readonly ICouponRepository _couponRepository;
	private readonly TimeProvider _timeProvider;

	public CreateCouponCommandHandler(
		ICouponRepository couponRepository,
		TimeProvider timeProvider)
	{
		_couponRepository = couponRepository;
		_timeProvider = timeProvider;
	}

	public async Task<Guid> Handle(
		CreateCouponCommand command,
		CancellationToken cancellationToken = default)
	{
		var code = CouponCode.Create(command.Code);

		if (await _couponRepository.ExistsWithCodeAsync(code, cancellationToken))
			throw new CouponCodeAlreadyExistsException(code.Value);

		var nowUtc = _timeProvider.GetUtcNow().UtcDateTime;

		var coupon = Coupon.Create(
			code,
			command.Description,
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
			command.MaxRedemptions,
			command.MaxRedemptionsPerCustomer,
			nowUtc);

		await _couponRepository.AddAsync(
			coupon,
			cancellationToken);

		return coupon.Id;
	}
}
