namespace MiniSupermarket.API.Models;

public sealed record CashierRevenueDto(string CashierUsername, long TotalOrders, decimal TotalRevenue, long TotalPointsAwarded);
