-- Dữ liệu Tiết 3 dùng trong cơ sở dữ liệu thực hành riêng.
-- Chạy Update-Database trong database đó trước khi nạp mẫu.
SET QUOTED_IDENTIFIER ON;
SET NOCOUNT ON;

WITH SampleSales AS
(
    SELECT *
    FROM (VALUES
        ( 1, N'cashier01', 322000, 32),
        ( 2, N'cashier01', 303000, 30),
        ( 3, N'cashier01', 297000, 29),
        ( 4, N'cashier01', 400000, 40),
        ( 5, N'cashier02',  85000,  8),
        ( 6, N'cashier02',  87000,  8),
        ( 7, N'cashier02',  81000,  8),
        ( 8, N'cashier03', 710000, 71),
        ( 9, N'cashier03', 725000, 72),
        (10, N'cashier04', 150000, 15),
        (11, N'cashier04', 160000, 16),
        (12, N'cashier04', 174000, 17),
        (13, N'cashier05', 400000, 40),
        (14, N'cashier05', 420000, 42),
        (15, N'cashier05', 508000, 50)
    ) AS source (RowNumber, CashierUsername, Total, PointsAwarded)
), IdentifiedSales AS
(
    SELECT CONVERT(uniqueidentifier, CONCAT('9a1fbf84-275c-4138-877b-', RIGHT(CONCAT('000000000000', RowNumber), 12))) AS SaleId,
           DATEADD(minute, RowNumber, CONVERT(datetime2, '2026-09-15T01:00:00')) AS SoldAtUtc,
           CashierUsername, Total, PointsAwarded
    FROM SampleSales
)
INSERT dbo.SalesOrders (RequestId, CreatedAtUtc, CashierUsername, TotalAmount, CashReceived, PointsAwarded)
SELECT sample.SaleId, sample.SoldAtUtc, sample.CashierUsername, sample.Total, sample.Total, sample.PointsAwarded
FROM IdentifiedSales AS sample
WHERE NOT EXISTS (SELECT 1 FROM dbo.SalesOrders AS sale WHERE sale.RequestId = sample.SaleId);
