using System.Reflection;
using System.Text;
using BuildingBlocks.Contracts.Ordering;
using BuildingBlocks.Contracts;

namespace BuildingBlocks.Messaging.Tests;

public class IntegrationEventContractTests
{
	private static readonly Type[] EventTypes = typeof(IIntegrationEvent).Assembly
		.GetTypes()
		.Where(type => type is { IsClass: true, IsAbstract: false })
		.Where(type => typeof(IIntegrationEvent).IsAssignableFrom(type))
		.ToArray();

	[Fact]
	public void EveryEvent_ShouldHaveUniqueEventName()
	{
		var names = EventTypes.Select(EventNameOf).ToList();

		Assert.NotEmpty(names);
		Assert.Equal(names.Count, names.Distinct().Count());
	}

	[Fact]
	public void EveryEventName_ShouldFollowContextNameVersionFormat()
	{
		foreach (var type in EventTypes)
			Assert.Matches(@"^[a-z]+\.[a-z-]+\.v\d+$", EventNameOf(type));
	}

	[Fact]
	public void OutgoingMessage_ShouldCarryEventNameAndSerializedPayload()
	{
		var orderConfirmed = new OrderConfirmedV1(
			Guid.NewGuid(),
			Guid.NewGuid(),
			"EUR",
			100m,
			10m,
			90m,
			"SUMMER10",
			[new OrderLineV1(Guid.NewGuid(), 50m, 2)]);

		var message = OutgoingMessage.Create(
			orderConfirmed,
			DateTime.UtcNow);

		var roundTripped = MessageSerializer.Deserialize<OrderConfirmedV1>(
			Encoding.UTF8.GetBytes(message.Payload));

		Assert.Equal("ordering.order-confirmed.v1", message.EventName);
		Assert.Contains("\"orderId\"", message.Payload);
		Assert.Equal(orderConfirmed.OrderId, roundTripped.OrderId);
		Assert.Equal(90m, roundTripped.Total);
		Assert.Single(roundTripped.Lines);
	}

	private static string EventNameOf(Type type)
	{
		return (string)type
			.GetProperty(nameof(IIntegrationEvent.EventName), BindingFlags.Public | BindingFlags.Static)!
			.GetValue(null)!;
	}
}
