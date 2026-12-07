namespace RestaurantManagementSystem.Models;

public sealed record MenuItem(
    int ItemId,
    string ItemName,
    string Category,
    decimal Price,
    bool IsAvailable);
