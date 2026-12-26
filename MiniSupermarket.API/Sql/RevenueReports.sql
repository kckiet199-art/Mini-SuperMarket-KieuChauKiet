CREATE OR ALTER PROCEDURE dbo.sp_GetRevenueByCashier
AS
BEGIN
    SET NOCOUNT ON;

    SELECT CashierUsername,
           COUNT_BIG(*) AS TotalOrders,
           SUM(TotalAmount) AS TotalRevenue,
           SUM(CONVERT(bigint, PointsAwarded)) AS TotalPointsAwarded
    FROM dbo.SalesOrders
    GROUP BY CashierUsername
    ORDER BY TotalRevenue DESC, CashierUsername;
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_GetRevenueByDateRange
    @FromDate datetime2,
    @ToDate datetime2
AS
BEGIN
    SET NOCOUNT ON;

    -- Hai tham số là mốc UTC, mốc trên không thuộc khoảng.
    SELECT CashierUsername,
           COUNT_BIG(*) AS TotalOrders,
           SUM(TotalAmount) AS TotalRevenue,
           SUM(CONVERT(bigint, PointsAwarded)) AS TotalPointsAwarded
    FROM dbo.SalesOrders
    WHERE CreatedAtUtc >= @FromDate AND CreatedAtUtc < @ToDate
    GROUP BY CashierUsername
    ORDER BY TotalRevenue DESC, CashierUsername;
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_GetTop5SellingProducts
AS
BEGIN
    SET NOCOUNT ON;

    WITH TopProducts AS
    (
        SELECT TOP (5) ProductId,
               SUM(CONVERT(bigint, Quantity)) AS TotalQuantity,
               SUM(UnitPrice * Quantity) AS TotalRevenue,
               MAX(SalesOrderItemId) AS LatestLineId
        FROM dbo.SalesOrderItems
        GROUP BY ProductId
        ORDER BY TotalQuantity DESC, ProductId
    )
    SELECT topProduct.ProductId,
           COALESCE(product.ProductName, line.ProductName) AS ProductName,
           topProduct.TotalQuantity,
           topProduct.TotalRevenue
    FROM TopProducts AS topProduct
    INNER JOIN dbo.SalesOrderItems AS line ON line.SalesOrderItemId = topProduct.LatestLineId
    LEFT JOIN dbo.Products AS product ON product.ProductId = topProduct.ProductId
    ORDER BY topProduct.TotalQuantity DESC, topProduct.ProductId;
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_GetDailySalesReport
    @FromDate datetime2,
    @ToDate datetime2
AS
BEGIN
    SET NOCOUNT ON;
    SELECT COUNT_BIG(*) AS TotalOrders, SUM(TotalAmount) AS TotalRevenue,
        (
            SELECT TOP (1) MAX(line.ProductName)
            FROM dbo.SalesOrderItems AS line
            JOIN dbo.SalesOrders AS sale ON sale.SalesOrderId = line.SalesOrderId
            WHERE sale.CreatedAtUtc >= @FromDate AND sale.CreatedAtUtc < @ToDate
            GROUP BY line.ProductId
            ORDER BY SUM(CONVERT(bigint, line.Quantity)) DESC, line.ProductId
        ) AS BestSeller
    FROM dbo.SalesOrders
    WHERE CreatedAtUtc >= @FromDate AND CreatedAtUtc < @ToDate;
END;
GO