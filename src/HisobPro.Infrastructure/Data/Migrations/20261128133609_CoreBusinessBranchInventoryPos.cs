using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HisobPro.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class CoreBusinessBranchInventoryPos : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"
IF EXISTS (SELECT 1 FROM [Products] WHERE LEN([Name]) > 200 OR LEN([SKU]) > 64)
    THROW 51001, N'HisobPro migration stopped: product names or SKUs exceed the new limits. Correct these rows before retrying.', 1;
IF EXISTS (SELECT 1 FROM [Products] GROUP BY [BusinessId], LEFT([SKU], 64) HAVING COUNT(*) > 1)
    THROW 51002, N'HisobPro migration stopped: duplicate SKUs exist inside a business. Correct these rows before retrying.', 1;
IF EXISTS (SELECT 1 FROM [BusinessMembers] GROUP BY [BusinessId], [UserId] HAVING COUNT(*) > 1)
    THROW 51003, N'HisobPro migration stopped: duplicate business memberships exist. Correct these rows before retrying.', 1;
IF EXISTS (SELECT 1 FROM [BusinessMembers] WHERE TRY_CONVERT(uniqueidentifier, [UserId]) IS NOT NULL GROUP BY [BusinessId], TRY_CONVERT(uniqueidentifier, [UserId]) HAVING COUNT(*) > 1)
    THROW 51006, N'HisobPro migration stopped: multiple membership rows resolve to the same Identity user. Correct these rows before retrying.', 1;
IF EXISTS (SELECT 1 FROM [Products] WHERE [StockQuantity] < 0)
    THROW 51007, N'HisobPro migration stopped: negative legacy stock quantities must be reconciled before moving them to branch inventory.', 1;
IF EXISTS (SELECT 1 FROM [Businesses] WHERE LEN([Name]) > 160 OR LEN([OwnerId]) > 36)
    THROW 51004, N'HisobPro migration stopped: business names or owner IDs exceed the new limits. Correct these rows before retrying.', 1;
IF EXISTS (SELECT 1 FROM [BusinessMembers] WHERE LEN([UserId]) > 36)
    THROW 51005, N'HisobPro migration stopped: a member ID exceeds the expected Identity ID length.', 1;");

            migrationBuilder.DropForeignKey(
                name: "FK_BusinessMembers_Businesses_BusinessId",
                table: "BusinessMembers");

            migrationBuilder.DropForeignKey(
                name: "FK_Products_Businesses_BusinessId",
                table: "Products");

            migrationBuilder.DropIndex(
                name: "IX_Products_BusinessId",
                table: "Products");

            migrationBuilder.DropIndex(
                name: "IX_BusinessMembers_BusinessId",
                table: "BusinessMembers");

            migrationBuilder.AlterColumn<string>(
                name: "SKU",
                table: "Products",
                type: "nvarchar(64)",
                maxLength: 64,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.AlterColumn<string>(
                name: "Name",
                table: "Products",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.AddColumn<string>(
                name: "Barcode",
                table: "Products",
                type: "nvarchar(64)",
                maxLength: 64,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Category",
                table: "Products",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Description",
                table: "Products",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsActive",
                table: "Products",
                type: "bit",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<decimal>(
                name: "MinimumStockLevel",
                table: "Products",
                type: "decimal(18,3)",
                precision: 18,
                scale: 3,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AlterColumn<string>(
                name: "UserId",
                table: "BusinessMembers",
                type: "nvarchar(36)",
                maxLength: 36,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.AddColumn<bool>(
                name: "IsActive",
                table: "BusinessMembers",
                type: "bit",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AlterColumn<string>(
                name: "OwnerId",
                table: "Businesses",
                type: "nvarchar(36)",
                maxLength: 36,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.AlterColumn<string>(
                name: "Name",
                table: "Businesses",
                type: "nvarchar(160)",
                maxLength: 160,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.AddColumn<string>(
                name: "Address",
                table: "Businesses",
                type: "nvarchar(300)",
                maxLength: 300,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "CurrencyCode",
                table: "Businesses",
                type: "nvarchar(3)",
                maxLength: 3,
                nullable: false,
                defaultValue: "TJS");

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "InviteCodeExpiresAt",
                table: "Businesses",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "InviteCodeHash",
                table: "Businesses",
                type: "nvarchar(128)",
                maxLength: 128,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsActive",
                table: "Businesses",
                type: "bit",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<string>(
                name: "PhoneNumber",
                table: "Businesses",
                type: "nvarchar(32)",
                maxLength: 32,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "Branches",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    BusinessId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                    Type = table.Column<int>(type: "int", nullable: false),
                    Address = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    PhoneNumber = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Branches", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Branches_Businesses_BusinessId",
                        column: x => x.BusinessId,
                        principalTable: "Businesses",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Sales",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    BusinessId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    BranchId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ReceiptNumber = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    IdempotencyKey = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    IdempotencyFingerprint = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    CurrencyCode = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: false),
                    Subtotal = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Discount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Total = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(36)", maxLength: 36, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Sales", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "StockMovements",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    BusinessId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    BranchId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ProductId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Type = table.Column<int>(type: "int", nullable: false),
                    Quantity = table.Column<decimal>(type: "decimal(18,3)", precision: 18, scale: 3, nullable: false),
                    Reference = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: true),
                    UserId = table.Column<string>(type: "nvarchar(36)", maxLength: 36, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StockMovements", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "BranchInventories",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    BranchId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ProductId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Quantity = table.Column<decimal>(type: "decimal(18,3)", precision: 18, scale: 3, nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BranchInventories", x => x.Id);
                    table.ForeignKey(
                        name: "FK_BranchInventories_Branches_BranchId",
                        column: x => x.BranchId,
                        principalTable: "Branches",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_BranchInventories_Products_ProductId",
                        column: x => x.ProductId,
                        principalTable: "Products",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "BranchMembers",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    BranchId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UserId = table.Column<string>(type: "nvarchar(36)", maxLength: 36, nullable: false),
                    Role = table.Column<int>(type: "int", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BranchMembers", x => x.Id);
                    table.ForeignKey(
                        name: "FK_BranchMembers_Branches_BranchId",
                        column: x => x.BranchId,
                        principalTable: "Branches",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Payments",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SaleId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Method = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    Amount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    CurrencyCode = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Payments", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Payments_Sales_SaleId",
                        column: x => x.SaleId,
                        principalTable: "Sales",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "SaleItems",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SaleId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ProductId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ProductName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Quantity = table.Column<decimal>(type: "decimal(18,3)", precision: 18, scale: 3, nullable: false),
                    UnitPrice = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    LineTotal = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SaleItems", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SaleItems_Sales_SaleId",
                        column: x => x.SaleId,
                        principalTable: "Sales",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.Sql(@"
DECLARE @SeedBranches TABLE
(
    BusinessId uniqueidentifier NOT NULL PRIMARY KEY,
    RetailBranchId uniqueidentifier NOT NULL,
    WarehouseBranchId uniqueidentifier NOT NULL
);

INSERT INTO @SeedBranches (BusinessId, RetailBranchId, WarehouseBranchId)
SELECT [Id], NEWID(), NEWID() FROM [Businesses];

DECLARE @CreatedAt datetimeoffset = TODATETIMEOFFSET(SYSUTCDATETIME(), '+00:00');

INSERT INTO [Branches] ([Id], [BusinessId], [Name], [Type], [Address], [PhoneNumber], [IsActive], [CreatedAt])
SELECT [RetailBranchId], [BusinessId], N'Главный филиал', 1, NULL, NULL, 1, @CreatedAt FROM @SeedBranches
UNION ALL
SELECT [WarehouseBranchId], [BusinessId], N'Центральный склад', 3, NULL, NULL, 1, @CreatedAt FROM @SeedBranches;

UPDATE existingMember
SET [Role] = 1, [IsActive] = 1
FROM [BusinessMembers] AS existingMember
INNER JOIN [Businesses] AS business ON business.[Id] = existingMember.[BusinessId]
WHERE TRY_CONVERT(uniqueidentifier, existingMember.[UserId]) = TRY_CONVERT(uniqueidentifier, business.[OwnerId]);

INSERT INTO [BusinessMembers] ([Id], [UserId], [BusinessId], [Role], [IsActive], [CreatedAt])
SELECT NEWID(), CONVERT(nvarchar(36), userRow.[Id]), business.[Id], 1, 1, @CreatedAt
FROM [Businesses] AS business
INNER JOIN [AspNetUsers] AS userRow ON userRow.[Id] = TRY_CONVERT(uniqueidentifier, business.[OwnerId])
WHERE NOT EXISTS
(
    SELECT 1 FROM [BusinessMembers] AS existing
    WHERE existing.[BusinessId] = business.[Id]
      AND TRY_CONVERT(uniqueidentifier, existing.[UserId]) = userRow.[Id]
);

INSERT INTO [BranchMembers] ([Id], [BranchId], [UserId], [Role], [IsActive], [CreatedAt])
SELECT NEWID(), branchIds.[BranchId], CONVERT(nvarchar(36), userRow.[Id]), 1, 1, @CreatedAt
FROM @SeedBranches AS seed
INNER JOIN [Businesses] AS business ON business.[Id] = seed.[BusinessId]
INNER JOIN [AspNetUsers] AS userRow ON userRow.[Id] = TRY_CONVERT(uniqueidentifier, business.[OwnerId])
CROSS APPLY (VALUES (seed.[RetailBranchId]), (seed.[WarehouseBranchId])) AS branchIds([BranchId]);

INSERT INTO [BranchInventories] ([Id], [BranchId], [ProductId], [Quantity], [CreatedAt])
SELECT NEWID(), seed.[RetailBranchId], product.[Id], CONVERT(decimal(18,3), product.[StockQuantity]), @CreatedAt
FROM [Products] AS product
INNER JOIN @SeedBranches AS seed ON seed.[BusinessId] = product.[BusinessId];

INSERT INTO [StockMovements] ([Id], [BusinessId], [BranchId], [ProductId], [Type], [Quantity], [Reference], [UserId], [CreatedAt])
SELECT NEWID(), product.[BusinessId], seed.[RetailBranchId], product.[Id], 1,
       CONVERT(decimal(18,3), product.[StockQuantity]), N'Opening balance migrated from legacy product stock', business.[OwnerId], @CreatedAt
FROM [Products] AS product
INNER JOIN @SeedBranches AS seed ON seed.[BusinessId] = product.[BusinessId]
INNER JOIN [Businesses] AS business ON business.[Id] = product.[BusinessId]
WHERE product.[StockQuantity] > 0;");

            migrationBuilder.CreateIndex(
                name: "IX_Products_BusinessId_Barcode",
                table: "Products",
                columns: new[] { "BusinessId", "Barcode" },
                unique: true,
                filter: "[Barcode] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Products_BusinessId_SKU",
                table: "Products",
                columns: new[] { "BusinessId", "SKU" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_BusinessMembers_BusinessId_UserId",
                table: "BusinessMembers",
                columns: new[] { "BusinessId", "UserId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_BusinessMembers_UserId",
                table: "BusinessMembers",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_Businesses_InviteCodeHash",
                table: "Businesses",
                column: "InviteCodeHash",
                unique: true,
                filter: "[InviteCodeHash] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Branches_BusinessId_Name",
                table: "Branches",
                columns: new[] { "BusinessId", "Name" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_BranchInventories_BranchId_ProductId",
                table: "BranchInventories",
                columns: new[] { "BranchId", "ProductId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_BranchInventories_ProductId",
                table: "BranchInventories",
                column: "ProductId");

            migrationBuilder.CreateIndex(
                name: "IX_BranchMembers_BranchId_UserId",
                table: "BranchMembers",
                columns: new[] { "BranchId", "UserId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Payments_SaleId",
                table: "Payments",
                column: "SaleId");

            migrationBuilder.CreateIndex(
                name: "IX_SaleItems_SaleId",
                table: "SaleItems",
                column: "SaleId");

            migrationBuilder.CreateIndex(
                name: "IX_Sales_BusinessId_BranchId_CreatedAt",
                table: "Sales",
                columns: new[] { "BusinessId", "BranchId", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_Sales_BusinessId_BranchId_IdempotencyKey",
                table: "Sales",
                columns: new[] { "BusinessId", "BranchId", "IdempotencyKey" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Sales_BusinessId_ReceiptNumber",
                table: "Sales",
                columns: new[] { "BusinessId", "ReceiptNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_StockMovements_BusinessId_BranchId_ProductId_CreatedAt",
                table: "StockMovements",
                columns: new[] { "BusinessId", "BranchId", "ProductId", "CreatedAt" });

            migrationBuilder.AddForeignKey(
                name: "FK_BusinessMembers_Businesses_BusinessId",
                table: "BusinessMembers",
                column: "BusinessId",
                principalTable: "Businesses",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Products_Businesses_BusinessId",
                table: "Products",
                column: "BusinessId",
                principalTable: "Businesses",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_BusinessMembers_Businesses_BusinessId",
                table: "BusinessMembers");

            migrationBuilder.DropForeignKey(
                name: "FK_Products_Businesses_BusinessId",
                table: "Products");

            migrationBuilder.DropTable(
                name: "BranchInventories");

            migrationBuilder.DropTable(
                name: "BranchMembers");

            migrationBuilder.DropTable(
                name: "Payments");

            migrationBuilder.DropTable(
                name: "SaleItems");

            migrationBuilder.DropTable(
                name: "StockMovements");

            migrationBuilder.DropTable(
                name: "Branches");

            migrationBuilder.DropTable(
                name: "Sales");

            migrationBuilder.DropIndex(
                name: "IX_Products_BusinessId_Barcode",
                table: "Products");

            migrationBuilder.DropIndex(
                name: "IX_Products_BusinessId_SKU",
                table: "Products");

            migrationBuilder.DropIndex(
                name: "IX_BusinessMembers_BusinessId_UserId",
                table: "BusinessMembers");

            migrationBuilder.DropIndex(
                name: "IX_BusinessMembers_UserId",
                table: "BusinessMembers");

            migrationBuilder.DropIndex(
                name: "IX_Businesses_InviteCodeHash",
                table: "Businesses");

            migrationBuilder.DropColumn(
                name: "Barcode",
                table: "Products");

            migrationBuilder.DropColumn(
                name: "Category",
                table: "Products");

            migrationBuilder.DropColumn(
                name: "Description",
                table: "Products");

            migrationBuilder.DropColumn(
                name: "IsActive",
                table: "Products");

            migrationBuilder.DropColumn(
                name: "MinimumStockLevel",
                table: "Products");

            migrationBuilder.DropColumn(
                name: "IsActive",
                table: "BusinessMembers");

            migrationBuilder.DropColumn(
                name: "Address",
                table: "Businesses");

            migrationBuilder.DropColumn(
                name: "CurrencyCode",
                table: "Businesses");

            migrationBuilder.DropColumn(
                name: "InviteCodeExpiresAt",
                table: "Businesses");

            migrationBuilder.DropColumn(
                name: "InviteCodeHash",
                table: "Businesses");

            migrationBuilder.DropColumn(
                name: "IsActive",
                table: "Businesses");

            migrationBuilder.DropColumn(
                name: "PhoneNumber",
                table: "Businesses");

            migrationBuilder.AlterColumn<string>(
                name: "SKU",
                table: "Products",
                type: "nvarchar(max)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(64)",
                oldMaxLength: 64);

            migrationBuilder.AlterColumn<string>(
                name: "Name",
                table: "Products",
                type: "nvarchar(max)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(200)",
                oldMaxLength: 200);

            migrationBuilder.AlterColumn<string>(
                name: "UserId",
                table: "BusinessMembers",
                type: "nvarchar(max)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(36)",
                oldMaxLength: 36);

            migrationBuilder.AlterColumn<string>(
                name: "OwnerId",
                table: "Businesses",
                type: "nvarchar(max)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(36)",
                oldMaxLength: 36);

            migrationBuilder.AlterColumn<string>(
                name: "Name",
                table: "Businesses",
                type: "nvarchar(max)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(160)",
                oldMaxLength: 160);

            migrationBuilder.CreateIndex(
                name: "IX_Products_BusinessId",
                table: "Products",
                column: "BusinessId");

            migrationBuilder.CreateIndex(
                name: "IX_BusinessMembers_BusinessId",
                table: "BusinessMembers",
                column: "BusinessId");

            migrationBuilder.AddForeignKey(
                name: "FK_BusinessMembers_Businesses_BusinessId",
                table: "BusinessMembers",
                column: "BusinessId",
                principalTable: "Businesses",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_Products_Businesses_BusinessId",
                table: "Products",
                column: "BusinessId",
                principalTable: "Businesses",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
