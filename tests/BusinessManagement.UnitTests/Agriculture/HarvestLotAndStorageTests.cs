using BusinessManagement.Modules.Agriculture.Entities;
using Xunit;

namespace BusinessManagement.UnitTests.Agriculture;

public class HarvestLotAndStorageTests
{
    [Fact]
    public void HarvestLot_ProcurementCalculationsAndInspection_ShouldTrackAccurately()
    {
        var tenantId = Guid.NewGuid();
        var seasonId = Guid.NewGuid();
        var commodityId = Guid.NewGuid();
        var farmerId = Guid.NewGuid();

        // 15,000 kg (15 MT) @ $0.45 per kg = $6,750.00
        var lot = new HarvestLot(
            Guid.NewGuid(),
            tenantId,
            "LOT-2026-001",
            seasonId,
            "Kharif 2026",
            commodityId,
            "Basmati Rice 1121",
            farmerId,
            "Harpreet Singh",
            harvestDate: DateTime.UtcNow.AddDays(-2),
            netWeightKg: 15000m,
            agreedPricePerKg: 0.45m,
            moisturePercentage: 14.5m,
            qualityGrade: QualityGrade.FAQ,
            notes: "Direct farm gate procurement"
        );

        Assert.Equal(15000m, lot.NetWeightKg);
        Assert.Equal(0.45m, lot.AgreedPricePerKg);
        Assert.Equal(6750.00m, lot.TotalProcurementAmount);
        Assert.Equal(LotStatus.Received, lot.Status);

        // Quality inspection: Moisture brought down to 11.8% -> Grade A
        lot.InspectQuality(11.8m, QualityGrade.GradeA, "Meets premium export grade standard");
        Assert.Equal(11.8m, lot.MoisturePercentage);
        Assert.Equal(QualityGrade.GradeA, lot.QualityGrade);
        Assert.Equal(LotStatus.QualityInspected, lot.Status);

        // Storage allocation
        var binId = Guid.NewGuid();
        lot.AllocateStorage(binId, "SILO-04");
        Assert.Equal(binId, lot.StorageBinId);
        Assert.Equal("SILO-04", lot.StorageBinCode);
        Assert.Equal(LotStatus.InStorage, lot.Status);

        // Processing & Dispatch
        lot.MarkProcessed();
        Assert.Equal(LotStatus.Processed, lot.Status);

        lot.MarkDispatched();
        Assert.Equal(LotStatus.Dispatched, lot.Status);
    }

    [Fact]
    public void StorageBin_AllocationAndEnvironmentalLogs_ShouldMaintainColdChainIntegrity()
    {
        var tenantId = Guid.NewGuid();
        var bin = new StorageBin(
            Guid.NewGuid(),
            tenantId,
            "Central Agri Logistics Silo Park",
            "BIN-CS-02",
            StorageType.ColdStorage,
            capacityMT: 500m,
            targetTemperatureCelsius: 4.0m,
            targetHumidityPercentage: 85.0m,
            notes: "Temperature-controlled apple and potato cold storage"
        );

        Assert.Equal(500m, bin.CapacityMT);
        Assert.Equal(0m, bin.CurrentUtilizationMT);
        Assert.Equal(500m, bin.AvailableCapacityMT);
        Assert.True(bin.IsOperational);

        // Allocate 120 MT
        bin.Allocate(120m);
        Assert.Equal(120m, bin.CurrentUtilizationMT);
        Assert.Equal(380m, bin.AvailableCapacityMT);

        // Allocate 380 MT -> Full
        bin.Allocate(380m);
        Assert.Equal(500m, bin.CurrentUtilizationMT);
        Assert.Equal(0m, bin.AvailableCapacityMT);

        // Exceeding capacity throws
        Assert.Throws<InvalidOperationException>(() => bin.Allocate(5m));

        // Deallocate 200 MT
        bin.Deallocate(200m);
        Assert.Equal(300m, bin.CurrentUtilizationMT);
        Assert.Equal(200m, bin.AvailableCapacityMT);

        // Environmental Telemetry Log
        var log = new StorageEnvironmentalLog(
            Guid.NewGuid(),
            tenantId,
            bin.Id,
            bin.BinCode,
            DateTime.UtcNow,
            recordedTemperatureCelsius: 4.2m,
            recordedHumidityPercentage: 84.5m,
            StorageCondition.Optimal,
            "Sensor automated reading"
        );

        Assert.Equal(4.2m, log.RecordedTemperatureCelsius);
        Assert.Equal(84.5m, log.RecordedHumidityPercentage);
        Assert.Equal(StorageCondition.Optimal, log.ConditionStatus);
    }
}
