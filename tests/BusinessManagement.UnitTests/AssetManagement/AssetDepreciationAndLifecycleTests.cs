using BusinessManagement.Modules.AssetManagement.Entities;
using Xunit;

namespace BusinessManagement.UnitTests.AssetManagement;

/// <summary>
/// Unit tests for Fixed Asset domain methods:
/// SLM/WDV depreciation, net book value, disposal gain/loss,
/// maintenance lifecycle, and insurance expiry.
/// </summary>
public class AssetDepreciationAndLifecycleTests
{
    // ─── SLM Depreciation ─────────────────────────────────────────────────────

    [Fact]
    public void CalculateSlmMonthlyDepreciation_ShouldReturnCorrectAmount()
    {
        // Cost=₹1,20,000; Salvage=₹10,000; Life=55 months → Monthly=(110000/55)=2000
        var asset = new FixedAsset
        {
            PurchaseCost = 120000m,
            SalvageValue = 10000m,
            UsefulLifeMonths = 55,
            DepreciationMethod = DepreciationMethod.StraightLine,
            AccumulatedDepreciation = 0m,
            Status = AssetStatus.Active
        };
        var monthly = asset.CalculateSlmMonthlyDepreciation();
        Assert.Equal(2000m, monthly);
    }

    [Fact]
    public void CalculateSlmMonthlyDepreciation_FullyDepreciated_ShouldReturnZero()
    {
        var asset = new FixedAsset
        {
            PurchaseCost = 50000m,
            SalvageValue = 5000m,
            UsefulLifeMonths = 36,
            AccumulatedDepreciation = 45000m,  // = TotalCost - Salvage → fully depreciated
            Status = AssetStatus.Active
        };
        Assert.Equal(0m, asset.CalculateSlmMonthlyDepreciation());
    }

    [Fact]
    public void CalculateSlmMonthlyDepreciation_NullUsefulLife_ShouldReturnZero()
    {
        var asset = new FixedAsset
        {
            PurchaseCost = 60000m,
            SalvageValue = 5000m,
            UsefulLifeMonths = null,
            AccumulatedDepreciation = 0m,
            Status = AssetStatus.Active
        };
        Assert.Equal(0m, asset.CalculateSlmMonthlyDepreciation());
    }

    // ─── WDV Depreciation ─────────────────────────────────────────────────────

    [Fact]
    public void CalculateWdvMonthlyDepreciation_ShouldReturnCorrectAmount()
    {
        // NBV=₹1,00,000; Rate=15% p.a. → Monthly=100000*0.15/12=1250
        var asset = new FixedAsset
        {
            PurchaseCost = 100000m,
            SalvageValue = 5000m,
            DepreciationRate = 15m,  // 15% per annum
            AccumulatedDepreciation = 0m,
            DepreciationMethod = DepreciationMethod.WrittenDownValue,
            Status = AssetStatus.Active
        };
        var monthly = asset.CalculateWdvMonthlyDepreciation();
        Assert.Equal(Math.Round(100000m * 0.15m / 12m, 2), monthly);
    }

    [Fact]
    public void CalculateWdvMonthlyDepreciation_ShouldCapAtSalvageValue()
    {
        // NBV almost at salvage: remaining = 100; monthly would normally be more
        var asset = new FixedAsset
        {
            PurchaseCost = 10000m,
            SalvageValue = 9900m,
            DepreciationRate = 50m,
            AccumulatedDepreciation = 0m,
            Status = AssetStatus.Active
        };
        // NBV = 10000, monthly = 10000*0.50/12 = 416.67, but remaining cap = 100
        var monthly = asset.CalculateWdvMonthlyDepreciation();
        Assert.Equal(100m, monthly);
    }

    // ─── PostDepreciation Domain Method ──────────────────────────────────────

    [Fact]
    public void PostDepreciation_ShouldUpdateAccumulatedAndReturnEntry()
    {
        var asset = new FixedAsset
        {
            PurchaseCost = 120000m,
            SalvageValue = 10000m,
            AccumulatedDepreciation = 0m,
            Status = AssetStatus.Active
        };
        var entry = asset.PostDepreciation(2000m, 2026, 4, "admin");
        Assert.Equal(2000m, asset.AccumulatedDepreciation);
        Assert.Equal(118000m, asset.NetBookValue);
        Assert.Equal(2000m, entry.DepreciationAmount);
        Assert.Equal(2026, entry.Year);
        Assert.Equal(4, entry.Month);
    }

    [Fact]
    public void PostDepreciation_ShouldCapAtRemainingAboveSalvage()
    {
        // NBV=10500, Salvage=10000, Remaining=500 → post 2000 → should cap at 500
        var asset = new FixedAsset
        {
            PurchaseCost = 50000m,
            SalvageValue = 10000m,
            AccumulatedDepreciation = 39500m,  // NBV = 10500
            Status = AssetStatus.Active
        };
        var entry = asset.PostDepreciation(2000m, 2026, 5, "admin");
        Assert.Equal(500m, entry.DepreciationAmount);
        Assert.Equal(40000m, asset.AccumulatedDepreciation);
        Assert.Equal(10000m, asset.NetBookValue);
    }

    [Fact]
    public void PostDepreciation_OnDisposedAsset_ShouldThrow()
    {
        var asset = new FixedAsset
        {
            PurchaseCost = 50000m,
            SalvageValue = 5000m,
            AccumulatedDepreciation = 0m,
            Status = AssetStatus.Disposed
        };
        Assert.Throws<InvalidOperationException>(() => asset.PostDepreciation(1000m, 2026, 4, "admin"));
    }

    // ─── Fully Depreciated Flag ───────────────────────────────────────────────

    [Fact]
    public void FixedAsset_IsFullyDepreciated_WhenNbvAtSalvage_ShouldBeTrue()
    {
        var asset = new FixedAsset
        {
            PurchaseCost = 50000m,
            SalvageValue = 5000m,
            AccumulatedDepreciation = 45000m   // NBV = 5000 = Salvage
        };
        Assert.True(asset.IsFullyDepreciated);
    }

    [Fact]
    public void FixedAsset_IsFullyDepreciated_WhenNbvAboveSalvage_ShouldBeFalse()
    {
        var asset = new FixedAsset
        {
            PurchaseCost = 50000m,
            SalvageValue = 5000m,
            AccumulatedDepreciation = 30000m   // NBV = 20000 > Salvage
        };
        Assert.False(asset.IsFullyDepreciated);
    }

    // ─── Asset Disposal ───────────────────────────────────────────────────────

    [Fact]
    public void AssetDisposal_GainOnDisposal_WhenSaleProceedsHigher_ShouldBePositive()
    {
        var disposal = new AssetDisposal
        {
            NetBookValueAtDisposal = 50000m,
            SaleProceeds = 65000m
        };
        Assert.Equal(15000m, disposal.GainOrLossOnDisposal);
    }

    [Fact]
    public void AssetDisposal_LossOnDisposal_WhenSaleProceedsLower_ShouldBeNegative()
    {
        var disposal = new AssetDisposal
        {
            NetBookValueAtDisposal = 80000m,
            SaleProceeds = 45000m
        };
        Assert.Equal(-35000m, disposal.GainOrLossOnDisposal);
    }

    [Fact]
    public void AssetDisposal_Approve_ShouldTransitionState()
    {
        var disposal = new AssetDisposal
        {
            DisposalNumber = "DSP-2026-001",
            Status = DisposalStatus.Pending
        };
        disposal.Approve("manager@company.com");
        Assert.Equal(DisposalStatus.Approved, disposal.Status);
        Assert.Equal("manager@company.com", disposal.ApprovedBy);
        Assert.NotNull(disposal.ApprovedAt);
    }

    [Fact]
    public void AssetDisposal_ApproveTwice_ShouldThrow()
    {
        var disposal = new AssetDisposal
        {
            DisposalNumber = "DSP-2026-001",
            Status = DisposalStatus.Approved
        };
        Assert.Throws<InvalidOperationException>(() => disposal.Approve("admin"));
    }

    [Fact]
    public void AssetDisposal_CompleteWithoutApproval_ShouldThrow()
    {
        var disposal = new AssetDisposal
        {
            DisposalNumber = "DSP-2026-001",
            Status = DisposalStatus.Pending
        };
        Assert.Throws<InvalidOperationException>(() => disposal.Complete());
    }

    // ─── Maintenance ──────────────────────────────────────────────────────────

    [Fact]
    public void Maintenance_Complete_ShouldSetStatusAndCost()
    {
        var schedule = new AssetMaintenanceSchedule
        {
            MaintenanceNumber = "MNT-2026-0001",
            Status = MaintenanceStatus.Scheduled
        };
        schedule.Complete(8500m, "Replaced gear assembly", DateTime.Today.AddMonths(6));
        Assert.Equal(MaintenanceStatus.Completed, schedule.Status);
        Assert.Equal(8500m, schedule.ActualCost);
        Assert.NotNull(schedule.CompletedDate);
    }

    [Fact]
    public void Maintenance_CompleteTwice_ShouldThrow()
    {
        var schedule = new AssetMaintenanceSchedule
        {
            MaintenanceNumber = "MNT-2026-0001",
            Status = MaintenanceStatus.Completed
        };
        Assert.Throws<InvalidOperationException>(() => schedule.Complete(5000m, "repeat", null));
    }

    // ─── Insurance ────────────────────────────────────────────────────────────

    [Fact]
    public void InsurancePolicy_DaysToExpiry_ShouldBeCorrect()
    {
        var policy = new AssetInsurancePolicy
        {
            PolicyEndDate = DateTime.Today.AddDays(15)
        };
        Assert.Equal(15, policy.DaysToExpiry);
    }

    [Fact]
    public void InsurancePolicy_IsExpired_ShouldReturnTrueForPastDate()
    {
        var policy = new AssetInsurancePolicy
        {
            PolicyEndDate = DateTime.Today.AddDays(-1)
        };
        Assert.True(policy.IsExpiredAsOf(DateTime.Today));
    }

    [Fact]
    public void InsurancePolicy_IsExpired_ShouldReturnFalseForFutureDate()
    {
        var policy = new AssetInsurancePolicy
        {
            PolicyEndDate = DateTime.Today.AddDays(30)
        };
        Assert.False(policy.IsExpiredAsOf(DateTime.Today));
    }

    // ─── TotalCost Computed Property ──────────────────────────────────────────

    [Fact]
    public void FixedAsset_TotalCost_ShouldSumPurchaseAndAdditionalCost()
    {
        var asset = new FixedAsset
        {
            PurchaseCost = 100000m,
            AdditionalCost = 15000m
        };
        Assert.Equal(115000m, asset.TotalCost);
    }

    [Fact]
    public void FixedAsset_TotalCost_WithNullAdditionalCost_ShouldEqualPurchaseCost()
    {
        var asset = new FixedAsset { PurchaseCost = 80000m, AdditionalCost = null };
        Assert.Equal(80000m, asset.TotalCost);
    }
}
