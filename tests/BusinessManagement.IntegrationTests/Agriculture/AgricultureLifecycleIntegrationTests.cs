using BusinessManagement.IntegrationTests.Database;
using BusinessManagement.Modules.Agriculture.DTOs;
using BusinessManagement.Modules.Agriculture.Entities;
using BusinessManagement.Modules.Agriculture.Persistence;
using BusinessManagement.Modules.Agriculture.Services;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace BusinessManagement.IntegrationTests.Agriculture;

public class AgricultureLifecycleIntegrationTests
{
    private static (
        AgricultureDbContext dbContext,
        CommodityAndSeasonService seasonCommodityService,
        HarvestAndProcurementService harvestService,
        StorageAndColdChainService storageService,
        Guid tenantId
    ) CreateTestEnvironment(string dbName)
    {
        var tenantId = Guid.NewGuid();
        var tenantContext = new TestTenantContext { TenantId = tenantId };
        var userContext = new TestCurrentUserContext();

        var options = new DbContextOptionsBuilder<AgricultureDbContext>()
            .UseInMemoryDatabase(dbName)
            .Options;

        var dbContext = new AgricultureDbContext(options, tenantContext, userContext);

        var seasonCommodityService = new CommodityAndSeasonService(dbContext, tenantContext);
        var harvestService = new HarvestAndProcurementService(dbContext, tenantContext);
        var storageService = new StorageAndColdChainService(dbContext, tenantContext);

        return (dbContext, seasonCommodityService, harvestService, storageService, tenantId);
    }

    [Fact]
    public async Task FullAgricultureLifecycle_Season_Commodity_MandiPrice_Weighbridge_HarvestLot_Storage_AndMultiTenantIsolation()
    {
        var dbName = $"AgriTestDb_{Guid.NewGuid()}";
        var (dbContext, seasonCommodityService, harvestService, storageService, tenantId) =
            CreateTestEnvironment(dbName);

        // 1. Create Crop Season
        var season = await seasonCommodityService.CreateSeasonAsync(new CreateCropSeasonRequest(
            SeasonName: "Rabi 2026-27",
            SeasonType: SeasonType.Rabi,
            Year: 2026,
            StartDate: new DateTime(2026, 10, 1),
            EndDate: new DateTime(2027, 3, 31),
            Description: "Winter sowing season for wheat, mustard, and gram"
        ));

        season.Should().NotBeNull();
        season.SeasonName.Should().Be("Rabi 2026-27");
        season.IsActive.Should().BeTrue();

        // 2. Create Agricultural Commodity
        var commodity = await seasonCommodityService.CreateCommodityAsync(new CreateCommodityRequest(
            CommodityCode: "CMD-MST-01",
            Name: "Yellow Mustard Seed",
            Category: CommodityCategory.Oilseeds,
            StandardUnit: "MT",
            MoistureTolerancePercentage: 8.0m,
            ForeignMatterTolerancePercentage: 1.0m,
            IsPerishable: false,
            Description: "High oil-content mustard seed"
        ));

        commodity.Should().NotBeNull();
        commodity.CommodityCode.Should().Be("CMD-MST-01");
        commodity.MoistureTolerancePercentage.Should().Be(8.0m);

        // 3. Record Daily Mandi Market Pricing
        var mandiPrice = await seasonCommodityService.RecordMandiPriceAsync(new RecordMandiPriceRequest(
            MandiMarketName: "Kota Krishi Upaj Mandi",
            State: "Rajasthan",
            CommodityId: commodity.Id,
            QualityGrade: QualityGrade.GradeA,
            PriceDate: DateTime.UtcNow,
            MinPricePerQuintal: 5400m,
            MaxPricePerQuintal: 5950m,
            ModalPricePerQuintal: 5750m,
            ArrivalsQuantityMT: 450m
        ));

        mandiPrice.Should().NotBeNull();
        mandiPrice.ModalPricePerQuintal.Should().Be(5750m);

        // 4. Create Weighbridge Ticket
        var weighbridge = await harvestService.CreateWeighbridgeTicketAsync(new CreateWeighbridgeTicketRequest(
            VehicleNumber: "RJ-20-GB-1122",
            DriverName: "Kishan Lal",
            GrossWeightKg: 24500m,
            TareWeightKg: 6500m,
            WeighmasterName: "Om Prakash",
            TicketTime: DateTime.UtcNow,
            Remarks: "Mustard intake consignment"
        ));

        weighbridge.Should().NotBeNull();
        weighbridge.NetWeightKg.Should().Be(18000m); // 24500 - 6500 = 18,000 kg (18 MT)

        // 5. Ingest Farmer Harvest Lot
        var farmerId = Guid.NewGuid();
        var lot = await harvestService.CreateHarvestLotAsync(new CreateHarvestLotRequest(
            CropSeasonId: season.Id,
            CommodityId: commodity.Id,
            FarmerPartyId: farmerId,
            FarmerName: "Ramswaroop Meena",
            HarvestDate: DateTime.UtcNow.AddDays(-1),
            NetWeightKg: weighbridge.NetWeightKg,
            AgreedPricePerKg: 0.58m,
            MoisturePercentage: 8.8m,
            QualityGrade: QualityGrade.FAQ,
            WeighbridgeTicketId: weighbridge.Id,
            Notes: "Farmer lot direct from farm gate"
        ));

        lot.Should().NotBeNull();
        lot.LotNumber.Should().StartWith("LOT-");
        lot.TotalProcurementAmount.Should().Be(10440m); // 18,000 * 0.58
        lot.Status.Should().Be(LotStatus.Received);

        // 6. Quality Moisture & Foreign Matter Inspection
        var inspectedLot = await harvestService.InspectLotQualityAsync(lot.Id, new InspectHarvestLotRequest(
            MoisturePercentage: 7.6m,
            QualityGrade: QualityGrade.GradeA,
            QualityInspectorRemarks: "Premium dry lot, well within 8% moisture tolerance"
        ));

        inspectedLot.Status.Should().Be(LotStatus.QualityInspected);
        inspectedLot.QualityGrade.Should().Be(QualityGrade.GradeA);

        // 7. Create Storage Facility Bin
        var storageBin = await storageService.CreateStorageBinAsync(new CreateStorageBinRequest(
            FacilityName: "Kota Silo Park #1",
            BinCode: "SILO-MST-01",
            StorageType: StorageType.GrainSilo,
            CapacityMT: 200m,
            TargetTemperatureCelsius: 18.0m,
            TargetHumidityPercentage: 60.0m,
            Notes: "Aerated stainless steel silo for oilseeds"
        ));

        storageBin.Should().NotBeNull();
        storageBin.AvailableCapacityMT.Should().Be(200m);

        // 8. Allocate Lot to Silo Bin
        var allocatedLot = await harvestService.AllocateStorageBinAsync(lot.Id, new AllocateHarvestLotStorageRequest(
            StorageBinId: storageBin.Id
        ));

        allocatedLot.Status.Should().Be(LotStatus.InStorage);
        allocatedLot.StorageBinCode.Should().Be("SILO-MST-01");

        // Bin utilization should be updated (18,000 kg = 18 MT)
        var updatedBin = await storageService.GetStorageBinByIdAsync(storageBin.Id);
        updatedBin.CurrentUtilizationMT.Should().Be(18m);
        updatedBin.AvailableCapacityMT.Should().Be(182m);

        // 9. Environmental Telemetry Log
        var envLog = await storageService.LogEnvironmentAsync(new LogStorageEnvironmentRequest(
            StorageBinId: storageBin.Id,
            LogTimestamp: DateTime.UtcNow,
            RecordedTemperatureCelsius: 18.2m,
            RecordedHumidityPercentage: 59.5m,
            ConditionStatus: StorageCondition.Optimal,
            Remarks: "Silo aeration operating normally"
        ));

        envLog.Should().NotBeNull();
        envLog.ConditionStatus.Should().Be(StorageCondition.Optimal);

        // 10. Multi-Tenant Isolation Verification
        var otherTenantId = Guid.NewGuid();
        var otherTenantContext = new TestTenantContext { TenantId = otherTenantId };
        var otherUserContext = new TestCurrentUserContext();
        var otherDbContext = new AgricultureDbContext(
            new DbContextOptionsBuilder<AgricultureDbContext>().UseInMemoryDatabase(dbName).Options,
            otherTenantContext,
            otherUserContext
        );

        var otherHarvestService = new HarvestAndProcurementService(otherDbContext, otherTenantContext);
        var otherLots = await otherHarvestService.GetHarvestLotsAsync();
        otherLots.Should().BeEmpty("Tenant isolation must ensure harvest lots are not visible across tenants.");

        var otherStorageService = new StorageAndColdChainService(otherDbContext, otherTenantContext);
        var otherBins = await otherStorageService.GetStorageBinsAsync();
        otherBins.Should().BeEmpty("Tenant isolation must ensure storage bins are not visible across tenants.");
    }
}
