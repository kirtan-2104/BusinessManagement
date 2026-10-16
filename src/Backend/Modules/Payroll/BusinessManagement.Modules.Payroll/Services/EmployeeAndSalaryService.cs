using BusinessManagement.Modules.Payroll.DTOs;
using BusinessManagement.Modules.Payroll.Entities;
using BusinessManagement.Modules.Payroll.Persistence;
using BusinessManagement.SharedKernel.Application;
using BusinessManagement.Platform.Tenancy;
using Microsoft.EntityFrameworkCore;

namespace BusinessManagement.Modules.Payroll.Services;

public interface IEmployeeService
{
    Task<ApiResponse<EmployeeDto>> CreateEmployeeAsync(CreateEmployeeRequest request);
    Task<ApiResponse<EmployeeDto>> GetEmployeeAsync(Guid id);
    Task<ApiResponse<IEnumerable<EmployeeDto>>> ListEmployeesAsync(EmploymentStatus? status = null, string? department = null);
    Task<ApiResponse<EmployeeDto>> UpdateEmployeeAsync(Guid id, UpdateEmployeeRequest request);
    Task<ApiResponse<bool>> TerminateEmployeeAsync(Guid id, DateTime lastWorkingDate, string reason);
}

public class EmployeeService : IEmployeeService
{
    private readonly PayrollDbContext _db;
    private readonly ITenantContext _tenant;

    public EmployeeService(PayrollDbContext db, ITenantContext tenant)
    {
        _db = db;
        _tenant = tenant;
    }

    public async Task<ApiResponse<EmployeeDto>> CreateEmployeeAsync(CreateEmployeeRequest request)
    {
        var exists = await _db.Employees.AnyAsync(e =>
            e.TenantId == _tenant.TenantId && e.EmployeeCode == request.EmployeeCode);
        if (exists)
            return ApiResponse<EmployeeDto>.Fail($"Employee code '{request.EmployeeCode}' already exists.");

        var emp = new Employee
        {
            TenantId = _tenant.TenantId,
            EmployeeCode = request.EmployeeCode,
            FirstName = request.FirstName,
            MiddleName = request.MiddleName,
            LastName = request.LastName,
            DateOfBirth = request.DateOfBirth,
            Gender = request.Gender,
            MaritalStatus = request.MaritalStatus,
            Email = request.Email,
            Mobile = request.Mobile,
            Department = request.Department,
            Designation = request.Designation,
            Location = request.Location,
            JoiningDate = request.JoiningDate,
            EmploymentType = request.EmploymentType,
            Status = EmploymentStatus.Active,
            PanNumber = request.PanNumber,
            PfAccountNumber = request.PfAccountNumber,
            UanNumber = request.UanNumber,
            EsiNumber = request.EsiNumber,
            TdsRegime = request.TdsRegime,
            BankAccountNumber = request.BankAccountNumber,
            BankIfscCode = request.BankIfscCode,
            BankName = request.BankName,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = _tenant.CurrentUserId ?? "system"
        };

        _db.Employees.Add(emp);
        await _db.SaveChangesAsync();
        return ApiResponse<EmployeeDto>.Ok(ToDto(emp));
    }

    public async Task<ApiResponse<EmployeeDto>> GetEmployeeAsync(Guid id)
    {
        var emp = await _db.Employees.FindAsync(id);
        if (emp is null) return ApiResponse<EmployeeDto>.Fail("Employee not found.");
        return ApiResponse<EmployeeDto>.Ok(ToDto(emp));
    }

    public async Task<ApiResponse<IEnumerable<EmployeeDto>>> ListEmployeesAsync(
        EmploymentStatus? status = null, string? department = null)
    {
        var q = _db.Employees.AsQueryable();
        if (status.HasValue) q = q.Where(e => e.Status == status.Value);
        if (!string.IsNullOrEmpty(department))
            q = q.Where(e => e.Department != null && e.Department.Contains(department));
        var list = await q.OrderBy(e => e.EmployeeCode).ToListAsync();
        return ApiResponse<IEnumerable<EmployeeDto>>.Ok(list.Select(ToDto));
    }

    public async Task<ApiResponse<EmployeeDto>> UpdateEmployeeAsync(Guid id, UpdateEmployeeRequest request)
    {
        var emp = await _db.Employees.FindAsync(id);
        if (emp is null) return ApiResponse<EmployeeDto>.Fail("Employee not found.");

        if (request.Email is not null) emp.Email = request.Email;
        if (request.Mobile is not null) emp.Mobile = request.Mobile;
        if (request.Address is not null) emp.Address = request.Address;
        if (request.Department is not null) emp.Department = request.Department;
        if (request.Designation is not null) emp.Designation = request.Designation;
        if (request.Status.HasValue) emp.Status = request.Status.Value;
        if (request.BankAccountNumber is not null) emp.BankAccountNumber = request.BankAccountNumber;
        if (request.BankIfscCode is not null) emp.BankIfscCode = request.BankIfscCode;
        if (request.TdsRegime.HasValue) emp.TdsRegime = request.TdsRegime.Value;
        emp.UpdatedAt = DateTime.UtcNow;
        emp.UpdatedBy = _tenant.CurrentUserId ?? "system";

        await _db.SaveChangesAsync();
        return ApiResponse<EmployeeDto>.Ok(ToDto(emp));
    }

    public async Task<ApiResponse<bool>> TerminateEmployeeAsync(Guid id, DateTime lastWorkingDate, string reason)
    {
        var emp = await _db.Employees.FindAsync(id);
        if (emp is null) return ApiResponse<bool>.Fail("Employee not found.");
        if (emp.Status == EmploymentStatus.Terminated)
            return ApiResponse<bool>.Fail("Employee is already terminated.");

        emp.Status = EmploymentStatus.Terminated;
        emp.LastWorkingDate = lastWorkingDate;
        emp.ResignationDate = DateTime.Today;
        emp.UpdatedAt = DateTime.UtcNow;
        emp.UpdatedBy = _tenant.CurrentUserId ?? "system";
        await _db.SaveChangesAsync();
        return ApiResponse<bool>.Ok(true);
    }

    private static EmployeeDto ToDto(Employee e) => new(
        e.Id, e.EmployeeCode, e.FullName, e.Department, e.Designation,
        e.EmploymentType, e.Status, e.JoiningDate, e.ServiceMonths,
        e.Email, e.Mobile, e.PanNumber, e.TdsRegime);
}

// ─── Salary Structure Service ─────────────────────────────────────────────────

public interface ISalaryStructureService
{
    Task<ApiResponse<Guid>> CreateSalaryStructureAsync(CreateSalaryStructureRequest request);
    Task<ApiResponse<bool>> AssignSalaryStructureAsync(AssignSalaryRequest request);
}

public class SalaryStructureService : ISalaryStructureService
{
    private readonly PayrollDbContext _db;
    private readonly ITenantContext _tenant;

    public SalaryStructureService(PayrollDbContext db, ITenantContext tenant)
    {
        _db = db;
        _tenant = tenant;
    }

    public async Task<ApiResponse<Guid>> CreateSalaryStructureAsync(CreateSalaryStructureRequest request)
    {
        var structure = new SalaryStructure
        {
            TenantId = _tenant.TenantId,
            Name = request.Name,
            Description = request.Description,
            Basis = request.Basis,
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = _tenant.CurrentUserId ?? "system",
            Components = request.Components.Select((c, i) => new SalaryComponent
            {
                Name = c.Name,
                Code = c.Code,
                Type = c.Type,
                IsFixed = c.IsFixed,
                FixedAmount = c.FixedAmount,
                FormulaExpression = c.FormulaExpression,
                IsTaxable = c.IsTaxable,
                IncludeInPfWage = c.IncludeInPfWage,
                IncludeInEsiWage = c.IncludeInEsiWage,
                SortOrder = c.SortOrder
            }).ToList()
        };

        _db.SalaryStructures.Add(structure);
        await _db.SaveChangesAsync();
        return ApiResponse<Guid>.Ok(structure.Id);
    }

    public async Task<ApiResponse<bool>> AssignSalaryStructureAsync(AssignSalaryRequest request)
    {
        var emp = await _db.Employees.FindAsync(request.EmployeeId);
        if (emp is null) return ApiResponse<bool>.Fail("Employee not found.");

        var structure = await _db.SalaryStructures.FindAsync(request.SalaryStructureId);
        if (structure is null) return ApiResponse<bool>.Fail("Salary structure not found.");

        // Close any existing active assignment
        var existing = await _db.SalaryStructureAssignments
            .Where(a => a.EmployeeId == request.EmployeeId && a.EffectiveTo == null)
            .FirstOrDefaultAsync();
        if (existing is not null)
            existing.EffectiveTo = request.EffectiveFrom.AddDays(-1);

        var assignment = new SalaryStructureAssignment
        {
            TenantId = _tenant.TenantId,
            EmployeeId = request.EmployeeId,
            SalaryStructureId = request.SalaryStructureId,
            EffectiveFrom = request.EffectiveFrom,
            GrossMonthlySalary = request.GrossMonthlySalary,
            Remarks = request.Remarks,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = _tenant.CurrentUserId ?? "system"
        };

        _db.SalaryStructureAssignments.Add(assignment);
        await _db.SaveChangesAsync();
        return ApiResponse<bool>.Ok(true);
    }
}
