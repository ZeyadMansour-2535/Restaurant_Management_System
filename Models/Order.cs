namespace RestaurantManagementSystem.Models;

public sealed record Order(
    int OrderId,
    int? CustomerId,
    int? TableId,
    string OrderType,
    DateTime OrderDate,
    string Status,
    decimal Total);
