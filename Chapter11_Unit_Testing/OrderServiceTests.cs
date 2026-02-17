using Moq;
using Xunit;

namespace Chapter11.Tests;

public class OrderServiceTests
{
    private readonly Mock<IOrderRepository> _repoMock = new();
    private readonly Mock<IEmailService> _emailMock = new();
    private readonly OrderService _sut;

    public OrderServiceTests() =>
        _sut = new OrderService(_repoMock.Object, _emailMock.Object);

    [Fact]
    public async Task CreateOrder_ValidInput_ReturnsOrder()
    {
        var order = await _sut.CreateOrderAsync("alice@example.com", 99.99m);

        Assert.NotNull(order);
        Assert.Equal("alice@example.com", order.Email);
        Assert.Equal(99.99m, order.Total);
        Assert.Equal("Draft", order.Status);
        Assert.NotEqual(Guid.Empty, order.Id);
    }

    [Fact]
    public async Task CreateOrder_CallsRepository_Once()
    {
        await _sut.CreateOrderAsync("alice@example.com", 50m);
        _repoMock.Verify(r => r.AddAsync(It.IsAny<Order>()), Times.Once);
    }

    [Fact]
    public async Task CreateOrder_SendsEmail()
    {
        await _sut.CreateOrderAsync("alice@example.com", 50m);
        _emailMock.Verify(e => e.SendAsync("alice@example.com", It.IsAny<string>(), It.IsAny<string>()), Times.Once);
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    [InlineData(null)]
    public async Task CreateOrder_InvalidEmail_ThrowsArgumentException(string? email)
    {
        await Assert.ThrowsAsync<ArgumentException>(() =>
            _sut.CreateOrderAsync(email!, 50m));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(-100)]
    public async Task CreateOrder_NonPositiveTotal_ThrowsArgumentException(decimal total)
    {
        await Assert.ThrowsAsync<ArgumentException>(() =>
            _sut.CreateOrderAsync("test@test.com", total));
    }

    [Fact]
    public async Task PayOrder_DraftStatus_UpdatesStatus()
    {
        var existing = new Order { Id = Guid.NewGuid(), Email = "x@x.com", Total = 10m, Status = "Draft" };
        _repoMock.Setup(r => r.GetByIdAsync(existing.Id)).ReturnsAsync(existing);

        await _sut.PayOrderAsync(existing.Id);

        _repoMock.Verify(r => r.UpdateAsync(It.Is<Order>(o => o.Status == "Paid")), Times.Once);
    }

    [Fact]
    public async Task PayOrder_AlreadyPaid_ThrowsInvalidOperation()
    {
        var paid = new Order { Id = Guid.NewGuid(), Status = "Paid" };
        _repoMock.Setup(r => r.GetByIdAsync(paid.Id)).ReturnsAsync(paid);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _sut.PayOrderAsync(paid.Id));
    }

    [Fact]
    public async Task PayOrder_NotFound_ThrowsInvalidOperation()
    {
        _repoMock.Setup(r => r.GetByIdAsync(It.IsAny<Guid>())).ReturnsAsync((Order?)null);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _sut.PayOrderAsync(Guid.NewGuid()));
    }
}
