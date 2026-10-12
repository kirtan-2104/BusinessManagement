-- ============================================================================
-- BUSINESS MANAGEMENT SaaS - INITIAL SCHEMA DDL (SQL SERVER)
-- Phase 2: Database and Domain Foundation
-- Schemas: [platform], [identity], [audit], [masterdata]
-- Precision standards: decimal(18,2) for money, decimal(18,4) for quantities, decimal(18,6) for rates
-- ============================================================================

-- Create Schemas if not exist
IF NOT EXISTS (SELECT * FROM sys.schemas WHERE name = 'platform') EXEC('CREATE SCHEMA platform');
IF NOT EXISTS (SELECT * FROM sys.schemas WHERE name = 'identity') EXEC('CREATE SCHEMA [identity]');
IF NOT EXISTS (SELECT * FROM sys.schemas WHERE name = 'audit') EXEC('CREATE SCHEMA audit');
IF NOT EXISTS (SELECT * FROM sys.schemas WHERE name = 'masterdata') EXEC('CREATE SCHEMA masterdata');
GO

-- ============================================================================
-- 1. PLATFORM SCHEMA (Tenants, Branches, Warehouses, Exchange Rates)
-- ============================================================================

IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'Tenants' AND schema_id = SCHEMA_ID('platform'))
BEGIN
    CREATE TABLE platform.Tenants (
        Id UNIQUEIDENTIFIER NOT NULL PRIMARY KEY,
        Code NVARCHAR(32) NOT NULL,
        Name NVARCHAR(256) NOT NULL,
        BusinessType INT NOT NULL DEFAULT 1, -- 1: Trading, 2: Manufacturing, etc.
        BaseCurrencyCode NVARCHAR(3) NOT NULL DEFAULT 'INR',
        IsActive BIT NOT NULL DEFAULT 1,
        ActiveModulesJson NVARCHAR(MAX) NOT NULL DEFAULT '[]',
        CreatedAt DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
        CreatedBy NVARCHAR(128) NOT NULL DEFAULT 'SYSTEM',
        UpdatedAt DATETIME2 NULL,
        UpdatedBy NVARCHAR(128) NULL,
        IsDeleted BIT NOT NULL DEFAULT 0,
        DeletedAt DATETIME2 NULL,
        DeletedBy NVARCHAR(128) NULL
    );

    CREATE UNIQUE INDEX UX_Tenants_Code ON platform.Tenants(Code) WHERE IsDeleted = 0;
END;
GO

IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'Branches' AND schema_id = SCHEMA_ID('platform'))
BEGIN
    CREATE TABLE platform.Branches (
        Id UNIQUEIDENTIFIER NOT NULL PRIMARY KEY,
        TenantId UNIQUEIDENTIFIER NOT NULL,
        Code NVARCHAR(32) NOT NULL,
        Name NVARCHAR(256) NOT NULL,
        GstNumber NVARCHAR(15) NULL,
        StateCode NVARCHAR(2) NULL,
        Country NVARCHAR(3) NOT NULL DEFAULT 'IND',
        IsActive BIT NOT NULL DEFAULT 1,
        CreatedAt DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
        CreatedBy NVARCHAR(128) NOT NULL DEFAULT 'SYSTEM',
        UpdatedAt DATETIME2 NULL,
        UpdatedBy NVARCHAR(128) NULL,
        IsDeleted BIT NOT NULL DEFAULT 0,
        DeletedAt DATETIME2 NULL,
        DeletedBy NVARCHAR(128) NULL,
        CONSTRAINT FK_Branches_Tenants FOREIGN KEY (TenantId) REFERENCES platform.Tenants(Id)
    );

    CREATE UNIQUE INDEX UX_Branches_TenantId_Code ON platform.Branches(TenantId, Code) WHERE IsDeleted = 0;
    CREATE INDEX IX_Branches_TenantId ON platform.Branches(TenantId);
END;
GO

IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'Warehouses' AND schema_id = SCHEMA_ID('platform'))
BEGIN
    CREATE TABLE platform.Warehouses (
        Id UNIQUEIDENTIFIER NOT NULL PRIMARY KEY,
        TenantId UNIQUEIDENTIFIER NOT NULL,
        BranchId UNIQUEIDENTIFIER NOT NULL,
        Code NVARCHAR(32) NOT NULL,
        Name NVARCHAR(256) NOT NULL,
        Location NVARCHAR(512) NULL,
        IsActive BIT NOT NULL DEFAULT 1,
        CreatedAt DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
        CreatedBy NVARCHAR(128) NOT NULL DEFAULT 'SYSTEM',
        UpdatedAt DATETIME2 NULL,
        UpdatedBy NVARCHAR(128) NULL,
        IsDeleted BIT NOT NULL DEFAULT 0,
        DeletedAt DATETIME2 NULL,
        DeletedBy NVARCHAR(128) NULL,
        CONSTRAINT FK_Warehouses_Branches FOREIGN KEY (BranchId) REFERENCES platform.Branches(Id)
    );

    CREATE UNIQUE INDEX UX_Warehouses_TenantId_BranchId_Code ON platform.Warehouses(TenantId, BranchId, Code) WHERE IsDeleted = 0;
    CREATE INDEX IX_Warehouses_TenantId ON platform.Warehouses(TenantId);
END;
GO

IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'ExchangeRates' AND schema_id = SCHEMA_ID('platform'))
BEGIN
    CREATE TABLE platform.ExchangeRates (
        Id UNIQUEIDENTIFIER NOT NULL PRIMARY KEY,
        TenantId UNIQUEIDENTIFIER NOT NULL,
        FromCurrency NVARCHAR(3) NOT NULL,
        ToCurrency NVARCHAR(3) NOT NULL,
        Rate DECIMAL(18,6) NOT NULL,
        EffectiveDate DATETIME2 NOT NULL,
        CreatedAt DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
        CreatedBy NVARCHAR(128) NOT NULL DEFAULT 'SYSTEM',
        UpdatedAt DATETIME2 NULL,
        UpdatedBy NVARCHAR(128) NULL
    );

    CREATE UNIQUE INDEX UX_ExchangeRates_Tenant_Currencies_Date 
        ON platform.ExchangeRates(TenantId, FromCurrency, ToCurrency, EffectiveDate);
    CREATE INDEX IX_ExchangeRates_TenantId ON platform.ExchangeRates(TenantId);
END;
GO

-- ============================================================================
-- 2. IDENTITY SCHEMA (Users, Roles, Permissions, UserRoles, RolePermissions)
-- ============================================================================

IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'Permissions' AND schema_id = SCHEMA_ID('identity'))
BEGIN
    CREATE TABLE [identity].Permissions (
        Id UNIQUEIDENTIFIER NOT NULL PRIMARY KEY,
        Code NVARCHAR(128) NOT NULL,
        Module NVARCHAR(64) NOT NULL,
        Description NVARCHAR(256) NOT NULL,
        CreatedAt DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME()
    );

    CREATE UNIQUE INDEX UX_Permissions_Code ON [identity].Permissions(Code);
END;
GO

IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'Roles' AND schema_id = SCHEMA_ID('identity'))
BEGIN
    CREATE TABLE [identity].Roles (
        Id UNIQUEIDENTIFIER NOT NULL PRIMARY KEY,
        TenantId UNIQUEIDENTIFIER NOT NULL,
        Name NVARCHAR(64) NOT NULL,
        Description NVARCHAR(256) NULL,
        IsSystemRole BIT NOT NULL DEFAULT 0,
        CreatedAt DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
        CreatedBy NVARCHAR(128) NOT NULL DEFAULT 'SYSTEM',
        UpdatedAt DATETIME2 NULL,
        UpdatedBy NVARCHAR(128) NULL,
        IsDeleted BIT NOT NULL DEFAULT 0,
        DeletedAt DATETIME2 NULL,
        DeletedBy NVARCHAR(128) NULL
    );

    CREATE UNIQUE INDEX UX_Roles_TenantId_Name ON [identity].Roles(TenantId, Name) WHERE IsDeleted = 0;
    CREATE INDEX IX_Roles_TenantId ON [identity].Roles(TenantId);
END;
GO

IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'RolePermissions' AND schema_id = SCHEMA_ID('identity'))
BEGIN
    CREATE TABLE [identity].RolePermissions (
        RoleId UNIQUEIDENTIFIER NOT NULL,
        PermissionId UNIQUEIDENTIFIER NOT NULL,
        GrantedAt DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
        CONSTRAINT PK_RolePermissions PRIMARY KEY (RoleId, PermissionId),
        CONSTRAINT FK_RolePermissions_Roles FOREIGN KEY (RoleId) REFERENCES [identity].Roles(Id) ON DELETE CASCADE,
        CONSTRAINT FK_RolePermissions_Permissions FOREIGN KEY (PermissionId) REFERENCES [identity].Permissions(Id) ON DELETE CASCADE
    );
END;
GO

IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'Users' AND schema_id = SCHEMA_ID('identity'))
BEGIN
    CREATE TABLE [identity].Users (
        Id UNIQUEIDENTIFIER NOT NULL PRIMARY KEY,
        TenantId UNIQUEIDENTIFIER NOT NULL,
        Email NVARCHAR(256) NOT NULL,
        PasswordHash NVARCHAR(512) NOT NULL,
        FullName NVARCHAR(128) NOT NULL,
        PhoneNumber NVARCHAR(32) NULL,
        IsActive BIT NOT NULL DEFAULT 1,
        LastLoginAt DATETIME2 NULL,
        CreatedAt DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
        CreatedBy NVARCHAR(128) NOT NULL DEFAULT 'SYSTEM',
        UpdatedAt DATETIME2 NULL,
        UpdatedBy NVARCHAR(128) NULL,
        IsDeleted BIT NOT NULL DEFAULT 0,
        DeletedAt DATETIME2 NULL,
        DeletedBy NVARCHAR(128) NULL
    );

    CREATE UNIQUE INDEX UX_Users_TenantId_Email ON [identity].Users(TenantId, Email) WHERE IsDeleted = 0;
    CREATE INDEX IX_Users_TenantId ON [identity].Users(TenantId);
END;
GO

IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'UserRoles' AND schema_id = SCHEMA_ID('identity'))
BEGIN
    CREATE TABLE [identity].UserRoles (
        UserId UNIQUEIDENTIFIER NOT NULL,
        RoleId UNIQUEIDENTIFIER NOT NULL,
        AssignedAt DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
        CONSTRAINT PK_UserRoles PRIMARY KEY (UserId, RoleId),
        CONSTRAINT FK_UserRoles_Users FOREIGN KEY (UserId) REFERENCES [identity].Users(Id) ON DELETE CASCADE,
        CONSTRAINT FK_UserRoles_Roles FOREIGN KEY (RoleId) REFERENCES [identity].Roles(Id) ON DELETE CASCADE
    );
END;
GO

IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'UserBranches' AND schema_id = SCHEMA_ID('identity'))
BEGIN
    CREATE TABLE [identity].UserBranches (
        UserId UNIQUEIDENTIFIER NOT NULL,
        BranchId UNIQUEIDENTIFIER NOT NULL,
        AssignedAt DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
        CONSTRAINT PK_UserBranches PRIMARY KEY (UserId, BranchId),
        CONSTRAINT FK_UserBranches_Users FOREIGN KEY (UserId) REFERENCES [identity].Users(Id) ON DELETE CASCADE
    );
END;
GO

-- ============================================================================
-- 3. AUDIT SCHEMA (Immutable Compliance Audit Logs)
-- ============================================================================

IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'AuditLogs' AND schema_id = SCHEMA_ID('audit'))
BEGIN
    CREATE TABLE audit.AuditLogs (
        Id UNIQUEIDENTIFIER NOT NULL PRIMARY KEY,
        TenantId UNIQUEIDENTIFIER NOT NULL,
        UserId UNIQUEIDENTIFIER NULL,
        UserEmail NVARCHAR(256) NULL,
        Action NVARCHAR(64) NOT NULL,        -- Create, Update, Delete, Login, Export
        EntityName NVARCHAR(128) NOT NULL,
        EntityId NVARCHAR(128) NOT NULL,
        OldValuesJson NVARCHAR(MAX) NULL,
        NewValuesJson NVARCHAR(MAX) NULL,
        IpAddress NVARCHAR(45) NULL,
        CorrelationId NVARCHAR(64) NULL,
        TimestampUtc DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME()
    );

    CREATE INDEX IX_AuditLogs_TenantId_Timestamp ON audit.AuditLogs(TenantId, TimestampUtc DESC);
    CREATE INDEX IX_AuditLogs_Entity ON audit.AuditLogs(TenantId, EntityName, EntityId);
END;
GO

-- ============================================================================
-- 4. MASTERDATA SCHEMA (Categories, UoMs, Products, Parties)
-- ============================================================================

IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'Categories' AND schema_id = SCHEMA_ID('masterdata'))
BEGIN
    CREATE TABLE masterdata.Categories (
        Id UNIQUEIDENTIFIER NOT NULL PRIMARY KEY,
        TenantId UNIQUEIDENTIFIER NOT NULL,
        Code NVARCHAR(32) NOT NULL,
        Name NVARCHAR(128) NOT NULL,
        ParentId UNIQUEIDENTIFIER NULL,
        IsActive BIT NOT NULL DEFAULT 1,
        CreatedAt DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
        CreatedBy NVARCHAR(128) NOT NULL DEFAULT 'SYSTEM',
        UpdatedAt DATETIME2 NULL,
        UpdatedBy NVARCHAR(128) NULL,
        IsDeleted BIT NOT NULL DEFAULT 0,
        DeletedAt DATETIME2 NULL,
        DeletedBy NVARCHAR(128) NULL,
        CONSTRAINT FK_Categories_Parent FOREIGN KEY (ParentId) REFERENCES masterdata.Categories(Id)
    );

    CREATE UNIQUE INDEX UX_Categories_TenantId_Code ON masterdata.Categories(TenantId, Code) WHERE IsDeleted = 0;
    CREATE INDEX IX_Categories_TenantId ON masterdata.Categories(TenantId);
END;
GO

IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'UnitsOfMeasure' AND schema_id = SCHEMA_ID('masterdata'))
BEGIN
    CREATE TABLE masterdata.UnitsOfMeasure (
        Id UNIQUEIDENTIFIER NOT NULL PRIMARY KEY,
        TenantId UNIQUEIDENTIFIER NOT NULL,
        Code NVARCHAR(16) NOT NULL,
        Name NVARCHAR(64) NOT NULL,
        Symbol NVARCHAR(16) NOT NULL,
        IsBaseUnit BIT NOT NULL DEFAULT 1,
        IsActive BIT NOT NULL DEFAULT 1,
        CreatedAt DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
        CreatedBy NVARCHAR(128) NOT NULL DEFAULT 'SYSTEM',
        UpdatedAt DATETIME2 NULL,
        UpdatedBy NVARCHAR(128) NULL,
        IsDeleted BIT NOT NULL DEFAULT 0,
        DeletedAt DATETIME2 NULL,
        DeletedBy NVARCHAR(128) NULL
    );

    CREATE UNIQUE INDEX UX_UnitsOfMeasure_TenantId_Code ON masterdata.UnitsOfMeasure(TenantId, Code) WHERE IsDeleted = 0;
    CREATE INDEX IX_UnitsOfMeasure_TenantId ON masterdata.UnitsOfMeasure(TenantId);
END;
GO

IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'Products' AND schema_id = SCHEMA_ID('masterdata'))
BEGIN
    CREATE TABLE masterdata.Products (
        Id UNIQUEIDENTIFIER NOT NULL PRIMARY KEY,
        TenantId UNIQUEIDENTIFIER NOT NULL,
        Code NVARCHAR(64) NOT NULL,
        Name NVARCHAR(256) NOT NULL,
        Description NVARCHAR(1024) NULL,
        CategoryId UNIQUEIDENTIFIER NULL,
        HsnCode NVARCHAR(16) NULL,
        
        -- Dual-Unit Quantities
        BaseUnitCode NVARCHAR(16) NOT NULL,
        SecondaryUnitCode NVARCHAR(16) NULL,
        ConversionFactor DECIMAL(18,4) NULL,

        -- Multi-Currency Pricing
        PurchasePrice DECIMAL(18,2) NOT NULL DEFAULT 0,
        PurchaseCurrency NVARCHAR(3) NOT NULL DEFAULT 'INR',
        SellingPrice DECIMAL(18,2) NOT NULL DEFAULT 0,
        SellingCurrency NVARCHAR(3) NOT NULL DEFAULT 'INR',

        -- Tax & Policy
        GstRatePercent DECIMAL(5,2) NOT NULL DEFAULT 18.00,
        AllowNegativeStock BIT NOT NULL DEFAULT 0,
        IsActive BIT NOT NULL DEFAULT 1,

        -- Extensible schema attribute bag
        AttributesJson NVARCHAR(MAX) NOT NULL DEFAULT '{}',

        -- Audit & Soft-Delete
        CreatedAt DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
        CreatedBy NVARCHAR(128) NOT NULL DEFAULT 'SYSTEM',
        UpdatedAt DATETIME2 NULL,
        UpdatedBy NVARCHAR(128) NULL,
        IsDeleted BIT NOT NULL DEFAULT 0,
        DeletedAt DATETIME2 NULL,
        DeletedBy NVARCHAR(128) NULL,
        CONSTRAINT FK_Products_Category FOREIGN KEY (CategoryId) REFERENCES masterdata.Categories(Id) ON DELETE SET NULL
    );

    CREATE UNIQUE INDEX UX_Products_TenantId_Code ON masterdata.Products(TenantId, Code) WHERE IsDeleted = 0;
    CREATE INDEX IX_Products_TenantId_CategoryId ON masterdata.Products(TenantId, CategoryId);
    CREATE INDEX IX_Products_TenantId ON masterdata.Products(TenantId);
END;
GO

IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'Parties' AND schema_id = SCHEMA_ID('masterdata'))
BEGIN
    CREATE TABLE masterdata.Parties (
        Id UNIQUEIDENTIFIER NOT NULL PRIMARY KEY,
        TenantId UNIQUEIDENTIFIER NOT NULL,
        Code NVARCHAR(64) NOT NULL,
        Name NVARCHAR(256) NOT NULL,
        PartyType INT NOT NULL, -- 1: Customer, 2: Supplier, 3: Both
        GstNumber NVARCHAR(15) NULL,
        PanNumber NVARCHAR(10) NULL,
        Email NVARCHAR(256) NULL,
        Phone NVARCHAR(32) NULL,
        AddressLine1 NVARCHAR(256) NULL,
        AddressLine2 NVARCHAR(256) NULL,
        City NVARCHAR(128) NULL,
        StateCode NVARCHAR(2) NULL,
        PostalCode NVARCHAR(16) NULL,
        Country NVARCHAR(3) NOT NULL DEFAULT 'IND',
        CreditLimit DECIMAL(18,2) NOT NULL DEFAULT 0,
        CreditLimitCurrency NVARCHAR(3) NOT NULL DEFAULT 'INR',
        PaymentTermsDays INT NOT NULL DEFAULT 30,
        IsActive BIT NOT NULL DEFAULT 1,
        CreatedAt DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
        CreatedBy NVARCHAR(128) NOT NULL DEFAULT 'SYSTEM',
        UpdatedAt DATETIME2 NULL,
        UpdatedBy NVARCHAR(128) NULL,
        IsDeleted BIT NOT NULL DEFAULT 0,
        DeletedAt DATETIME2 NULL,
        DeletedBy NVARCHAR(128) NULL
    );

    CREATE UNIQUE INDEX UX_Parties_TenantId_Code ON masterdata.Parties(TenantId, Code) WHERE IsDeleted = 0;
    CREATE INDEX IX_Parties_TenantId_GstNumber ON masterdata.Parties(TenantId, GstNumber) WHERE GstNumber IS NOT NULL AND IsDeleted = 0;
    CREATE INDEX IX_Parties_TenantId_PartyType ON masterdata.Parties(TenantId, PartyType);
    CREATE INDEX IX_Parties_TenantId ON masterdata.Parties(TenantId);
END;
GO
