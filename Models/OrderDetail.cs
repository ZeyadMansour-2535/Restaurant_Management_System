namespace RestaurantManagementSystem.Models;

public sealed record OrderDetail(
    int OrderDetailId,
    int OrderId,
    int ItemId,
    int Quantity,
    decimal UnitPrice,
    decimal LineTotal);
