using BusinessManagement.Modules.Payroll.Entities;
using BusinessManagement.SharedKernel.Application;
using BusinessManagement.SharedKernel.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace BusinessManagement.Modules.Payroll.Persistence;

public class PayrollDbContext : BaseDbContext
{
    public PayrollDbContext(
        DbContextOptions<PayrollDbContext> options,
        ITenantContext tenantContext,
        ICurrentUserContext currentUserContext,
        IDomainEventDispatcher? eventDispatcher = null)
        : base(options, tenantContext, currentUserContext, eventDispatcher)
    {
    }

    public DbSet<Employee> Employees => Set<Employee>();
    public DbSet<SalaryStructure> SalaryStructures => Set<SalaryStructure>();
    public DbSet<SalaryComponent> SalaryComponents => Set<SalaryComponent>();
    public DbSet<SalaryStructureAssignment> SalaryStructureAssignments => Set<SalaryStructureAssignment>();
    public DbSet<AttendanceRecord> AttendanceRecords => Set<AttendanceRecord>();
    public DbSet<MonthlyAttendanceSummary> MonthlyAttendanceSummaries => Set<MonthlyAttendanceSummary>();
    public DbSet<LeaveApplication> LeaveApplications => Set<LeaveApplication>();
    public DbSet<LeaveBalance> LeaveBalances => Set<LeaveBalance>();
    public DbSet<PayrollRun> PayrollRuns => Set<PayrollRun>();
    public DbSet<EmployeePayslip> EmployeePayslips => Set<EmployeePayslip>();
    public DbSet<TdsProjection> TdsProjections => Set<TdsProjection>();
    public DbSet<StatutoryReturn> StatutoryReturns => Set<StatutoryReturn>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Employee
        modelBuilder.Entity<Employee>(e =>
        {
            e.ToTable("Payroll_Employees");
            e.HasKey(x => x.Id);
            e.Property(x => x.EmployeeCode).HasMaxLength(30).IsRequired();
            e.Property(x => x.FirstName).HasMaxLength(100).IsRequired();
            e.Property(x => x.LastName).HasMaxLength(100).IsRequired();
            e.Property(x => x.Email).HasMaxLength(200);
            e.Property(x => x.Mobile).HasMaxLength(20);
            e.Property(x => x.PanNumber).HasMaxLength(20);
            e.Property(x => x.AadhaarNumber).HasMaxLength(20);
            e.Property(x => x.PfAccountNumber).HasMaxLength(30);
            e.Property(x => x.UanNumber).HasMaxLength(20);
            e.Property(x => x.EsiNumber).HasMaxLength(30);
            e.Property(x => x.BankAccountNumber).HasMaxLength(30);
            e.Property(x => x.BankIfscCode).HasMaxLength(15);
            e.HasIndex(x => new { x.TenantId, x.EmployeeCode }).IsUnique();
        });

        // Salary Structure
        modelBuilder.Entity<SalaryStructure>(e =>
        {
            e.ToTable("Payroll_SalaryStructures");
            e.HasKey(x => x.Id);
            e.Property(x => x.Name).HasMaxLength(150).IsRequired();
            e.HasMany(x => x.Components).WithOne().HasForeignKey(c => c.SalaryStructureId);
        });

        modelBuilder.Entity<SalaryComponent>(e =>
        {
            e.ToTable("Payroll_SalaryComponents");
            e.HasKey(x => x.Id);
            e.Property(x => x.Name).HasMaxLength(100).IsRequired();
            e.Property(x => x.Code).HasMaxLength(30).IsRequired();
            e.Property(x => x.FixedAmount).HasColumnType("decimal(18,2)");
            e.Property(x => x.FormulaExpression).HasMaxLength(500);
        });

        // Salary Assignment
        modelBuilder.Entity<SalaryStructureAssignment>(e =>
        {
            e.ToTable("Payroll_SalaryAssignments");
            e.HasKey(x => x.Id);
            e.Property(x => x.GrossMonthlySalary).HasColumnType("decimal(18,2)");
            e.HasOne(x => x.Employee).WithMany(emp => emp.SalaryAssignments)
                .HasForeignKey(x => x.EmployeeId);
            e.HasOne(x => x.SalaryStructure).WithMany()
                .HasForeignKey(x => x.SalaryStructureId);
        });

        // Attendance
        modelBuilder.Entity<AttendanceRecord>(e =>
        {
            e.ToTable("Payroll_AttendanceRecords");
            e.HasKey(x => x.Id);
            e.HasIndex(x => new { x.TenantId, x.EmployeeId, x.AttendanceDate }).IsUnique();
            e.HasOne(x => x.Employee).WithMany(emp => emp.AttendanceRecords)
                .HasForeignKey(x => x.EmployeeId);
        });

        modelBuilder.Entity<MonthlyAttendanceSummary>(e =>
        {
            e.ToTable("Payroll_MonthlyAttendance");
            e.HasKey(x => x.Id);
            e.HasIndex(x => new { x.TenantId, x.EmployeeId, x.Year, x.Month }).IsUnique();
        });

        // Leave
        modelBuilder.Entity<LeaveApplication>(e =>
        {
            e.ToTable("Payroll_LeaveApplications");
            e.HasKey(x => x.Id);
            e.Property(x => x.Reason).HasMaxLength(500);
            e.HasOne(x => x.Employee).WithMany(emp => emp.LeaveApplications)
                .HasForeignKey(x => x.EmployeeId);
        });

        modelBuilder.Entity<LeaveBalance>(e =>
        {
            e.ToTable("Payroll_LeaveBalances");
            e.HasKey(x => x.Id);
            e.HasIndex(x => new { x.TenantId, x.EmployeeId, x.LeaveType, x.Year }).IsUnique();
        });

        // Payroll Run
        modelBuilder.Entity<PayrollRun>(e =>
        {
            e.ToTable("Payroll_Runs");
            e.HasKey(x => x.Id);
            e.Property(x => x.RunNumber).HasMaxLength(30).IsRequired();
            e.Property(x => x.TotalGrossEarnings).HasColumnType("decimal(18,2)");
            e.Property(x => x.TotalDeductions).HasColumnType("decimal(18,2)");
            e.Property(x => x.TotalNetPayable).HasColumnType("decimal(18,2)");
            e.Property(x => x.TotalEmployerPfContribution).HasColumnType("decimal(18,2)");
            e.Property(x => x.TotalEmployerEsiContribution).HasColumnType("decimal(18,2)");
            e.Property(x => x.TotalTdsDeducted).HasColumnType("decimal(18,2)");
            e.HasIndex(x => new { x.TenantId, x.RunNumber }).IsUnique();
        });

        // Payslip
        modelBuilder.Entity<EmployeePayslip>(e =>
        {
            e.ToTable("Payroll_Payslips");
            e.HasKey(x => x.Id);
            e.HasIndex(x => new { x.TenantId, x.PayrollRunId, x.EmployeeId }).IsUnique();
            e.Property(x => x.GrossMonthlySalary).HasColumnType("decimal(18,2)");
            e.Property(x => x.BasicPay).HasColumnType("decimal(18,2)");
            e.Property(x => x.Hra).HasColumnType("decimal(18,2)");
            e.Property(x => x.GrossEarnings).HasColumnType("decimal(18,2)");
            e.Property(x => x.EmployeePf).HasColumnType("decimal(18,2)");
            e.Property(x => x.TdsDeducted).HasColumnType("decimal(18,2)");
            e.Property(x => x.NetPayable).HasColumnType("decimal(18,4)");
            e.HasOne(x => x.PayrollRun).WithMany(r => r.Payslips).HasForeignKey(x => x.PayrollRunId);
            e.HasOne(x => x.Employee).WithMany(emp => emp.Payslips).HasForeignKey(x => x.EmployeeId);
        });

        // TDS Projection
        modelBuilder.Entity<TdsProjection>(e =>
        {
            e.ToTable("Payroll_TdsProjections");
            e.HasKey(x => x.Id);
            e.HasIndex(x => new { x.TenantId, x.EmployeeId, x.FinancialYear }).IsUnique();
            e.Property(x => x.ProjectedGrossIncome).HasColumnType("decimal(18,2)");
            e.Property(x => x.TotalTaxLiability).HasColumnType("decimal(18,2)");
        });

        // Statutory Returns
        modelBuilder.Entity<StatutoryReturn>(e =>
        {
            e.ToTable("Payroll_StatutoryReturns");
            e.HasKey(x => x.Id);
            e.Property(x => x.Amount).HasColumnType("decimal(18,2)");
        });
    }
}
