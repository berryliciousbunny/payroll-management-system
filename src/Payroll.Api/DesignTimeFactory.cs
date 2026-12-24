using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Payroll.Api;

public sealed class DesignTimeFactory : IDesignTimeDbContextFactory<PayrollDb>
{
    public PayrollDb CreateDbContext(string[] args)
    {
        var connection = Environment.GetEnvironmentVariable("ConnectionStrings__Payroll")
            ?? "Host=localhost;Database=payroll;Username=payroll";
        return new PayrollDb(new DbContextOptionsBuilder<PayrollDb>().UseNpgsql(connection).Options);
    }
}
