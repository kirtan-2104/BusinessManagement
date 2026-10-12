using BusinessManagement.IntegrationTests.Database;
using BusinessManagement.Modules.MasterData.DTOs;
using BusinessManagement.Modules.MasterData.Entities;
using BusinessManagement.Modules.MasterData.Persistence;
using BusinessManagement.Modules.MasterData.Services;
using BusinessManagement.Platform.Tenancy.DTOs;
using BusinessManagement.Platform.Tenancy.Persistence;
using BusinessManagement.Platform.Tenancy.Services;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace BusinessManagement.IntegrationTests.MasterData;

public class MasterDataIntegrationTests
{
    private static MasterDataDbContext CreateMasterDbContext(TestTenantContext tenantContext, string dbName)
    {
        var options = new DbContextOptionsBuilder<MasterDataDbContext>()
            .UseInMemoryDatabase(dbName)
            .Options;

        return new MasterDataDbContext(options, tenantContext, new TestCurrentUserContext());
    }

    private static TenancyDbContext CreateTenancyDbContext(TestTenantContext tenantContext, string dbName)
    {
        var options = new DbContextOptionsBuilder<TenancyDbContext>()
            .UseInMemoryDatabase(dbName)
            .Options;

        return new TenancyDbContext(options, tenantContext, new TestCurrentUserContext());
    }

    [Fact]
    public async Task Products_MultiTenancyIsolation_And_DuplicateEnforcement()
    {
        var dbName = Guid.NewGuid().ToString();
        var tenantA = new TestTenantContext { TenantId = Guid.NewGuid(), TenantCode = "TENANT_A" };
        var tenantB = new TestTenantContext { TenantId = Guid.NewGuid(), TenantCode = "TENANT_B" };

        var dbA = CreateMasterDbContext(tenantA, dbName);
        var serviceA = new ProductService(dbA, tenantA);

        // 1. Create product in Tenant A
        var createRequest = new CreateProductRequest(
            Code: "POLY-HDPE-5502",
            Name: "HDPE Blow Moulding 5502",
            BaseUnitCode: "KG",
            PurchasePrice: 110.00m,
            SellingPrice: 116.50m,
            SecondaryUnitCode: "BAG",
            ConversionFactor: 25.0000m,
            HsnCode: "39012000",
            GstRatePercent: 18.00m);

        var createResult = await serviceA.CreateAsync(createRequest);
        createResult.IsSuccess.Should().BeTrue();
        createResult.Value!.Code.Should().Be("POLY-HDPE-5502");

        // 2. Tenant A attempts to create duplicate code -> Should fail
        var duplicateResult = await serviceA.CreateAsync(createRequest);
        duplicateResult.IsFailure.Should().BeTrue();
        duplicateResult.Error.Code.Should().Be("ProductCodeExists");

        // 3. Query from Tenant B context -> Must be empty (strict tenant isolation)
        var dbB = CreateMasterDbContext(tenantB, dbName);
        var serviceB = new ProductService(dbB, tenantB);

        var listB = await serviceB.GetPagedAsync(new ProductFilter(), 1, 20);
        listB.IsSuccess.Should().BeTrue();
        listB.Value!.TotalCount.Should().Be(0);

        // 4. Tenant B can create the SAME product code without conflict
        var createResultB = await serviceB.CreateAsync(createRequest);
        createResultB.IsSuccess.Should().BeTrue();

        // 5. Test unit conversion calculation
        var calcResult = await serviceA.CalculateConversionAsync(createResult.Value!.Id, 1000m, "KG");
        calcResult.IsSuccess.Should().BeTrue();
        calcResult.Value!.ConvertedQuantity.Should().Be(40.0000m); // 1000 KG / 25 = 40 BAGS
    }

    [Fact]
    public async Task Categories_TreeAndCyclePrevention()
    {
        var dbName = Guid.NewGuid().ToString();
        var tenant = new TestTenantContext { TenantId = Guid.NewGuid(), TenantCode = "TENANT_CAT" };
        var db = CreateMasterDbContext(tenant, dbName);
        var service = new CategoryService(db, tenant);

        // 1. Create Root Category: Polymers
        var root = await service.CreateAsync(new CreateCategoryRequest("POLY", "Polymers"));
        root.IsSuccess.Should().BeTrue();

        // 2. Create Child Category: Polyethylene under Polymers
        var child = await service.CreateAsync(new CreateCategoryRequest("PE", "Polyethylene", root.Value!.Id));
        child.IsSuccess.Should().BeTrue();

        // 3. Prevent Self-Parenting
        var selfParent = await service.UpdateAsync(child.Value!.Id, new UpdateCategoryRequest("PE", child.Value!.Id));
        selfParent.IsFailure.Should().BeTrue();
        selfParent.Error.Code.Should().Be("VALIDATION_PARENTID");

        // 4. Verify Tree Structure
        var treeResult = await service.GetTreeAsync();
        treeResult.IsSuccess.Should().BeTrue();
        treeResult.Value!.Should().HaveCount(1);
        treeResult.Value![0].Code.Should().Be("POLY");
        treeResult.Value![0].Children.Should().HaveCount(1);
        treeResult.Value![0].Children[0].Code.Should().Be("PE");
    }

    [Fact]
    public async Task Parties_GstinValidation_And_DuplicateProtection()
    {
        var dbName = Guid.NewGuid().ToString();
        var tenant = new TestTenantContext { TenantId = Guid.NewGuid(), TenantCode = "TENANT_PARTY" };
        var db = CreateMasterDbContext(tenant, dbName);
        var service = new PartyService(db, tenant);

        // 1. Invalid GSTIN format should fail
        var invalidGst = await service.CreateAsync(new CreatePartyRequest(
            Code: "CUST-001",
            Name: "Invalid GST Party",
            PartyType: PartyType.Customer,
            GstNumber: "INVALID_GST_NUMBER"));

        invalidGst.IsFailure.Should().BeTrue();
        invalidGst.Error.Code.Should().Be("VALIDATION_GSTNUMBER");

        // 2. Valid GSTIN succeeds and extracts PAN
        var validGst = await service.CreateAsync(new CreatePartyRequest(
            Code: "CUST-001",
            Name: "Reliance Industries Ltd",
            PartyType: PartyType.Supplier,
            GstNumber: "27AABCR1234F1Z8",
            City: "Mumbai",
            State: "Maharashtra",
            StateCode: "27",
            CreditLimit: 1000000m,
            CreditDays: 30));

        validGst.IsSuccess.Should().BeTrue();
        validGst.Value!.PanNumber.Should().Be("AABCR1234F");
        validGst.Value!.StateCode.Should().Be("27");

        // 3. Duplicate code fails
        var duplicate = await service.CreateAsync(new CreatePartyRequest(
            Code: "CUST-001",
            Name: "Duplicate Customer",
            PartyType: PartyType.Customer));

        duplicate.IsFailure.Should().BeTrue();
        duplicate.Error.Code.Should().Be("PartyCodeExists");
    }

    [Fact]
    public async Task LocationService_BranchAndWarehouseCreation()
    {
        var dbName = Guid.NewGuid().ToString();
        var tenant = new TestTenantContext { TenantId = Guid.NewGuid(), TenantCode = "TENANT_LOC" };
        var db = CreateTenancyDbContext(tenant, dbName);
        var service = new LocationService(db, tenant);

        // 1. Create Branch
        var branch = await service.CreateBranchAsync(new CreateBranchRequest(
            Code: "BR-BHIWANDI",
            Name: "Bhiwandi Central Branch",
            GstNumber: "27AABCR1234F1Z8",
            City: "Bhiwandi",
            State: "Maharashtra",
            StateCode: "27"));

        branch.IsSuccess.Should().BeTrue();

        // 2. Create Warehouse under Branch
        var warehouse = await service.CreateWarehouseAsync(new CreateWarehouseRequest(
            BranchId: branch.Value!.Id,
            Code: "WH-MAIN",
            Name: "Bhiwandi Godown A-1",
            Address: "Gala No 101, Indian Corporation Compound"));

        warehouse.IsSuccess.Should().BeTrue();
        warehouse.Value!.BranchName.Should().Be("Bhiwandi Central Branch");

        // 3. Query warehouses
        var whList = await service.GetWarehousesAsync(branch.Value!.Id);
        whList.IsSuccess.Should().BeTrue();
        whList.Value!.Should().HaveCount(1);
    }
}
