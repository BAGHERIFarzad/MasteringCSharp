// Chapter 31 Capstone — Contracts (shared DTOs + integration events)
using System.Text.Json.Serialization;
namespace Chapter31.Contracts;

public record OrderDto(Guid Id, Guid UserId, string Status, decimal Total, DateTime CreatedAt);
public record CreateOrderRequest(Guid UserId, List<OrderItemDto> Items);
public record OrderItemDto(string ProductName, decimal Price, int Quantity);
public record OrderPaidV1(Guid OrderId, Guid UserId, decimal Total, string Currency, DateTime PaidAt);

[JsonSerializable(typeof(OrderDto))]
[JsonSerializable(typeof(List<OrderDto>))]
[JsonSerializable(typeof(CreateOrderRequest))]
[JsonSerializable(typeof(OrderPaidV1))]
public partial class ContractsJsonContext : JsonSerializerContext { }
