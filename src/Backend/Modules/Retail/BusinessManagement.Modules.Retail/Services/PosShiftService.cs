using BusinessManagement.Modules.Retail.DTOs;
using BusinessManagement.Modules.Retail.Entities;
using BusinessManagement.Modules.Retail.Persistence;
using BusinessManagement.SharedKernel.Application;
using Microsoft.EntityFrameworkCore;

namespace BusinessManagement.Modules.Retail.Services;

public class PosShiftService : IPosShiftService
{
    private readonly RetailDbContext _dbContext;
    private readonly ITenantContext _tenantContext;
    private readonly ICurrentUserContext _currentUserContext;

    public PosShiftService(
        RetailDbContext dbContext,
        ITenantContext tenantContext,
        ICurrentUserContext currentUserContext)
    {
        _dbContext = dbContext;
        _tenantContext = tenantContext;
        _currentUserContext = currentUserContext;
    }

    public async Task<PosShiftDto> OpenShiftAsync(OpenShiftRequest request, CancellationToken cancellationToken = default)
    {
        var register = await _dbContext.PosRegisters
            .FirstOrDefaultAsync(r => r.Id == request.RegisterId && r.IsActive, cancellationToken);

        if (register == null)
            throw new InvalidOperationException($"POS Register {request.RegisterId} not found or inactive.");

        var existingOpenShift = await _dbContext.PosShifts
            .FirstOrDefaultAsync(s => s.RegisterId == request.RegisterId && s.Status == ShiftStatus.Open, cancellationToken);

        if (existingOpenShift != null)
            throw new InvalidOperationException($"Register '{register.RegisterCode}' already has an active open shift.");

        var cashierId = _currentUserContext.UserId.HasValue
            ? _currentUserContext.UserId.Value.ToString()
            : Guid.NewGuid().ToString();

        var cashierName = string.IsNullOrWhiteSpace(_currentUserContext.FullName)
            ? "Cashier"
            : _currentUserContext.FullName;

        var shift = new PosShift(
            Guid.NewGuid(),
            _tenantContext.TenantId,
            request.RegisterId,
            cashierId,
            cashierName,
            request.OpeningCash,
            request.Notes);

        _dbContext.PosShifts.Add(shift);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return MapToDto(shift, register.RegisterCode);
    }

    public async Task<PosShiftDto> CloseShiftAsync(CloseShiftRequest request, CancellationToken cancellationToken = default)
    {
        var shift = await _dbContext.PosShifts
            .Include(s => s.Register)
            .FirstOrDefaultAsync(s => s.Id == request.ShiftId, cancellationToken);

        if (shift == null)
            throw new KeyNotFoundException($"Shift {request.ShiftId} not found.");

        shift.CloseShift(request.PhysicalCashCount, request.Notes);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return MapToDto(shift, shift.Register?.RegisterCode ?? "N/A");
    }

    public async Task<PosShiftDto?> GetActiveShiftForRegisterAsync(Guid registerId, CancellationToken cancellationToken = default)
    {
        var shift = await _dbContext.PosShifts
            .Include(s => s.Register)
            .FirstOrDefaultAsync(s => s.RegisterId == registerId && s.Status == ShiftStatus.Open, cancellationToken);

        return shift == null ? null : MapToDto(shift, shift.Register?.RegisterCode ?? "N/A");
    }

    public async Task<PosShiftDto?> GetActiveShiftForUserAsync(string userId, CancellationToken cancellationToken = default)
    {
        var shift = await _dbContext.PosShifts
            .Include(s => s.Register)
            .OrderByDescending(s => s.OpenedAt)
            .FirstOrDefaultAsync(s => s.CashierUserId == userId && s.Status == ShiftStatus.Open, cancellationToken);

        return shift == null ? null : MapToDto(shift, shift.Register?.RegisterCode ?? "N/A");
    }

    public async Task<PosZReportDto> GetZReportAsync(Guid shiftId, CancellationToken cancellationToken = default)
    {
        var shift = await _dbContext.PosShifts
            .Include(s => s.Register)
            .FirstOrDefaultAsync(s => s.Id == shiftId, cancellationToken);

        if (shift == null)
            throw new KeyNotFoundException($"Shift {shiftId} not found.");

        var totalTax = await _dbContext.PosTransactions
            .Where(t => t.ShiftId == shiftId && t.Status == PosTransactionStatus.Completed)
            .SumAsync(t => t.TaxAmount, cancellationToken);

        return new PosZReportDto(
            shift.Id,
            shift.Register?.RegisterCode ?? "N/A",
            shift.CashierName,
            shift.OpenedAt,
            shift.ClosedAt,
            shift.OpeningCash,
            shift.ClosingCash ?? 0m,
            shift.ExpectedClosingCash,
            shift.CashDifference,
            shift.TotalSalesAmount,
            shift.TotalCashPayments,
            shift.TotalCardPayments,
            shift.TotalUpiPayments,
            shift.TotalLoyaltyRedeemed,
            totalTax,
            shift.TotalTransactionsCount,
            shift.Notes);
    }

    public async Task<List<PosShiftDto>> GetRecentShiftsAsync(Guid? registerId = null, int limit = 20, CancellationToken cancellationToken = default)
    {
        var query = _dbContext.PosShifts
            .Include(s => s.Register)
            .AsQueryable();

        if (registerId.HasValue && registerId.Value != Guid.Empty)
        {
            query = query.Where(s => s.RegisterId == registerId.Value);
        }

        var shifts = await query
            .OrderByDescending(s => s.OpenedAt)
            .Take(limit)
            .ToListAsync(cancellationToken);

        return shifts.Select(s => MapToDto(s, s.Register?.RegisterCode ?? "N/A")).ToList();
    }

    public async Task<List<PosRegisterDto>> GetRegistersAsync(Guid? branchId = null, CancellationToken cancellationToken = default)
    {
        var query = _dbContext.PosRegisters.AsQueryable();

        if (branchId.HasValue && branchId.Value != Guid.Empty)
        {
            query = query.Where(r => r.BranchId == branchId.Value);
        }

        var registers = await query
            .OrderBy(r => r.RegisterCode)
            .ToListAsync(cancellationToken);

        return registers.Select(r => new PosRegisterDto(
            r.Id,
            r.BranchId,
            r.RegisterCode,
            r.Name,
            r.DefaultWarehouseId,
            r.IsActive
        )).ToList();
    }

    public async Task<PosRegisterDto> CreateRegisterAsync(CreatePosRegisterRequest request, CancellationToken cancellationToken = default)
    {
        var exists = await _dbContext.PosRegisters
            .AnyAsync(r => r.BranchId == request.BranchId && r.RegisterCode == request.RegisterCode.Trim().ToUpperInvariant(), cancellationToken);

        if (exists)
            throw new InvalidOperationException($"Register code '{request.RegisterCode}' already exists for this branch.");

        var register = new PosRegister(
            Guid.NewGuid(),
            _tenantContext.TenantId,
            request.BranchId,
            request.RegisterCode,
            request.Name,
            request.DefaultWarehouseId);

        _dbContext.PosRegisters.Add(register);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return new PosRegisterDto(
            register.Id,
            register.BranchId,
            register.RegisterCode,
            register.Name,
            register.DefaultWarehouseId,
            register.IsActive);
    }

    private static PosShiftDto MapToDto(PosShift shift, string registerCode)
    {
        return new PosShiftDto(
            shift.Id,
            shift.RegisterId,
            registerCode,
            shift.CashierUserId,
            shift.CashierName,
            shift.OpeningCash,
            shift.ClosingCash,
            shift.ExpectedClosingCash,
            shift.CashDifference,
            shift.TotalSalesAmount,
            shift.TotalCashPayments,
            shift.TotalCardPayments,
            shift.TotalUpiPayments,
            shift.TotalLoyaltyRedeemed,
            shift.TotalStoreCreditPayments,
            shift.TotalTransactionsCount,
            shift.OpenedAt,
            shift.ClosedAt,
            shift.Status,
            shift.Notes);
    }
}
