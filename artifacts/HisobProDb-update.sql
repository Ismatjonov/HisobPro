IF OBJECT_ID(N'[__EFMigrationsHistory]') IS NULL
BEGIN
    CREATE TABLE [__EFMigrationsHistory] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261127152927_InitialCreate'
)
BEGIN
    CREATE TABLE [Accounts] (
        [Id] uniqueidentifier NOT NULL,
        [Code] nvarchar(max) NOT NULL,
        [Name] nvarchar(max) NOT NULL,
        [Type] nvarchar(max) NOT NULL,
        [IsActive] bit NOT NULL,
        [CreatedAt] datetimeoffset NOT NULL,
        CONSTRAINT [PK_Accounts] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261127152927_InitialCreate'
)
BEGIN
    CREATE TABLE [AspNetRoles] (
        [Id] uniqueidentifier NOT NULL,
        [Name] nvarchar(256) NULL,
        [NormalizedName] nvarchar(256) NULL,
        [ConcurrencyStamp] nvarchar(max) NULL,
        CONSTRAINT [PK_AspNetRoles] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261127152927_InitialCreate'
)
BEGIN
    CREATE TABLE [AspNetUsers] (
        [Id] uniqueidentifier NOT NULL,
        [FullName] nvarchar(max) NOT NULL,
        [UserName] nvarchar(256) NULL,
        [NormalizedUserName] nvarchar(256) NULL,
        [Email] nvarchar(256) NULL,
        [NormalizedEmail] nvarchar(256) NULL,
        [EmailConfirmed] bit NOT NULL,
        [PasswordHash] nvarchar(max) NULL,
        [SecurityStamp] nvarchar(max) NULL,
        [ConcurrencyStamp] nvarchar(max) NULL,
        [PhoneNumber] nvarchar(max) NULL,
        [PhoneNumberConfirmed] bit NOT NULL,
        [TwoFactorEnabled] bit NOT NULL,
        [LockoutEnd] datetimeoffset NULL,
        [LockoutEnabled] bit NOT NULL,
        [AccessFailedCount] int NOT NULL,
        CONSTRAINT [PK_AspNetUsers] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261127152927_InitialCreate'
)
BEGIN
    CREATE TABLE [Businesses] (
        [Id] uniqueidentifier NOT NULL,
        [Name] nvarchar(max) NOT NULL,
        [OwnerId] nvarchar(max) NOT NULL,
        [CreatedAt] datetimeoffset NOT NULL,
        CONSTRAINT [PK_Businesses] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261127152927_InitialCreate'
)
BEGIN
    CREATE TABLE [Transactions] (
        [Id] uniqueidentifier NOT NULL,
        [TransactionDate] datetimeoffset NOT NULL,
        [Description] nvarchar(max) NOT NULL,
        [CreatedAt] datetimeoffset NOT NULL,
        CONSTRAINT [PK_Transactions] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261127152927_InitialCreate'
)
BEGIN
    CREATE TABLE [AspNetRoleClaims] (
        [Id] int NOT NULL IDENTITY,
        [RoleId] uniqueidentifier NOT NULL,
        [ClaimType] nvarchar(max) NULL,
        [ClaimValue] nvarchar(max) NULL,
        CONSTRAINT [PK_AspNetRoleClaims] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_AspNetRoleClaims_AspNetRoles_RoleId] FOREIGN KEY ([RoleId]) REFERENCES [AspNetRoles] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261127152927_InitialCreate'
)
BEGIN
    CREATE TABLE [AspNetUserClaims] (
        [Id] int NOT NULL IDENTITY,
        [UserId] uniqueidentifier NOT NULL,
        [ClaimType] nvarchar(max) NULL,
        [ClaimValue] nvarchar(max) NULL,
        CONSTRAINT [PK_AspNetUserClaims] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_AspNetUserClaims_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261127152927_InitialCreate'
)
BEGIN
    CREATE TABLE [AspNetUserLogins] (
        [LoginProvider] nvarchar(450) NOT NULL,
        [ProviderKey] nvarchar(450) NOT NULL,
        [ProviderDisplayName] nvarchar(max) NULL,
        [UserId] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_AspNetUserLogins] PRIMARY KEY ([LoginProvider], [ProviderKey]),
        CONSTRAINT [FK_AspNetUserLogins_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261127152927_InitialCreate'
)
BEGIN
    CREATE TABLE [AspNetUserRoles] (
        [UserId] uniqueidentifier NOT NULL,
        [RoleId] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_AspNetUserRoles] PRIMARY KEY ([UserId], [RoleId]),
        CONSTRAINT [FK_AspNetUserRoles_AspNetRoles_RoleId] FOREIGN KEY ([RoleId]) REFERENCES [AspNetRoles] ([Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_AspNetUserRoles_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261127152927_InitialCreate'
)
BEGIN
    CREATE TABLE [AspNetUserTokens] (
        [UserId] uniqueidentifier NOT NULL,
        [LoginProvider] nvarchar(450) NOT NULL,
        [Name] nvarchar(450) NOT NULL,
        [Value] nvarchar(max) NULL,
        CONSTRAINT [PK_AspNetUserTokens] PRIMARY KEY ([UserId], [LoginProvider], [Name]),
        CONSTRAINT [FK_AspNetUserTokens_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261127152927_InitialCreate'
)
BEGIN
    CREATE TABLE [BusinessMembers] (
        [Id] uniqueidentifier NOT NULL,
        [UserId] nvarchar(max) NOT NULL,
        [BusinessId] uniqueidentifier NOT NULL,
        [Role] int NOT NULL,
        [CreatedAt] datetimeoffset NOT NULL,
        CONSTRAINT [PK_BusinessMembers] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_BusinessMembers_Businesses_BusinessId] FOREIGN KEY ([BusinessId]) REFERENCES [Businesses] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261127152927_InitialCreate'
)
BEGIN
    CREATE TABLE [Products] (
        [Id] uniqueidentifier NOT NULL,
        [Name] nvarchar(max) NOT NULL,
        [SKU] nvarchar(max) NOT NULL,
        [PurchasePrice] decimal(18,2) NOT NULL,
        [SalePrice] decimal(18,2) NOT NULL,
        [StockQuantity] int NOT NULL,
        [BusinessId] uniqueidentifier NOT NULL,
        [CreatedAt] datetimeoffset NOT NULL,
        CONSTRAINT [PK_Products] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Products_Businesses_BusinessId] FOREIGN KEY ([BusinessId]) REFERENCES [Businesses] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261127152927_InitialCreate'
)
BEGIN
    CREATE TABLE [TransactionLines] (
        [Id] uniqueidentifier NOT NULL,
        [TransactionId] uniqueidentifier NOT NULL,
        [AccountId] uniqueidentifier NOT NULL,
        [Debit] decimal(18,2) NOT NULL,
        [Credit] decimal(18,2) NOT NULL,
        [CreatedAt] datetimeoffset NOT NULL,
        CONSTRAINT [PK_TransactionLines] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_TransactionLines_Accounts_AccountId] FOREIGN KEY ([AccountId]) REFERENCES [Accounts] ([Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_TransactionLines_Transactions_TransactionId] FOREIGN KEY ([TransactionId]) REFERENCES [Transactions] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261127152927_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_AspNetRoleClaims_RoleId] ON [AspNetRoleClaims] ([RoleId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261127152927_InitialCreate'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [RoleNameIndex] ON [AspNetRoles] ([NormalizedName]) WHERE [NormalizedName] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261127152927_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_AspNetUserClaims_UserId] ON [AspNetUserClaims] ([UserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261127152927_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_AspNetUserLogins_UserId] ON [AspNetUserLogins] ([UserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261127152927_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_AspNetUserRoles_RoleId] ON [AspNetUserRoles] ([RoleId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261127152927_InitialCreate'
)
BEGIN
    CREATE INDEX [EmailIndex] ON [AspNetUsers] ([NormalizedEmail]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261127152927_InitialCreate'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [UserNameIndex] ON [AspNetUsers] ([NormalizedUserName]) WHERE [NormalizedUserName] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261127152927_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_BusinessMembers_BusinessId] ON [BusinessMembers] ([BusinessId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261127152927_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Products_BusinessId] ON [Products] ([BusinessId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261127152927_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_TransactionLines_AccountId] ON [TransactionLines] ([AccountId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261127152927_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_TransactionLines_TransactionId] ON [TransactionLines] ([TransactionId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261127152927_InitialCreate'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261127152927_InitialCreate', N'10.0.15');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261128061739_ConfigureProductPrices'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261128061739_ConfigureProductPrices', N'10.0.15');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261128062128_ConfigureTransactionLineAmounts'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261128062128_ConfigureTransactionLineAmounts', N'10.0.15');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261128133609_CoreBusinessBranchInventoryPos'
)
BEGIN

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
        THROW 51005, N'HisobPro migration stopped: a member ID exceeds the expected Identity ID length.', 1;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261128133609_CoreBusinessBranchInventoryPos'
)
BEGIN
    ALTER TABLE [BusinessMembers] DROP CONSTRAINT [FK_BusinessMembers_Businesses_BusinessId];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261128133609_CoreBusinessBranchInventoryPos'
)
BEGIN
    ALTER TABLE [Products] DROP CONSTRAINT [FK_Products_Businesses_BusinessId];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261128133609_CoreBusinessBranchInventoryPos'
)
BEGIN
    DROP INDEX [IX_Products_BusinessId] ON [Products];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261128133609_CoreBusinessBranchInventoryPos'
)
BEGIN
    DROP INDEX [IX_BusinessMembers_BusinessId] ON [BusinessMembers];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261128133609_CoreBusinessBranchInventoryPos'
)
BEGIN
    DECLARE @var nvarchar(max);
    SELECT @var = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Products]') AND [c].[name] = N'SKU');
    IF @var IS NOT NULL EXEC(N'ALTER TABLE [Products] DROP CONSTRAINT ' + @var + ';');
    ALTER TABLE [Products] ALTER COLUMN [SKU] nvarchar(64) NOT NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261128133609_CoreBusinessBranchInventoryPos'
)
BEGIN
    DECLARE @var1 nvarchar(max);
    SELECT @var1 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Products]') AND [c].[name] = N'Name');
    IF @var1 IS NOT NULL EXEC(N'ALTER TABLE [Products] DROP CONSTRAINT ' + @var1 + ';');
    ALTER TABLE [Products] ALTER COLUMN [Name] nvarchar(200) NOT NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261128133609_CoreBusinessBranchInventoryPos'
)
BEGIN
    ALTER TABLE [Products] ADD [Barcode] nvarchar(64) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261128133609_CoreBusinessBranchInventoryPos'
)
BEGIN
    ALTER TABLE [Products] ADD [Category] nvarchar(100) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261128133609_CoreBusinessBranchInventoryPos'
)
BEGIN
    ALTER TABLE [Products] ADD [Description] nvarchar(max) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261128133609_CoreBusinessBranchInventoryPos'
)
BEGIN
    ALTER TABLE [Products] ADD [IsActive] bit NOT NULL DEFAULT CAST(1 AS bit);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261128133609_CoreBusinessBranchInventoryPos'
)
BEGIN
    ALTER TABLE [Products] ADD [MinimumStockLevel] decimal(18,3) NOT NULL DEFAULT 0.0;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261128133609_CoreBusinessBranchInventoryPos'
)
BEGIN
    DECLARE @var2 nvarchar(max);
    SELECT @var2 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[BusinessMembers]') AND [c].[name] = N'UserId');
    IF @var2 IS NOT NULL EXEC(N'ALTER TABLE [BusinessMembers] DROP CONSTRAINT ' + @var2 + ';');
    ALTER TABLE [BusinessMembers] ALTER COLUMN [UserId] nvarchar(36) NOT NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261128133609_CoreBusinessBranchInventoryPos'
)
BEGIN
    ALTER TABLE [BusinessMembers] ADD [IsActive] bit NOT NULL DEFAULT CAST(1 AS bit);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261128133609_CoreBusinessBranchInventoryPos'
)
BEGIN
    DECLARE @var3 nvarchar(max);
    SELECT @var3 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Businesses]') AND [c].[name] = N'OwnerId');
    IF @var3 IS NOT NULL EXEC(N'ALTER TABLE [Businesses] DROP CONSTRAINT ' + @var3 + ';');
    ALTER TABLE [Businesses] ALTER COLUMN [OwnerId] nvarchar(36) NOT NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261128133609_CoreBusinessBranchInventoryPos'
)
BEGIN
    DECLARE @var4 nvarchar(max);
    SELECT @var4 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Businesses]') AND [c].[name] = N'Name');
    IF @var4 IS NOT NULL EXEC(N'ALTER TABLE [Businesses] DROP CONSTRAINT ' + @var4 + ';');
    ALTER TABLE [Businesses] ALTER COLUMN [Name] nvarchar(160) NOT NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261128133609_CoreBusinessBranchInventoryPos'
)
BEGIN
    ALTER TABLE [Businesses] ADD [Address] nvarchar(300) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261128133609_CoreBusinessBranchInventoryPos'
)
BEGIN
    ALTER TABLE [Businesses] ADD [CurrencyCode] nvarchar(3) NOT NULL DEFAULT N'TJS';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261128133609_CoreBusinessBranchInventoryPos'
)
BEGIN
    ALTER TABLE [Businesses] ADD [InviteCodeExpiresAt] datetimeoffset NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261128133609_CoreBusinessBranchInventoryPos'
)
BEGIN
    ALTER TABLE [Businesses] ADD [InviteCodeHash] nvarchar(128) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261128133609_CoreBusinessBranchInventoryPos'
)
BEGIN
    ALTER TABLE [Businesses] ADD [IsActive] bit NOT NULL DEFAULT CAST(1 AS bit);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261128133609_CoreBusinessBranchInventoryPos'
)
BEGIN
    ALTER TABLE [Businesses] ADD [PhoneNumber] nvarchar(32) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261128133609_CoreBusinessBranchInventoryPos'
)
BEGIN
    CREATE TABLE [Branches] (
        [Id] uniqueidentifier NOT NULL,
        [BusinessId] uniqueidentifier NOT NULL,
        [Name] nvarchar(160) NOT NULL,
        [Type] int NOT NULL,
        [Address] nvarchar(300) NULL,
        [PhoneNumber] nvarchar(32) NULL,
        [IsActive] bit NOT NULL,
        [CreatedAt] datetimeoffset NOT NULL,
        CONSTRAINT [PK_Branches] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Branches_Businesses_BusinessId] FOREIGN KEY ([BusinessId]) REFERENCES [Businesses] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261128133609_CoreBusinessBranchInventoryPos'
)
BEGIN
    CREATE TABLE [Sales] (
        [Id] uniqueidentifier NOT NULL,
        [BusinessId] uniqueidentifier NOT NULL,
        [BranchId] uniqueidentifier NOT NULL,
        [ReceiptNumber] nvarchar(32) NOT NULL,
        [IdempotencyKey] nvarchar(100) NOT NULL,
        [IdempotencyFingerprint] nvarchar(64) NOT NULL,
        [CurrencyCode] nvarchar(3) NOT NULL,
        [Subtotal] decimal(18,2) NOT NULL,
        [Discount] decimal(18,2) NOT NULL,
        [Total] decimal(18,2) NOT NULL,
        [CreatedBy] nvarchar(36) NOT NULL,
        [CreatedAt] datetimeoffset NOT NULL,
        CONSTRAINT [PK_Sales] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261128133609_CoreBusinessBranchInventoryPos'
)
BEGIN
    CREATE TABLE [StockMovements] (
        [Id] uniqueidentifier NOT NULL,
        [BusinessId] uniqueidentifier NOT NULL,
        [BranchId] uniqueidentifier NOT NULL,
        [ProductId] uniqueidentifier NOT NULL,
        [Type] int NOT NULL,
        [Quantity] decimal(18,3) NOT NULL,
        [Reference] nvarchar(160) NULL,
        [UserId] nvarchar(36) NOT NULL,
        [CreatedAt] datetimeoffset NOT NULL,
        CONSTRAINT [PK_StockMovements] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261128133609_CoreBusinessBranchInventoryPos'
)
BEGIN
    CREATE TABLE [BranchInventories] (
        [Id] uniqueidentifier NOT NULL,
        [BranchId] uniqueidentifier NOT NULL,
        [ProductId] uniqueidentifier NOT NULL,
        [Quantity] decimal(18,3) NOT NULL,
        [RowVersion] rowversion NOT NULL,
        [CreatedAt] datetimeoffset NOT NULL,
        CONSTRAINT [PK_BranchInventories] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_BranchInventories_Branches_BranchId] FOREIGN KEY ([BranchId]) REFERENCES [Branches] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_BranchInventories_Products_ProductId] FOREIGN KEY ([ProductId]) REFERENCES [Products] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261128133609_CoreBusinessBranchInventoryPos'
)
BEGIN
    CREATE TABLE [BranchMembers] (
        [Id] uniqueidentifier NOT NULL,
        [BranchId] uniqueidentifier NOT NULL,
        [UserId] nvarchar(36) NOT NULL,
        [Role] int NOT NULL,
        [IsActive] bit NOT NULL,
        [CreatedAt] datetimeoffset NOT NULL,
        CONSTRAINT [PK_BranchMembers] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_BranchMembers_Branches_BranchId] FOREIGN KEY ([BranchId]) REFERENCES [Branches] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261128133609_CoreBusinessBranchInventoryPos'
)
BEGIN
    CREATE TABLE [Payments] (
        [Id] uniqueidentifier NOT NULL,
        [SaleId] uniqueidentifier NOT NULL,
        [Method] nvarchar(40) NOT NULL,
        [Amount] decimal(18,2) NOT NULL,
        [CurrencyCode] nvarchar(3) NOT NULL,
        [CreatedAt] datetimeoffset NOT NULL,
        CONSTRAINT [PK_Payments] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Payments_Sales_SaleId] FOREIGN KEY ([SaleId]) REFERENCES [Sales] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261128133609_CoreBusinessBranchInventoryPos'
)
BEGIN
    CREATE TABLE [SaleItems] (
        [Id] uniqueidentifier NOT NULL,
        [SaleId] uniqueidentifier NOT NULL,
        [ProductId] uniqueidentifier NOT NULL,
        [ProductName] nvarchar(200) NOT NULL,
        [Quantity] decimal(18,3) NOT NULL,
        [UnitPrice] decimal(18,2) NOT NULL,
        [LineTotal] decimal(18,2) NOT NULL,
        [CreatedAt] datetimeoffset NOT NULL,
        CONSTRAINT [PK_SaleItems] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_SaleItems_Sales_SaleId] FOREIGN KEY ([SaleId]) REFERENCES [Sales] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261128133609_CoreBusinessBranchInventoryPos'
)
BEGIN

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
    WHERE product.[StockQuantity] > 0;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261128133609_CoreBusinessBranchInventoryPos'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_Products_BusinessId_Barcode] ON [Products] ([BusinessId], [Barcode]) WHERE [Barcode] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261128133609_CoreBusinessBranchInventoryPos'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Products_BusinessId_SKU] ON [Products] ([BusinessId], [SKU]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261128133609_CoreBusinessBranchInventoryPos'
)
BEGIN
    CREATE UNIQUE INDEX [IX_BusinessMembers_BusinessId_UserId] ON [BusinessMembers] ([BusinessId], [UserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261128133609_CoreBusinessBranchInventoryPos'
)
BEGIN
    CREATE INDEX [IX_BusinessMembers_UserId] ON [BusinessMembers] ([UserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261128133609_CoreBusinessBranchInventoryPos'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_Businesses_InviteCodeHash] ON [Businesses] ([InviteCodeHash]) WHERE [InviteCodeHash] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261128133609_CoreBusinessBranchInventoryPos'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Branches_BusinessId_Name] ON [Branches] ([BusinessId], [Name]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261128133609_CoreBusinessBranchInventoryPos'
)
BEGIN
    CREATE UNIQUE INDEX [IX_BranchInventories_BranchId_ProductId] ON [BranchInventories] ([BranchId], [ProductId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261128133609_CoreBusinessBranchInventoryPos'
)
BEGIN
    CREATE INDEX [IX_BranchInventories_ProductId] ON [BranchInventories] ([ProductId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261128133609_CoreBusinessBranchInventoryPos'
)
BEGIN
    CREATE UNIQUE INDEX [IX_BranchMembers_BranchId_UserId] ON [BranchMembers] ([BranchId], [UserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261128133609_CoreBusinessBranchInventoryPos'
)
BEGIN
    CREATE INDEX [IX_Payments_SaleId] ON [Payments] ([SaleId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261128133609_CoreBusinessBranchInventoryPos'
)
BEGIN
    CREATE INDEX [IX_SaleItems_SaleId] ON [SaleItems] ([SaleId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261128133609_CoreBusinessBranchInventoryPos'
)
BEGIN
    CREATE INDEX [IX_Sales_BusinessId_BranchId_CreatedAt] ON [Sales] ([BusinessId], [BranchId], [CreatedAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261128133609_CoreBusinessBranchInventoryPos'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Sales_BusinessId_BranchId_IdempotencyKey] ON [Sales] ([BusinessId], [BranchId], [IdempotencyKey]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261128133609_CoreBusinessBranchInventoryPos'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Sales_BusinessId_ReceiptNumber] ON [Sales] ([BusinessId], [ReceiptNumber]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261128133609_CoreBusinessBranchInventoryPos'
)
BEGIN
    CREATE INDEX [IX_StockMovements_BusinessId_BranchId_ProductId_CreatedAt] ON [StockMovements] ([BusinessId], [BranchId], [ProductId], [CreatedAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261128133609_CoreBusinessBranchInventoryPos'
)
BEGIN
    ALTER TABLE [BusinessMembers] ADD CONSTRAINT [FK_BusinessMembers_Businesses_BusinessId] FOREIGN KEY ([BusinessId]) REFERENCES [Businesses] ([Id]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261128133609_CoreBusinessBranchInventoryPos'
)
BEGIN
    ALTER TABLE [Products] ADD CONSTRAINT [FK_Products_Businesses_BusinessId] FOREIGN KEY ([BusinessId]) REFERENCES [Businesses] ([Id]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261128133609_CoreBusinessBranchInventoryPos'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261128133609_CoreBusinessBranchInventoryPos', N'10.0.15');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261128141754_FinanceExpenses'
)
BEGIN
    CREATE TABLE [Expenses] (
        [Id] uniqueidentifier NOT NULL,
        [BusinessId] uniqueidentifier NOT NULL,
        [BranchId] uniqueidentifier NULL,
        [Category] nvarchar(80) NOT NULL,
        [Description] nvarchar(500) NOT NULL,
        [Amount] decimal(18,2) NOT NULL,
        [CurrencyCode] nvarchar(3) NOT NULL,
        [ExpenseDate] date NOT NULL,
        [CreatedBy] nvarchar(450) NOT NULL,
        [IsVoided] bit NOT NULL,
        [VoidedAt] datetimeoffset NULL,
        [VoidedBy] nvarchar(450) NULL,
        [CreatedAt] datetimeoffset NOT NULL,
        CONSTRAINT [PK_Expenses] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_Expenses_Amount_Positive] CHECK ([Amount] > 0),
        CONSTRAINT [FK_Expenses_Branches_BranchId] FOREIGN KEY ([BranchId]) REFERENCES [Branches] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Expenses_Businesses_BusinessId] FOREIGN KEY ([BusinessId]) REFERENCES [Businesses] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261128141754_FinanceExpenses'
)
BEGIN
    CREATE INDEX [IX_Expenses_BranchId] ON [Expenses] ([BranchId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261128141754_FinanceExpenses'
)
BEGIN
    CREATE INDEX [IX_Expenses_BusinessId_ExpenseDate_BranchId_IsVoided] ON [Expenses] ([BusinessId], [ExpenseDate], [BranchId], [IsVoided]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261128141754_FinanceExpenses'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261128141754_FinanceExpenses', N'10.0.15');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261128164535_ProductCategories'
)
BEGIN
    CREATE TABLE [ProductCategories] (
        [Id] uniqueidentifier NOT NULL,
        [BusinessId] uniqueidentifier NOT NULL,
        [Name] nvarchar(100) NOT NULL,
        [CreatedAt] datetimeoffset NOT NULL,
        CONSTRAINT [PK_ProductCategories] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_ProductCategories_Businesses_BusinessId] FOREIGN KEY ([BusinessId]) REFERENCES [Businesses] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261128164535_ProductCategories'
)
BEGIN
    CREATE UNIQUE INDEX [IX_ProductCategories_BusinessId_Name] ON [ProductCategories] ([BusinessId], [Name]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261128164535_ProductCategories'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261128164535_ProductCategories', N'10.0.15');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261128182044_PurchaseAndCashflow'
)
BEGIN
    DECLARE @var5 nvarchar(max);
    SELECT @var5 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Payments]') AND [c].[name] = N'SaleId');
    IF @var5 IS NOT NULL EXEC(N'ALTER TABLE [Payments] DROP CONSTRAINT ' + @var5 + ';');
    ALTER TABLE [Payments] ALTER COLUMN [SaleId] uniqueidentifier NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261128182044_PurchaseAndCashflow'
)
BEGIN
    ALTER TABLE [Payments] ADD [PurchaseId] uniqueidentifier NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261128182044_PurchaseAndCashflow'
)
BEGIN
    ALTER TABLE [Expenses] ADD [PaymentMethod] nvarchar(20) NOT NULL DEFAULT N'Cash';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261128182044_PurchaseAndCashflow'
)
BEGIN
    CREATE TABLE [Purchases] (
        [Id] uniqueidentifier NOT NULL,
        [BusinessId] uniqueidentifier NOT NULL,
        [BranchId] uniqueidentifier NOT NULL,
        [SupplierName] nvarchar(160) NULL,
        [InvoiceNumber] nvarchar(64) NULL,
        [CurrencyCode] nvarchar(3) NOT NULL,
        [Total] decimal(18,2) NOT NULL,
        [CreatedBy] nvarchar(36) NOT NULL,
        [CreatedAt] datetimeoffset NOT NULL,
        CONSTRAINT [PK_Purchases] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Purchases_Branches_BranchId] FOREIGN KEY ([BranchId]) REFERENCES [Branches] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Purchases_Businesses_BusinessId] FOREIGN KEY ([BusinessId]) REFERENCES [Businesses] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261128182044_PurchaseAndCashflow'
)
BEGIN
    CREATE TABLE [PurchaseItems] (
        [Id] uniqueidentifier NOT NULL,
        [PurchaseId] uniqueidentifier NOT NULL,
        [ProductId] uniqueidentifier NOT NULL,
        [ProductName] nvarchar(200) NOT NULL,
        [Quantity] decimal(18,3) NOT NULL,
        [UnitCost] decimal(18,2) NOT NULL,
        [LineTotal] decimal(18,2) NOT NULL,
        [CreatedAt] datetimeoffset NOT NULL,
        CONSTRAINT [PK_PurchaseItems] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_PurchaseItems_Purchases_PurchaseId] FOREIGN KEY ([PurchaseId]) REFERENCES [Purchases] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261128182044_PurchaseAndCashflow'
)
BEGIN
    CREATE INDEX [IX_Payments_PurchaseId] ON [Payments] ([PurchaseId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261128182044_PurchaseAndCashflow'
)
BEGIN
    EXEC(N'ALTER TABLE [Payments] ADD CONSTRAINT [CK_Payments_OneSource] CHECK (([SaleId] IS NOT NULL AND [PurchaseId] IS NULL) OR ([SaleId] IS NULL AND [PurchaseId] IS NOT NULL))');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261128182044_PurchaseAndCashflow'
)
BEGIN
    CREATE INDEX [IX_PurchaseItems_ProductId] ON [PurchaseItems] ([ProductId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261128182044_PurchaseAndCashflow'
)
BEGIN
    CREATE INDEX [IX_PurchaseItems_PurchaseId] ON [PurchaseItems] ([PurchaseId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261128182044_PurchaseAndCashflow'
)
BEGIN
    CREATE INDEX [IX_Purchases_BranchId] ON [Purchases] ([BranchId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261128182044_PurchaseAndCashflow'
)
BEGIN
    CREATE INDEX [IX_Purchases_BusinessId_CreatedAt] ON [Purchases] ([BusinessId], [CreatedAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261128182044_PurchaseAndCashflow'
)
BEGIN
    ALTER TABLE [Payments] ADD CONSTRAINT [FK_Payments_Purchases_PurchaseId] FOREIGN KEY ([PurchaseId]) REFERENCES [Purchases] ([Id]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261128182044_PurchaseAndCashflow'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261128182044_PurchaseAndCashflow', N'10.0.15');
END;

COMMIT;
GO

