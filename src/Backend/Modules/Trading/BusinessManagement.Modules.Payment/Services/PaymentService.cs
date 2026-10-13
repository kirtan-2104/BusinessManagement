using BusinessManagement.Modules.MasterData.Entities;
using BusinessManagement.Modules.MasterData.Persistence;
using BusinessManagement.Modules.Payment.DTOs;
using BusinessManagement.Modules.Payment.Entities;
using BusinessManagement.Modules.Payment.Persistence;
using BusinessManagement.Modules.Purchase.Persistence;
using BusinessManagement.Platform.Tenancy.Persistence;
using BusinessManagement.SharedKernel.Application;
using Microsoft.EntityFrameworkCore;

namespace BusinessManagement.Modules.Payment.Services;

public class PaymentService : IPaymentService
{
    private readonly PaymentDbContext _db;
    private readonly PurchaseDbContext _purchaseDb;
    private readonly MasterDataDbContext _masterDataDb;
    private readonly TenancyDbContext _tenancyDb;
    private readonly ITenantContext _tenantContext;
    private readonly ICurrentUserContext _currentUserContext;

    public PaymentService(
        PaymentDbContext db,
        PurchaseDbContext purchaseDb,
        MasterDataDbContext masterDataDb,
        TenancyDbContext tenancyDb,
        ITenantContext tenantContext,
        ICurrentUserContext currentUserContext)
    {
        _db = db;
        _purchaseDb = purchaseDb;
        _masterDataDb = masterDataDb;
        _tenancyDb = tenancyDb;
        _tenantContext = tenantContext;
        _currentUserContext = currentUserContext;
    }

    public async Task<SupplierPaymentDto> CreateSupplierPaymentAsync(CreateSupplierPaymentDto dto, CancellationToken ct = default)
    {
        var tenantId = _tenantContext.TenantId;
        if (tenantId == Guid.Empty)
            throw new InvalidOperationException("Tenant context is required.");

        var branchExists = await _tenancyDb.Branches.AnyAsync(b => b.Id == dto.BranchId, ct);
        if (!branchExists)
            throw new ArgumentException($"Branch with ID {dto.BranchId} does not exist.", nameof(dto.BranchId));

        var supplier = await _masterDataDb.Parties.FirstOrDefaultAsync(p => p.Id == dto.SupplierId, ct);
        if (supplier == null || (supplier.PartyType != PartyType.Supplier && supplier.PartyType != PartyType.Both))
            throw new ArgumentException($"Supplier with ID {dto.SupplierId} does not exist or is not a supplier.", nameof(dto.SupplierId));

        var paymentNumber = await GeneratePaymentNumberAsync(ct);

        var payment = new SupplierPayment(
            id: Guid.NewGuid(),
            tenantId: tenantId,
            branchId: dto.BranchId,
            supplierId: dto.SupplierId,
            paymentNumber: paymentNumber,
            paymentDate: dto.PaymentDate,
            amount: dto.Amount,
            paymentMethod: dto.PaymentMethod,
            currency: dto.Currency,
            referenceNumber: dto.ReferenceNumber,
            notes: dto.Notes
        );

        if (dto.Allocations != null && dto.Allocations.Count > 0)
        {
            var billIds = dto.Allocations.Select(a => a.PurchaseBillId).Distinct().ToList();
            var bills = await _purchaseDb.PurchaseBills.Where(b => billIds.Contains(b.Id)).ToDictionaryAsync(b => b.Id, ct);

            foreach (var alloc in dto.Allocations)
            {
                if (!bills.TryGetValue(alloc.PurchaseBillId, out var bill))
                    throw new ArgumentException($"Purchase bill with ID {alloc.PurchaseBillId} does not exist.");

                if (bill.SupplierId != dto.SupplierId)
                    throw new InvalidOperationException($"Purchase bill {bill.BillNumber} does not belong to supplier {supplier.Name}.");

                // Update bill balance & status in Purchase module
                bill.RecordPayment(alloc.AllocatedAmount);

                // Add to payment voucher allocations
                payment.AddAllocation(alloc.PurchaseBillId, alloc.AllocatedAmount);
            }

            await _purchaseDb.SaveChangesAsync(ct);
        }

        _db.SupplierPayments.Add(payment);
        await _db.SaveChangesAsync(ct);

        return await GetPaymentByIdAsync(payment.Id, ct);
    }

    public async Task<SupplierPaymentDto> GetPaymentByIdAsync(Guid id, CancellationToken ct = default)
    {
        var payment = await _db.SupplierPayments
            .Include(p => p.Allocations)
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == id, ct)
            ?? throw new KeyNotFoundException($"Supplier payment {id} not found.");

        var branch = await _tenancyDb.Branches.AsNoTracking().FirstOrDefaultAsync(b => b.Id == payment.BranchId, ct);
        var supplier = await _masterDataDb.Parties.AsNoTracking().FirstOrDefaultAsync(p => p.Id == payment.SupplierId, ct);

        var billIds = payment.Allocations.Select(a => a.PurchaseBillId).Distinct().ToList();
        var bills = await _purchaseDb.PurchaseBills.AsNoTracking()
            .Where(b => billIds.Contains(b.Id))
            .ToDictionaryAsync(b => b.Id, ct);

        var allocDtos = payment.Allocations.Select(a =>
        {
            bills.TryGetValue(a.PurchaseBillId, out var bill);
            return new PaymentAllocationDto(
                Id: a.Id,
                PurchaseBillId: a.PurchaseBillId,
                BillNumber: bill?.BillNumber,
                SupplierInvoiceNumber: bill?.SupplierInvoiceNumber,
                AllocatedAmount: a.AllocatedAmount
            );
        }).ToList();

        return new SupplierPaymentDto(
            Id: payment.Id,
            BranchId: payment.BranchId,
            BranchName: branch?.Name,
            SupplierId: payment.SupplierId,
            SupplierName: supplier?.Name,
            PaymentNumber: payment.PaymentNumber,
            PaymentDate: payment.PaymentDate,
            Amount: payment.Amount,
            AllocatedAmount: payment.AllocatedAmount,
            UnallocatedAmount: payment.UnallocatedAmount,
            Currency: payment.Currency,
            PaymentMethod: payment.PaymentMethod,
            PaymentMethodName: payment.PaymentMethod.ToString(),
            ReferenceNumber: payment.ReferenceNumber,
            Notes: payment.Notes,
            IsReversed: payment.IsReversed,
            ReversalReason: payment.ReversalReason,
            ReversedAt: payment.ReversedAt,
            ReversedBy: payment.ReversedBy,
            CreatedAt: payment.CreatedAt,
            CreatedBy: payment.CreatedBy,
            Allocations: allocDtos
        );
    }

    public async Task<PagedResult<SupplierPaymentDto>> GetPaymentsAsync(
        Guid? supplierId,
        int page,
        int pageSize,
        CancellationToken ct = default)
    {
        var query = _db.SupplierPayments.AsNoTracking();

        if (supplierId.HasValue && supplierId.Value != Guid.Empty)
            query = query.Where(p => p.SupplierId == supplierId.Value);

        var total = await query.CountAsync(ct);
        var payments = await query
            .OrderByDescending(p => p.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Include(p => p.Allocations)
            .ToListAsync(ct);

        var branchIds = payments.Select(p => p.BranchId).Distinct().ToList();
        var supplierIds = payments.Select(p => p.SupplierId).Distinct().ToList();
        var billIds = payments.SelectMany(p => p.Allocations.Select(a => a.PurchaseBillId)).Distinct().ToList();

        var branches = await _tenancyDb.Branches.AsNoTracking().Where(b => branchIds.Contains(b.Id)).ToDictionaryAsync(b => b.Id, ct);
        var suppliers = await _masterDataDb.Parties.AsNoTracking().Where(s => supplierIds.Contains(s.Id)).ToDictionaryAsync(s => s.Id, ct);
        var bills = await _purchaseDb.PurchaseBills.AsNoTracking().Where(b => billIds.Contains(b.Id)).ToDictionaryAsync(b => b.Id, ct);

        var dtos = payments.Select(payment =>
        {
            branches.TryGetValue(payment.BranchId, out var branch);
            suppliers.TryGetValue(payment.SupplierId, out var supplier);

            var allocDtos = payment.Allocations.Select(a =>
            {
                bills.TryGetValue(a.PurchaseBillId, out var bill);
                return new PaymentAllocationDto(
                    Id: a.Id,
                    PurchaseBillId: a.PurchaseBillId,
                    BillNumber: bill?.BillNumber,
                    SupplierInvoiceNumber: bill?.SupplierInvoiceNumber,
                    AllocatedAmount: a.AllocatedAmount
                );
            }).ToList();

            return new SupplierPaymentDto(
                Id: payment.Id,
                BranchId: payment.BranchId,
                BranchName: branch?.Name,
                SupplierId: payment.SupplierId,
                SupplierName: supplier?.Name,
                PaymentNumber: payment.PaymentNumber,
                PaymentDate: payment.PaymentDate,
                Amount: payment.Amount,
                AllocatedAmount: payment.AllocatedAmount,
                UnallocatedAmount: payment.UnallocatedAmount,
                Currency: payment.Currency,
                PaymentMethod: payment.PaymentMethod,
                PaymentMethodName: payment.PaymentMethod.ToString(),
                ReferenceNumber: payment.ReferenceNumber,
                Notes: payment.Notes,
                IsReversed: payment.IsReversed,
                ReversalReason: payment.ReversalReason,
                ReversedAt: payment.ReversedAt,
                ReversedBy: payment.ReversedBy,
                CreatedAt: payment.CreatedAt,
                CreatedBy: payment.CreatedBy,
                Allocations: allocDtos
            );
        }).ToList();

        return new PagedResult<SupplierPaymentDto>(dtos, total, page, pageSize);
    }

    public async Task<SupplierPaymentDto> ReverseSupplierPaymentAsync(Guid id, string reason, CancellationToken ct = default)
    {
        var tenantId = _tenantContext.TenantId;
        if (tenantId == Guid.Empty)
            throw new InvalidOperationException("Tenant context is required.");

        var payment = await _db.SupplierPayments
            .Include(p => p.Allocations)
            .FirstOrDefaultAsync(p => p.Id == id, ct)
            ?? throw new KeyNotFoundException($"Supplier payment {id} not found.");

        if (payment.IsReversed)
            throw new InvalidOperationException($"Supplier payment {payment.PaymentNumber} is already reversed.");

        var reversedBy = _currentUserContext.UserId?.ToString() ?? "SYSTEM";

        // If payment had allocations to purchase bills, reverse them on each bill
        if (payment.Allocations.Count > 0)
        {
            var billIds = payment.Allocations.Select(a => a.PurchaseBillId).Distinct().ToList();
            var bills = await _purchaseDb.PurchaseBills.Where(b => billIds.Contains(b.Id)).ToDictionaryAsync(b => b.Id, ct);

            foreach (var alloc in payment.Allocations)
            {
                if (bills.TryGetValue(alloc.PurchaseBillId, out var bill))
                {
                    bill.ReversePayment(alloc.AllocatedAmount);
                }
            }

            await _purchaseDb.SaveChangesAsync(ct);
        }

        payment.Reverse(reason, reversedBy);
        await _db.SaveChangesAsync(ct);

        return await GetPaymentByIdAsync(payment.Id, ct);
    }

    private async Task<string> GeneratePaymentNumberAsync(CancellationToken ct)
    {
        var prefix = $"PAY-{DateTime.UtcNow:yyyyMM}-";
        var last = await _db.SupplierPayments
            .IgnoreQueryFilters()
            .Where(p => p.TenantId == _tenantContext.TenantId && p.PaymentNumber.StartsWith(prefix))
            .OrderByDescending(p => p.PaymentNumber)
            .Select(p => p.PaymentNumber)
            .FirstOrDefaultAsync(ct);

        int seq = 1;
        if (!string.IsNullOrEmpty(last) && last.Length >= prefix.Length + 4)
        {
            var seqStr = last.Substring(prefix.Length);
            if (int.TryParse(seqStr, out var parsed))
                seq = parsed + 1;
        }

        return $"{prefix}{seq:D4}";
    }
}
