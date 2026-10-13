using BusinessManagement.Modules.MasterData.Entities;
using BusinessManagement.Modules.MasterData.Persistence;
using BusinessManagement.Modules.Payment.DTOs;
using BusinessManagement.Modules.Payment.Entities;
using BusinessManagement.Modules.Payment.Persistence;
using BusinessManagement.Modules.Sales.Persistence;
using BusinessManagement.Platform.Tenancy.Persistence;
using BusinessManagement.SharedKernel.Application;
using Microsoft.EntityFrameworkCore;

namespace BusinessManagement.Modules.Payment.Services;

public class CustomerReceiptService : ICustomerReceiptService
{
    private readonly PaymentDbContext _db;
    private readonly SalesDbContext _salesDb;
    private readonly MasterDataDbContext _masterDataDb;
    private readonly TenancyDbContext _tenancyDb;
    private readonly ITenantContext _tenantContext;
    private readonly ICurrentUserContext _currentUserContext;

    public CustomerReceiptService(
        PaymentDbContext db,
        SalesDbContext salesDb,
        MasterDataDbContext masterDataDb,
        TenancyDbContext tenancyDb,
        ITenantContext tenantContext,
        ICurrentUserContext currentUserContext)
    {
        _db = db;
        _salesDb = salesDb;
        _masterDataDb = masterDataDb;
        _tenancyDb = tenancyDb;
        _tenantContext = tenantContext;
        _currentUserContext = currentUserContext;
    }

    public async Task<CustomerReceiptDto> CreateCustomerReceiptAsync(CreateCustomerReceiptDto dto, CancellationToken ct = default)
    {
        var tenantId = _tenantContext.TenantId;
        if (tenantId == Guid.Empty)
            throw new InvalidOperationException("Tenant context is required.");

        var branchExists = await _tenancyDb.Branches.AnyAsync(b => b.Id == dto.BranchId, ct);
        if (!branchExists)
            throw new ArgumentException($"Branch with ID {dto.BranchId} does not exist.", nameof(dto.BranchId));

        var customer = await _masterDataDb.Parties.FirstOrDefaultAsync(p => p.Id == dto.CustomerId, ct);
        if (customer == null || (customer.PartyType != PartyType.Customer && customer.PartyType != PartyType.Both))
            throw new ArgumentException($"Customer with ID {dto.CustomerId} does not exist or is not a customer.", nameof(dto.CustomerId));

        var receiptNumber = await GenerateReceiptNumberAsync(ct);

        var receipt = new CustomerReceipt(
            id: Guid.NewGuid(),
            tenantId: tenantId,
            branchId: dto.BranchId,
            customerId: dto.CustomerId,
            receiptNumber: receiptNumber,
            receiptDate: dto.ReceiptDate,
            amount: dto.Amount,
            paymentMethod: dto.PaymentMethod,
            currency: dto.Currency,
            referenceNumber: dto.ReferenceNumber,
            notes: dto.Notes
        );

        if (dto.Allocations != null && dto.Allocations.Count > 0)
        {
            var invoiceIds = dto.Allocations.Select(a => a.SalesInvoiceId).Distinct().ToList();
            var invoices = await _salesDb.SalesInvoices
                .Where(i => invoiceIds.Contains(i.Id) && i.CustomerId == dto.CustomerId)
                .ToDictionaryAsync(i => i.Id, ct);

            foreach (var allocDto in dto.Allocations)
            {
                if (!invoices.TryGetValue(allocDto.SalesInvoiceId, out var invoice))
                    throw new ArgumentException($"Sales invoice {allocDto.SalesInvoiceId} not found or does not belong to customer {dto.CustomerId}.");

                if (allocDto.AllocatedAmount > invoice.OutstandingBalance)
                {
                    throw new InvalidOperationException(
                        $"Allocated amount {allocDto.AllocatedAmount:F2} exceeds outstanding balance {invoice.OutstandingBalance:F2} on invoice {invoice.InvoiceNumber}.");
                }

                // Apply payment to invoice
                invoice.RecordPayment(allocDto.AllocatedAmount);

                // Add allocation to receipt
                receipt.AddAllocation(allocDto.SalesInvoiceId, allocDto.AllocatedAmount);
            }
        }

        _db.CustomerReceipts.Add(receipt);
        await _db.SaveChangesAsync(ct);
        await _salesDb.SaveChangesAsync(ct);

        return await GetReceiptByIdAsync(receipt.Id, ct);
    }

    public async Task<CustomerReceiptDto> ReverseReceiptAsync(Guid id, string reason, CancellationToken ct = default)
    {
        var receipt = await _db.CustomerReceipts
            .Include(r => r.Allocations)
            .FirstOrDefaultAsync(r => r.Id == id, ct)
            ?? throw new KeyNotFoundException($"Customer receipt {id} not found.");

        if (receipt.IsReversed)
            throw new InvalidOperationException("Customer receipt is already reversed.");

        // Unwind invoice payments
        if (receipt.Allocations.Count > 0)
        {
            var invoiceIds = receipt.Allocations.Select(a => a.SalesInvoiceId).Distinct().ToList();
            var invoices = await _salesDb.SalesInvoices
                .Where(i => invoiceIds.Contains(i.Id))
                .ToDictionaryAsync(i => i.Id, ct);

            foreach (var alloc in receipt.Allocations)
            {
                if (invoices.TryGetValue(alloc.SalesInvoiceId, out var invoice))
                {
                    invoice.ReversePayment(alloc.AllocatedAmount);
                }
            }
        }

        receipt.Reverse(reason, _currentUserContext.UserId?.ToString() ?? "SYSTEM");

        await _db.SaveChangesAsync(ct);
        await _salesDb.SaveChangesAsync(ct);

        return await GetReceiptByIdAsync(receipt.Id, ct);
    }

    public async Task<CustomerReceiptDto> GetReceiptByIdAsync(Guid id, CancellationToken ct = default)
    {
        var receipt = await _db.CustomerReceipts
            .Include(r => r.Allocations)
            .AsNoTracking()
            .FirstOrDefaultAsync(r => r.Id == id, ct)
            ?? throw new KeyNotFoundException($"Customer receipt {id} not found.");

        var branch = await _tenancyDb.Branches.AsNoTracking().FirstOrDefaultAsync(b => b.Id == receipt.BranchId, ct);
        var customer = await _masterDataDb.Parties.AsNoTracking().FirstOrDefaultAsync(p => p.Id == receipt.CustomerId, ct);

        var invoiceIds = receipt.Allocations.Select(a => a.SalesInvoiceId).Distinct().ToList();
        var invoiceNumbers = await _salesDb.SalesInvoices.AsNoTracking()
            .Where(i => invoiceIds.Contains(i.Id))
            .ToDictionaryAsync(i => i.Id, i => i.InvoiceNumber, ct);

        var allocDtos = receipt.Allocations.Select(a =>
        {
            invoiceNumbers.TryGetValue(a.SalesInvoiceId, out var invNumber);
            return new CustomerReceiptAllocationDto(
                Id: a.Id,
                SalesInvoiceId: a.SalesInvoiceId,
                InvoiceNumber: invNumber,
                AllocatedAmount: a.AllocatedAmount
            );
        }).ToList();

        return new CustomerReceiptDto(
            Id: receipt.Id,
            BranchId: receipt.BranchId,
            BranchName: branch?.Name,
            CustomerId: receipt.CustomerId,
            CustomerName: customer?.Name,
            ReceiptNumber: receipt.ReceiptNumber,
            ReceiptDate: receipt.ReceiptDate,
            Amount: receipt.Amount,
            AllocatedAmount: receipt.AllocatedAmount,
            UnallocatedAmount: receipt.UnallocatedAmount,
            Currency: receipt.Currency,
            PaymentMethod: receipt.PaymentMethod,
            PaymentMethodName: receipt.PaymentMethod.ToString(),
            ReferenceNumber: receipt.ReferenceNumber,
            Notes: receipt.Notes,
            IsReversed: receipt.IsReversed,
            ReversalReason: receipt.ReversalReason,
            ReversedAt: receipt.ReversedAt,
            ReversedBy: receipt.ReversedBy,
            CreatedAt: receipt.CreatedAt,
            CreatedBy: receipt.CreatedBy,
            Allocations: allocDtos
        );
    }

    public async Task<List<CustomerReceiptDto>> GetReceiptsAsync(Guid? customerId = null, CancellationToken ct = default)
    {
        var query = _db.CustomerReceipts
            .Include(r => r.Allocations)
            .AsNoTracking()
            .AsQueryable();

        if (customerId.HasValue && customerId.Value != Guid.Empty)
            query = query.Where(r => r.CustomerId == customerId.Value);

        var receipts = await query.OrderByDescending(r => r.CreatedAt).ToListAsync(ct);
        if (receipts.Count == 0) return [];

        var branchIds = receipts.Select(r => r.BranchId).Distinct().ToList();
        var customerIds = receipts.Select(r => r.CustomerId).Distinct().ToList();
        var allInvoiceIds = receipts.SelectMany(r => r.Allocations.Select(a => a.SalesInvoiceId)).Distinct().ToList();

        var branches = await _tenancyDb.Branches.AsNoTracking().Where(b => branchIds.Contains(b.Id)).ToDictionaryAsync(b => b.Id, ct);
        var customers = await _masterDataDb.Parties.AsNoTracking().Where(p => customerIds.Contains(p.Id)).ToDictionaryAsync(p => p.Id, ct);
        var invoiceNumbers = await _salesDb.SalesInvoices.AsNoTracking()
            .Where(i => allInvoiceIds.Contains(i.Id))
            .ToDictionaryAsync(i => i.Id, i => i.InvoiceNumber, ct);

        return receipts.Select(receipt =>
        {
            branches.TryGetValue(receipt.BranchId, out var branch);
            customers.TryGetValue(receipt.CustomerId, out var customer);

            var allocDtos = receipt.Allocations.Select(a =>
            {
                invoiceNumbers.TryGetValue(a.SalesInvoiceId, out var invNumber);
                return new CustomerReceiptAllocationDto(
                    Id: a.Id,
                    SalesInvoiceId: a.SalesInvoiceId,
                    InvoiceNumber: invNumber,
                    AllocatedAmount: a.AllocatedAmount
                );
            }).ToList();

            return new CustomerReceiptDto(
                Id: receipt.Id,
                BranchId: receipt.BranchId,
                BranchName: branch?.Name,
                CustomerId: receipt.CustomerId,
                CustomerName: customer?.Name,
                ReceiptNumber: receipt.ReceiptNumber,
                ReceiptDate: receipt.ReceiptDate,
                Amount: receipt.Amount,
                AllocatedAmount: receipt.AllocatedAmount,
                UnallocatedAmount: receipt.UnallocatedAmount,
                Currency: receipt.Currency,
                PaymentMethod: receipt.PaymentMethod,
                PaymentMethodName: receipt.PaymentMethod.ToString(),
                ReferenceNumber: receipt.ReferenceNumber,
                Notes: receipt.Notes,
                IsReversed: receipt.IsReversed,
                ReversalReason: receipt.ReversalReason,
                ReversedAt: receipt.ReversedAt,
                ReversedBy: receipt.ReversedBy,
                CreatedAt: receipt.CreatedAt,
                CreatedBy: receipt.CreatedBy,
                Allocations: allocDtos
            );
        }).ToList();
    }

    private async Task<string> GenerateReceiptNumberAsync(CancellationToken ct)
    {
        var count = await _db.CustomerReceipts.CountAsync(ct);
        return $"CR-{DateTime.UtcNow:yyyyMM}-{count + 1:D4}";
    }
}
