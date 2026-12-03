using Microsoft.eShopWeb.ApplicationCore.Entities.OrderAggregate;
using Microsoft.eShopWeb.ApplicationCore.Entities.OrderAggregate.Events;
using Microsoft.eShopWeb.ApplicationCore.Entities.OrderAggregate.Handlers;
using Microsoft.eShopWeb.ApplicationCore.Interfaces;
using Microsoft.eShopWeb.UnitTests.Builders;
using Microsoft.Extensions.Logging;
using NSubstitute;
using Xunit;

namespace Microsoft.eShopWeb.UnitTests.ApplicationCore.Entities.OrderTests;

public class OrderCreatedHandlerHandle
{
    private const int TestOrderId = 123;

    private readonly ILogger<OrderCreatedHandler> _logger = Substitute.For<ILogger<OrderCreatedHandler>>();
    private readonly IEmailSender _emailSender = Substitute.For<IEmailSender>();

    [Fact]
    public async Task SendsOrderCreatedEmailNamingTheOrderId()
    {
        var order = new OrderBuilder().Build().WithId(TestOrderId);
        var handler = new OrderCreatedHandler(_logger, _emailSender);

        await handler.Handle(new OrderCreatedEvent(order), TestContext.Current.CancellationToken);

        await _emailSender.Received(1).SendEmailAsync(
            "to@test.com",
            "Order Created",
            $"Order with id {TestOrderId} was created.");
    }

    [Fact]
    public async Task LogsThatTheOrderWasPlaced()
    {
        var order = new OrderBuilder().Build().WithId(TestOrderId);
        var handler = new OrderCreatedHandler(_logger, _emailSender);

        await handler.Handle(new OrderCreatedEvent(order), TestContext.Current.CancellationToken);

        _logger.Received(1).Log(
            LogLevel.Information,
            Arg.Any<EventId>(),
            Arg.Is<object>(state => state.ToString() == $"Order #{TestOrderId} placed: "),
            null,
            Arg.Any<Func<object, Exception?, string>>());
    }
}
