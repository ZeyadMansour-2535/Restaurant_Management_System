namespace RestaurantManagementSystem.Models;

public sealed record DashboardStats(
    int OrdersToday,
    decimal SalesToday,
    int PendingOrders,
    int CompletedOrders,
    int AvailableTables,
    int OccupiedTables);
