using BusinessManagement.Modules.Inventory.Entities;
using BusinessManagement.Modules.Inventory.Persistence;
using BusinessManagement.Modules.MasterData.Persistence;
using BusinessManagement.Modules.Retail.DTOs;
using BusinessManagement.Modules.Retail.Entities;
using BusinessManagement.Modules.Retail.Persistence;
using BusinessManagement.SharedKernel.Application;
using Microsoft.EntityFrameworkCore;

namespace BusinessManagement.Modules.Retail.Services;

public class PosTransactionService : IPosTransactionService
{
    private readonly RetailDbContext _retailDb;
    private readonly MasterDataDbContext _masterDataDb;
    private readonly InventoryDbContext _inventoryDb;
    private readonly ITenantContext _tenantContext;
    private readonly ICurrentUserContext _currentUserContext;

    public PosTransactionService(
        RetailDbContext retailDb,
        MasterDataDbContext masterDataDb,
        InventoryDbContext inventoryDb,
        ITenantContext tenantContext,
        ICurrentUserContext currentUserContext)
    {
        _retailDb = retailDb;
        _masterDataDb = masterDataDb;
        _inventoryDb = inventoryDb;
        _tenantContext = tenantContext;
        _currentUserContext = currentUserContext;
    }

    public async Task<PosTransactionDto> CheckoutAsync(CheckoutRequest request, CancellationToken cancellationToken = default)
    {
        if (request.Items == null || !request.Items.Any())
            throw new ArgumentException("Cart must contain at least one item.", nameof(request.Items));

        if (request.Payments == null || !request.Payments.Any())
            throw new ArgumentException("At least one payment tender must be provided.", nameof(request.Payments));

        var shift = await _retailDb.PosShifts
            .Include(s => s.Register)
            .FirstOrDefaultAsync(s => s.Id == request.ShiftId, cancellationToken);

        if (shift == null)
            throw new KeyNotFoundException($"Shift {request.ShiftId} not found.");

        if (shift.Status != ShiftStatus.Open)
            throw new InvalidOperationException("Cannot checkout on a closed shift.");

        var register = shift.Register ?? await _retailDb.PosRegisters
            .FirstOrDefaultAsync(r => r.Id == shift.RegisterId, cancellationToken);

        if (register == null)
            throw new InvalidOperationException("POS Register not found for current shift.");

        var warehouseId = register.DefaultWarehouseId;
        var receiptNumber = $"POS-{DateTime.UtcNow:yyyyMMdd}-{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}";

        var transaction = new PosTransaction(
            Guid.NewGuid(),
            _tenantContext.TenantId,
            register.BranchId,
            register.Id,
            shift.Id,
            receiptNumber,
            request.CustomerId,
            request.CustomerName,
            request.CustomerPhone,
            request.Notes);

        var productIds = request.Items.Select(i => i.ProductId).Distinct().ToList();
        var products = await _masterDataDb.Products
            .Where(p => productIds.Contains(p.Id))
            .ToDictionaryAsync(p => p.Id, cancellationToken);

        foreach (var itemReq in request.Items)
        {
            if (!products.TryGetValue(itemReq.ProductId, out var product))
                throw new KeyNotFoundException($"Product {itemReq.ProductId} not found in master catalog.");

            var unitPrice = itemReq.UnitPrice.HasValue && itemReq.UnitPrice.Value > 0
                ? itemReq.UnitPrice.Value
                : product.SellingPrice;

            var discount = itemReq.DiscountAmount ?? 0m;
            var lineSubTotal = unitPrice * itemReq.Quantity;
            var taxable = Math.Max(0m, lineSubTotal - discount);
            var taxAmount = Math.Round(taxable * (product.GstRatePercent / 100m), 2);

            transaction.AddItem(
                product.Id,
                product.Code,
                product.Name,
                product.Code,
                product.BaseUnitCode,
                unitPrice,
                itemReq.Quantity,
                discount,
                product.GstRatePercent,
                taxAmount);
        }

        // Apply Promotion if any
        decimal promoDiscount = 0m;
        if (!string.IsNullOrWhiteSpace(request.PromoCode))
        {
            var now = DateTime.UtcNow;
            var promo = await _retailDb.PosPromotions
                .FirstOrDefaultAsync(p => p.PromoCode == request.PromoCode.Trim().ToUpperInvariant() && p.IsActive, cancellationToken);

            if (promo != null && promo.IsValidAt(now, transaction.Items.Sum(i => i.LineSubTotal)))
            {
                promoDiscount = promo.CalculateDiscount(transaction.Items.Sum(i => i.LineSubTotal));
            }
        }

        transaction.RecalculateTotals(promoDiscount);

        // Loyalty Points Handling
        CustomerLoyalty? customerLoyalty = null;
        if (request.CustomerId.HasValue || !string.IsNullOrWhiteSpace(request.CustomerPhone))
        {
            customerLoyalty = await _retailDb.CustomerLoyalties
                .FirstOrDefaultAsync(l => (request.CustomerId.HasValue && l.CustomerId == request.CustomerId.Value) ||
                                          (!string.IsNullOrWhiteSpace(request.CustomerPhone) && l.PhoneNumber == request.CustomerPhone.Trim()),
                                          cancellationToken);
        }

        var loyaltyPayment = request.Payments.FirstOrDefault(p => p.PaymentMethod == PosPaymentMethod.LoyaltyPoints);
        if (loyaltyPayment != null && loyaltyPayment.Amount > 0)
        {
            if (customerLoyalty == null)
                throw new InvalidOperationException("Customer loyalty profile not found for points redemption.");

            customerLoyalty.RedeemPoints(loyaltyPayment.Amount);
        }

        // Validate Split Payments match Grand Total
        var totalTendered = request.Payments.Sum(p => p.Amount);
        if (Math.Abs(totalTendered - transaction.GrandTotal) > 0.05m)
        {
            throw new InvalidOperationException($"Total payments tendered ({totalTendered:F2}) must cover Grand Total ({transaction.GrandTotal:F2}).");
        }

        foreach (var paymentReq in request.Payments)
        {
            transaction.AddPayment(paymentReq.PaymentMethod, paymentReq.Amount, paymentReq.ReferenceNumber);
            shift.RecordPayment(paymentReq.PaymentMethod, paymentReq.Amount);
        }

        shift.IncrementTransactionCount();

        // Loyalty points earning on cash/card/upi spend
        if (customerLoyalty != null)
        {
            var eligibleSpend = request.Payments
                .Where(p => p.PaymentMethod != PosPaymentMethod.LoyaltyPoints)
                .Sum(p => p.Amount);

            customerLoyalty.EarnPoints(eligibleSpend);
        }

        // Deduct inventory stock via immutable StockMovement
        foreach (var item in transaction.Items)
        {
            var product = products[item.ProductId];
            var movement = new StockMovement(
                Guid.NewGuid(),
                _tenantContext.TenantId,
                warehouseId,
                item.ProductId,
                MovementType.SalesIssue,
                -item.Quantity,
                item.UnitCode,
                "POSTransaction",
                transaction.Id,
                receiptNumber,
                DateTime.UtcNow,
                product.PurchasePrice,
                notes: $"POS Sale Counter {register.RegisterCode}");

            _inventoryDb.StockMovements.Add(movement);
        }

        _retailDb.PosTransactions.Add(transaction);

        await _retailDb.SaveChangesAsync(cancellationToken);
        await _inventoryDb.SaveChangesAsync(cancellationToken);

        return MapToDto(transaction, register.RegisterCode, shift.CashierName);
    }

    public async Task<PosTransactionDto?> GetTransactionByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var transaction = await _retailDb.PosTransactions
            .Include(t => t.Register)
            .Include(t => t.Shift)
            .Include(t => t.Items)
            .Include(t => t.Payments)
            .FirstOrDefaultAsync(t => t.Id == id, cancellationToken);

        if (transaction == null) return null;

        return MapToDto(
            transaction,
            transaction.Register?.RegisterCode ?? "N/A",
            transaction.Shift?.CashierName ?? "Cashier");
    }

    public async Task<PosTransactionDto?> GetTransactionByReceiptAsync(string receiptNumber, CancellationToken cancellationToken = default)
    {
        var cleanReceipt = receiptNumber.Trim().ToUpperInvariant();
        var transaction = await _retailDb.PosTransactions
            .Include(t => t.Register)
            .Include(t => t.Shift)
            .Include(t => t.Items)
            .Include(t => t.Payments)
            .FirstOrDefaultAsync(t => t.ReceiptNumber == cleanReceipt, cancellationToken);

        if (transaction == null) return null;

        return MapToDto(
            transaction,
            transaction.Register?.RegisterCode ?? "N/A",
            transaction.Shift?.CashierName ?? "Cashier");
    }

    public async Task<List<PosTransactionDto>> GetShiftTransactionsAsync(Guid shiftId, CancellationToken cancellationToken = default)
    {
        var transactions = await _retailDb.PosTransactions
            .Include(t => t.Register)
            .Include(t => t.Shift)
            .Include(t => t.Items)
            .Include(t => t.Payments)
            .Where(t => t.ShiftId == shiftId)
            .OrderByDescending(t => t.TransactionDate)
            .ToListAsync(cancellationToken);

        return transactions.Select(t => MapToDto(
            t,
            t.Register?.RegisterCode ?? "N/A",
            t.Shift?.CashierName ?? "Cashier"
        )).ToList();
    }

    public async Task<PosTransactionDto> VoidTransactionAsync(Guid transactionId, VoidTransactionRequest request, CancellationToken cancellationToken = default)
    {
        var transaction = await _retailDb.PosTransactions
            .Include(t => t.Register)
            .Include(t => t.Shift)
            .Include(t => t.Items)
            .Include(t => t.Payments)
            .FirstOrDefaultAsync(t => t.Id == transactionId, cancellationToken);

        if (transaction == null)
            throw new KeyNotFoundException($"Transaction {transactionId} not found.");

        if (transaction.Status == PosTransactionStatus.Voided)
            throw new InvalidOperationException("Transaction is already voided.");

        transaction.Void(request.Reason);

        var register = transaction.Register ?? await _retailDb.PosRegisters.FindAsync(transaction.RegisterId);
        var warehouseId = register?.DefaultWarehouseId ?? Guid.Empty;

        // Restock inventory via Return StockMovement
        if (warehouseId != Guid.Empty)
        {
            var productIds = transaction.Items.Select(i => i.ProductId).Distinct().ToList();
            var products = await _masterDataDb.Products
                .Where(p => productIds.Contains(p.Id))
                .ToDictionaryAsync(p => p.Id, cancellationToken);

            foreach (var item in transaction.Items)
            {
                var purchasePrice = products.TryGetValue(item.ProductId, out var prod) ? prod.PurchasePrice : 0m;
                var returnMovement = new StockMovement(
                    Guid.NewGuid(),
                    _tenantContext.TenantId,
                    warehouseId,
                    item.ProductId,
                    MovementType.Return,
                    item.Quantity, // Positive for return influx
                    item.UnitCode,
                    "POSVoid",
                    transaction.Id,
                    transaction.ReceiptNumber,
                    DateTime.UtcNow,
                    purchasePrice,
                    notes: $"Void Return: {request.Reason}");

                _inventoryDb.StockMovements.Add(returnMovement);
            }
        }

        // Adjust shift expected cash if cash was tendered
        var cashPayment = transaction.Payments.FirstOrDefault(p => p.PaymentMethod == PosPaymentMethod.Cash);
        if (cashPayment != null && transaction.Shift != null && transaction.Shift.Status == ShiftStatus.Open)
        {
            transaction.Shift.RecordCashAdjustment(-cashPayment.Amount, $"Void {transaction.ReceiptNumber}");
        }

        await _retailDb.SaveChangesAsync(cancellationToken);
        await _inventoryDb.SaveChangesAsync(cancellationToken);

        return MapToDto(
            transaction,
            transaction.Register?.RegisterCode ?? "N/A",
            transaction.Shift?.CashierName ?? "Cashier");
    }

    private static PosTransactionDto MapToDto(PosTransaction t, string registerCode, string cashierName)
    {
        return new PosTransactionDto(
            t.Id,
            t.ReceiptNumber,
            t.ShiftId,
            registerCode,
            cashierName,
            t.CustomerId,
            t.CustomerName,
            t.CustomerPhone,
            t.SubTotal,
            t.DiscountAmount,
            t.TaxAmount,
            t.GrandTotal,
            t.RoundedAdjustment,
            t.Status,
            t.TransactionDate,
            t.Notes,
            t.Items.Select(i => new PosTransactionItemDto(
                i.Id,
                i.ProductId,
                i.ProductCode,
                i.ProductName,
                i.Barcode,
                i.UnitCode,
                i.UnitPrice,
                i.Quantity,
                i.DiscountAmount,
                i.TaxRate,
                i.TaxAmount,
                i.TotalPrice
            )).ToList(),
            t.Payments.Select(p => new PosPaymentDto(
                p.Id,
                p.PaymentMethod,
                p.Amount,
                p.ReferenceNumber,
                p.PaymentDate
            )).ToList()
        );
    }
}
