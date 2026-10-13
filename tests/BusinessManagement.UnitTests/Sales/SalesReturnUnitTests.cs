using BusinessManagement.Modules.Sales.Entities;
using FluentAssertions;
using Xunit;

namespace BusinessManagement.UnitTests.Sales;

public class SalesReturnUnitTests
{
    private readonly Guid _tenantId = Guid.NewGuid();
    private readonly Guid _branchId = Guid.NewGuid();
    private readonly Guid _warehouseId = Guid.NewGuid();
    private readonly Guid _customerId = Guid.NewGuid();

    [Fact]
    public void SalesReturn_AddItem_CalculatesCreditAmountCorrectly()
    {
        var salesReturn = new SalesReturn(
            id: Guid.NewGuid(),
            tenantId: _tenantId,
            branchId: _branchId,
            warehouseId: _warehouseId,
            customerId: _customerId,
            returnNumber: "SR-202610-0001",
            returnDate: DateTime.UtcNow,
            reason: "Damaged packaging in transit"
        );

        // 100 KG @ 150/KG = 15,000 subtotal + 18% tax (2,700) = 17,700 total credit note
        salesReturn.AddItem(
            productId: Guid.NewGuid(),
            returnQty: 100m,
            unitCode: "KG",
            unitPrice: 150m,
            taxPercent: 18m,
            secondaryQty: 4m,
            secondaryUnitCode: "BAG"
        );

        salesReturn.SubTotal.Should().Be(15000m);
        salesReturn.TotalTaxAmount.Should().Be(2700m);
        salesReturn.TotalCreditAmount.Should().Be(17700m);
        salesReturn.Status.Should().Be(SalesReturnStatus.Draft);
    }

    [Fact]
    public void SalesReturn_Complete_TransitionsStatus()
    {
        var salesReturn = new SalesReturn(
            id: Guid.NewGuid(),
            tenantId: _tenantId,
            branchId: _branchId,
            warehouseId: _warehouseId,
            customerId: _customerId,
            returnNumber: "SR-202610-0002",
            returnDate: DateTime.UtcNow,
            reason: "Wrong grade delivered"
        );

        salesReturn.AddItem(Guid.NewGuid(), 50m, "KG", 120m);
        salesReturn.Complete();

        salesReturn.Status.Should().Be(SalesReturnStatus.Completed);
    }
}
