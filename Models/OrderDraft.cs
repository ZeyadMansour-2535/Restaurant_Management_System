namespace RestaurantManagementSystem.Models;

public sealed record OrderDraft(
    string OrderType,
    int? CustomerId,
    int? TableId,
    IReadOnlyCollection<OrderLineDraft> Items);

public sealed record OrderLineDraft(int ItemId, int Quantity);

public sealed record OrderListItem(
    int OrderId,
    string? CustomerName,
    int? TableNumber,
    string OrderType,
    DateTime OrderDate,
    string Status,
    decimal Total,
    int? CustomerId,
    int? TableId);
