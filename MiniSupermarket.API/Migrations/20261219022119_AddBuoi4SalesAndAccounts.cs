using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace MiniSupermarket.API.Migrations
{
    /// <inheritdoc />
    public partial class AddBuoi4SalesAndAccounts : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "SalesOrders",
                columns: table => new
                {
                    SalesOrderId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CashierUsername = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    CustomerPhone = table.Column<string>(type: "nvarchar(15)", maxLength: 15, nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    TotalAmount = table.Column<decimal>(type: "decimal(18,2)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SalesOrders", x => x.SalesOrderId);
                });

            migrationBuilder.CreateTable(
                name: "UserAccounts",
                columns: table => new
                {
                    UserAccountId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Username = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    FullName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Role = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    PasswordHash = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UserAccounts", x => x.UserAccountId);
                });

            migrationBuilder.CreateTable(
                name: "SalesOrderItems",
                columns: table => new
                {
                    SalesOrderItemId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    SalesOrderId = table.Column<int>(type: "int", nullable: false),
                    ProductId = table.Column<int>(type: "int", nullable: false),
                    ProductName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    Quantity = table.Column<int>(type: "int", nullable: false),
                    UnitPrice = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    TotalPrice = table.Column<decimal>(type: "decimal(18,2)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SalesOrderItems", x => x.SalesOrderItemId);
                    table.ForeignKey(
                        name: "FK_SalesOrderItems_SalesOrders_SalesOrderId",
                        column: x => x.SalesOrderId,
                        principalTable: "SalesOrders",
                        principalColumn: "SalesOrderId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.InsertData(
                table: "UserAccounts",
                columns: new[] { "UserAccountId", "FullName", "IsActive", "PasswordHash", "Role", "Username" },
                values: new object[,]
                {
                    { 1, "Nguyễn Quản Trị", true, "120000:AQAAAAAAAAAAAAAAAAAAAA==:Lp6qNa1iClDwws0jE9x9FTjLt00hf/6wrtTDD5UJyMA=", "Admin", "admin01" },
                    { 2, "Trần Giám Đốc", true, "120000:AgAAAAAAAAAAAAAAAAAAAA==:H/sgiZ08Y6pq0to6n60nAb9OHjg6GInFhnnma/QwLuE=", "Admin", "admin02" },
                    { 3, "Lê Thu Ngân", true, "120000:AwAAAAAAAAAAAAAAAAAAAA==:usnFIo4V+o+HBb54ui4EdwYIxa20HIC6F18ooUt0nS8=", "Cashier", "cashier01" },
                    { 4, "Phạm Bán Hàng", true, "120000:BAAAAAAAAAAAAAAAAAAAAA==:GqefvLdoWciIJTqu36oWXP0d3dxmTdJnuaRxgWEsJo4=", "Cashier", "cashier02" },
                    { 5, "Hoàng Thu Ngân", true, "120000:BQAAAAAAAAAAAAAAAAAAAA==:/4OnRvPhNqFqjre2z3YJe7NzJVhUSPhsMjPITUrTSlI=", "Cashier", "cashier03" },
                    { 6, "Vũ Thị Quầy", true, "120000:BgAAAAAAAAAAAAAAAAAAAA==:R/sMmDlu/kiSP1yAkTP2IQqtUlSSGgW1OyoFMGsEtmM=", "Cashier", "cashier04" },
                    { 7, "Đỗ Bán Lẻ", true, "120000:BwAAAAAAAAAAAAAAAAAAAA==:xBrCANSMEiqEmjtDTM/g+U/Xpf1WzfWaDQjCNg5XaKA=", "Cashier", "cashier05" },
                    { 8, "Ngô Quản Kho", true, "120000:CAAAAAAAAAAAAAAAAAAAAA==:gO4dVXI1shaeXKbeWhBEhfsvrxy/4C/yzaRlyOw4Js8=", "Warehouse", "ware01" },
                    { 9, "Bùi Kiểm Kê", true, "120000:CQAAAAAAAAAAAAAAAAAAAA==:C/CkUFiwEAZSmy+z73+zKRNK8DzdW9jYPR1ba92CTRE=", "Warehouse", "ware02" },
                    { 10, "Dương Thủ Kho", true, "120000:CgAAAAAAAAAAAAAAAAAAAA==:qMu+rxGuCwkBsmDrotr1w6SI1KM06+Etr638YaBE+Sw=", "Warehouse", "ware03" },
                    { 11, "Lý Nhập Hàng", true, "120000:CwAAAAAAAAAAAAAAAAAAAA==:ZnpefWAq1ddo3tE/MPGljiC2i4LjJQ1p9jvX68dQg/g=", "Warehouse", "ware04" },
                    { 12, "Đặng Hỗ Trợ", true, "120000:DAAAAAAAAAAAAAAAAAAAAA==:yIG8JSKDVsoQf1Ngy1PXIMnhXq2oBL8xqjihWxDrYRs=", "Admin", "admin_backup" },
                    { 13, "Hồ Ca Chiều", true, "120000:DQAAAAAAAAAAAAAAAAAAAA==:AFT4brn4L/UaqURZ3/UYntPFlLm0LeMve88PYGJiPVo=", "Cashier", "cashier06" },
                    { 14, "Trương Vận Chuyển", true, "120000:DgAAAAAAAAAAAAAAAAAAAA==:6MXK5lJd/8PfcwJ5N0pU+oGVV57KpmNcsKj7xVwW64c=", "Warehouse", "ware05" },
                    { 15, "Mai Giám Sát", true, "120000:DwAAAAAAAAAAAAAAAAAAAA==:WyO79v5rJjTHqO2W8SFeEgJdh+L700tGwW0qKyWb9pw=", "Admin", "supervisor" }
                });

            migrationBuilder.CreateIndex(
                name: "IX_Products_Barcode",
                table: "Products",
                column: "Barcode",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SalesOrderItems_SalesOrderId",
                table: "SalesOrderItems",
                column: "SalesOrderId");

            migrationBuilder.CreateIndex(
                name: "IX_UserAccounts_Username",
                table: "UserAccounts",
                column: "Username",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "SalesOrderItems");

            migrationBuilder.DropTable(
                name: "UserAccounts");

            migrationBuilder.DropTable(
                name: "SalesOrders");

            migrationBuilder.DropIndex(
                name: "IX_Products_Barcode",
                table: "Products");
        }
    }
}
