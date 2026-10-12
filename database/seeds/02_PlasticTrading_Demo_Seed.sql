-- ============================================================================
-- BUSINESS MANAGEMENT SaaS - DEMO SEED DATA (SQL SERVER)
-- Flagship Tenant: Polymer Enterprises Ltd. (Plastic & Polymer Raw Material Trading)
-- ============================================================================

DECLARE @TenantId UNIQUEIDENTIFIER = '11111111-1111-1111-1111-111111111111';
DECLARE @BranchId UNIQUEIDENTIFIER = '22222222-2222-2222-2222-222222222222';
DECLARE @WarehouseId UNIQUEIDENTIFIER = '33333333-3333-3333-3333-333333333333';
DECLARE @AdminRoleId UNIQUEIDENTIFIER = '44444444-4444-4444-4444-444444444444';
DECLARE @AdminUserId UNIQUEIDENTIFIER = '55555555-5555-5555-5555-555555555555';

-- 1. Tenant
IF NOT EXISTS (SELECT 1 FROM platform.Tenants WHERE Id = @TenantId)
BEGIN
    INSERT INTO platform.Tenants (Id, Code, Name, BusinessType, BaseCurrencyCode, IsActive, ActiveModulesJson, CreatedBy)
    VALUES (
        @TenantId, 
        'POLYMER-TRADING', 
        'Polymer Enterprises Ltd.', 
        1, -- Trading
        'INR', 
        1, 
        '["MasterData","Sales","Purchase","Inventory","Payment","Reporting"]', 
        'SYSTEM'
    );
END;

-- 2. Branch
IF NOT EXISTS (SELECT 1 FROM platform.Branches WHERE Id = @BranchId)
BEGIN
    INSERT INTO platform.Branches (Id, TenantId, Code, Name, GstNumber, StateCode, Country, IsActive, CreatedBy)
    VALUES (
        @BranchId,
        @TenantId,
        'HQ-MUMBAI',
        'Mumbai Head Office & Trading Desk',
        '27AAACP0123M1Z5',
        '27', -- Maharashtra
        'IND',
        1,
        'SYSTEM'
    );
END;

-- 3. Warehouse
IF NOT EXISTS (SELECT 1 FROM platform.Warehouses WHERE Id = @WarehouseId)
BEGIN
    INSERT INTO platform.Warehouses (Id, TenantId, BranchId, Code, Name, Location, IsActive, CreatedBy)
    VALUES (
        @WarehouseId,
        @TenantId,
        @BranchId,
        'WH-BHIWANDI',
        'Bhiwandi Central Polymer Hub',
        'Plot 45, Mankoli Road, Bhiwandi, Maharashtra 421302',
        1,
        'SYSTEM'
    );
END;

-- 4. Multi-Currency Exchange Rate (USD to INR)
IF NOT EXISTS (SELECT 1 FROM platform.ExchangeRates WHERE TenantId = @TenantId AND FromCurrency = 'USD' AND ToCurrency = 'INR')
BEGIN
    INSERT INTO platform.ExchangeRates (Id, TenantId, FromCurrency, ToCurrency, Rate, EffectiveDate, CreatedBy)
    VALUES (
        NEWID(),
        @TenantId,
        'USD',
        'INR',
        86.500000,
        SYSUTCDATETIME(),
        'SYSTEM'
    );
END;

-- 5. Standard Roles for Tenant
IF NOT EXISTS (SELECT 1 FROM [identity].Roles WHERE Id = @AdminRoleId)
BEGIN
    INSERT INTO [identity].Roles (Id, TenantId, Name, Description, IsSystemRole, CreatedBy)
    VALUES (
        @AdminRoleId,
        @TenantId,
        'TenantAdmin',
        'Full operational and financial administrative privileges',
        1,
        'SYSTEM'
    );

    -- Grant all permissions to TenantAdmin
    INSERT INTO [identity].RolePermissions (RoleId, PermissionId)
    SELECT @AdminRoleId, p.Id
    FROM [identity].Permissions p
    WHERE NOT EXISTS (
        SELECT 1 FROM [identity].RolePermissions rp 
        WHERE rp.RoleId = @AdminRoleId AND rp.PermissionId = p.Id
    );
END;

-- 6. Admin User
IF NOT EXISTS (SELECT 1 FROM [identity].Users WHERE Id = @AdminUserId)
BEGIN
    INSERT INTO [identity].Users (Id, TenantId, Email, PasswordHash, FullName, PhoneNumber, IsActive, CreatedBy)
    VALUES (
        @AdminUserId,
        @TenantId,
        'admin@polymerenterprises.com',
        'AQAAAAIAAYagAAAAEO9v9T1/s3kZ0W0...', -- PBKDF2/Argon2 placeholder hash
        'Rajesh Sharma',
        '+91 98200 12345',
        1,
        'SYSTEM'
    );

    INSERT INTO [identity].UserRoles (UserId, RoleId)
    VALUES (@AdminUserId, @AdminRoleId);

    INSERT INTO [identity].UserBranches (UserId, BranchId)
    VALUES (@AdminUserId, @BranchId);
END;

-- 7. Units of Measure
IF NOT EXISTS (SELECT 1 FROM masterdata.UnitsOfMeasure WHERE TenantId = @TenantId AND Code = 'KG')
BEGIN
    INSERT INTO masterdata.UnitsOfMeasure (Id, TenantId, Code, Name, Symbol, IsBaseUnit, IsActive, CreatedBy)
    VALUES 
        (NEWID(), @TenantId, 'KG', 'Kilogram', 'kg', 1, 1, 'SYSTEM'),
        (NEWID(), @TenantId, 'MT', 'Metric Ton', 'MT', 0, 1, 'SYSTEM'),
        (NEWID(), @TenantId, 'BAG', '25 KG Bag', 'bag', 0, 1, 'SYSTEM'),
        (NEWID(), @TenantId, 'PCS', 'Pieces', 'pcs', 1, 1, 'SYSTEM');
END;

-- 8. Hierarchical Product Categories
DECLARE @CatPolymer UNIQUEIDENTIFIER = NEWID();
DECLARE @CatPE UNIQUEIDENTIFIER = NEWID();
DECLARE @CatPP UNIQUEIDENTIFIER = NEWID();

IF NOT EXISTS (SELECT 1 FROM masterdata.Categories WHERE TenantId = @TenantId AND Code = 'POLY')
BEGIN
    INSERT INTO masterdata.Categories (Id, TenantId, Code, Name, ParentId, CreatedBy)
    VALUES (@CatPolymer, @TenantId, 'POLY', 'Polymers & Resins', NULL, 'SYSTEM');

    INSERT INTO masterdata.Categories (Id, TenantId, Code, Name, ParentId, CreatedBy)
    VALUES 
        (@CatPE, @TenantId, 'PE', 'Polyethylene (PE)', @CatPolymer, 'SYSTEM'),
        (@CatPP, @TenantId, 'PP', 'Polypropylene (PP)', @CatPolymer, 'SYSTEM');
END
ELSE
BEGIN
    SELECT @CatPE = Id FROM masterdata.Categories WHERE TenantId = @TenantId AND Code = 'PE';
    SELECT @CatPP = Id FROM masterdata.Categories WHERE TenantId = @TenantId AND Code = 'PP';
END;

-- 9. Trading Products with Dual-Unit conversion and Polymer specifications
IF NOT EXISTS (SELECT 1 FROM masterdata.Products WHERE TenantId = @TenantId AND Code = 'HDPE-52GB003')
BEGIN
    INSERT INTO masterdata.Products (
        Id, TenantId, Code, Name, Description, CategoryId, HsnCode,
        BaseUnitCode, SecondaryUnitCode, ConversionFactor,
        PurchasePrice, PurchaseCurrency, SellingPrice, SellingCurrency,
        GstRatePercent, AllowNegativeStock, AttributesJson, CreatedBy
    )
    VALUES
    (
        NEWID(),
        @TenantId,
        'HDPE-52GB003',
        'HDPE Blow Moulding Grade 52GB003',
        'High density polyethylene blow grade for jerry cans and bottles (Reliance/IOCL prime virgin)',
        @CatPE,
        '39012000',
        'KG',
        'BAG',
        25.0000,
        96.50,
        'INR',
        104.00,
        'INR',
        18.00,
        0,
        '{"MFI": 0.35, "Density": 0.952, "GradeType": "Blow Moulding", "Producer": "Reliance Industries"}',
        'SYSTEM'
    ),
    (
        NEWID(),
        @TenantId,
        'PP-H110FU',
        'PP Homopolymer Injection Grade H110FU',
        'Polypropylene homopolymer for thin-wall packaging and houseware',
        @CatPP,
        '39021000',
        'KG',
        'BAG',
        25.0000,
        89.00,
        'INR',
        96.50,
        'INR',
        18.00,
        0,
        '{"MFI": 11.0, "Density": 0.905, "GradeType": "Injection Moulding", "Producer": "HPCL-Mittal Energy"}',
        'SYSTEM'
    ),
    (
        NEWID(),
        @TenantId,
        'LLDPE-010F18A',
        'LLDPE Film Grade 010F18A (Imported)',
        'Linear Low Density Polyethylene imported prime virgin film grade',
        @CatPE,
        '39011010',
        'KG',
        'MT',
        1000.0000,
        1050.00,
        'USD', -- Quoted in USD for imported contract
        98.00,
        'INR',
        18.00,
        0,
        '{"MFI": 1.0, "Density": 0.918, "GradeType": "Film Extrusion", "Producer": "Sabic"}',
        'SYSTEM'
    );
END;

-- 10. Parties (Customers & Suppliers)
IF NOT EXISTS (SELECT 1 FROM masterdata.Parties WHERE TenantId = @TenantId AND Code = 'CUST-OMEGA')
BEGIN
    INSERT INTO masterdata.Parties (
        Id, TenantId, Code, Name, PartyType, GstNumber, PanNumber,
        Email, Phone, AddressLine1, City, StateCode, Country,
        CreditLimit, CreditLimitCurrency, PaymentTermsDays, CreatedBy
    )
    VALUES
    (
        NEWID(),
        @TenantId,
        'CUST-OMEGA',
        'Omega Containers & Blowpack Pvt Ltd',
        1, -- Customer
        '27AAFCO8912K1ZG',
        'AAFCO8912K',
        'procurement@omegablowpack.com',
        '+91 22 2850 4400',
        'Plot C-12, MIDC Industrial Area, Tarapur',
        'Palghar',
        '27',
        'IND',
        2500000.00, -- 25 Lakh Credit Limit
        'INR',
        30,
        'SYSTEM'
    ),
    (
        NEWID(),
        @TenantId,
        'SUPP-RELIANCE',
        'Reliance Industries Limited (Petrochemicals)',
        2, -- Supplier
        '24AAACR1234F1ZV',
        'AAACR1234F',
        'petrochemicals@ril.com',
        '+91 22 3555 5000',
        'Maker Chambers IV, Nariman Point',
        'Mumbai',
        '27',
        'IND',
        0.00,
        'INR',
        0, -- Advance payment terms
        'SYSTEM'
    );
END;
GO

PRINT 'Plastic Trading demo seed completed successfully.';
