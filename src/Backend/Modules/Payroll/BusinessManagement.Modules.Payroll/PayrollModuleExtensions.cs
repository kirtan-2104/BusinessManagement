using BusinessManagement.Modules.Payroll.Persistence;
using BusinessManagement.Modules.Payroll.Services;
using Microsoft.Extensions.DependencyInjection;

namespace BusinessManagement.Modules.Payroll;

public static class PayrollModuleExtensions
{
    public static IServiceCollection AddPayrollModule(this IServiceCollection services)
    {
        services.AddScoped<IEmployeeService, EmployeeService>();
        services.AddScoped<ISalaryStructureService, SalaryStructureService>();
        services.AddScoped<IAttendanceService, AttendanceService>();
        services.AddScoped<IPayrollRunService, PayrollRunService>();
        services.AddScoped<IStatutoryComplianceService, StatutoryComplianceService>();
        return services;
    }
}
