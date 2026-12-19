using BuildingBlocks.Application.Commands;
using Discount.Application.Interfaces;

namespace Discount.Application.Coupons.Commands;

public sealed class DeactivateCouponCommandHandler : ICommandHandler<DeactivateCouponCommand>
{
	private readonly ICouponRepository _couponRepository;

	public DeactivateCouponCommandHandler(
		ICouponRepository couponRepository)
	{
		_couponRepository = couponRepository;
	}

	public async Task Handle(
		DeactivateCouponCommand command,
		CancellationToken cancellationToken = default)
	{
		var coupon = await _couponRepository.GetRequiredAsync(
			command.CouponId,
			cancellationToken);

		coupon.Deactivate();
	}
}
