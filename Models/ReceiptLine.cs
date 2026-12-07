namespace RestaurantManagementSystem.Models;

public sealed record ReceiptLine(
    int ItemId,
    string ItemName,
    int Quantity,
    decimal UnitPrice,
    decimal LineTotal);
