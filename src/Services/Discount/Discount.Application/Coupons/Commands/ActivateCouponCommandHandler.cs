using BuildingBlocks.Application.Commands;
using Discount.Application.Interfaces;

namespace Discount.Application.Coupons.Commands;

public sealed class ActivateCouponCommandHandler : ICommandHandler<ActivateCouponCommand>
{
	private readonly ICouponRepository _couponRepository;

	public ActivateCouponCommandHandler(
		ICouponRepository couponRepository)
	{
		_couponRepository = couponRepository;
	}

	public async Task Handle(
		ActivateCouponCommand command,
		CancellationToken cancellationToken = default)
	{
		var coupon = await _couponRepository.GetRequiredAsync(
			command.CouponId,
			cancellationToken);

		coupon.Activate();
	}
}
