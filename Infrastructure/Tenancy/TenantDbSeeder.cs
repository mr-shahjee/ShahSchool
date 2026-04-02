using Finbuckle.MultiTenant;
using Finbuckle.MultiTenant.Abstractions;
using Infrastructure.Contexts;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Infrastructure.Tenancy
{
    public class TenantDbSeeder : ITenantDbSeeder
    {
        private readonly TenantDbContext _tenantDbContext;
        private readonly IServiceProvider _serviceProvider;

        public TenantDbSeeder(TenantDbContext tenantDbContext, IServiceProvider serviceProvider)
        {
            _tenantDbContext = tenantDbContext;
            _serviceProvider = serviceProvider;
        }

        public async Task InitializeDatabaseAsync(CancellationToken ct)
        {
            // Seed Tenant data
            await InitializeDatabaseWithTenantAsync(ct);
            foreach (var tenant in await _tenantDbContext.TenantInfo.ToListAsync(ct))
            {
                // Create a new scope for each tenant to ensure proper service resolution
                await InitializeApplicationDbForTenantAsync(tenant, ct);

            }
        }
        private async Task InitializeDatabaseWithTenantAsync(CancellationToken ct)
        {
            // Check if tenant data already exists
            if (await _tenantDbContext.TenantInfo.FindAsync([TenancyConstants.Root.Id], ct) is null)
            {
                // Add default tenant data
                var rootTenant = new ShahSchoolTenantInfo
                {
                    Id = TenancyConstants.Root.Id,
                    Identifier = TenancyConstants.Root.Id,
                    Name = TenancyConstants.Root.Name,
                    Email = TenancyConstants.Root.Email,
                    FirstName = TenancyConstants.FirstName,
                    LastName = TenancyConstants.LastName,
                    IsActive = true,
                    ValidUpTo = DateTime.UtcNow.AddYears(2) // Set a long validity for the root tenant
                };
                await _tenantDbContext.TenantInfo.AddAsync(rootTenant, ct);
                await _tenantDbContext.SaveChangesAsync(ct);
            }
        }

        private async Task InitializeApplicationDbForTenantAsync(ShahSchoolTenantInfo currentTenant, CancellationToken ct)
        {
            // Create a new scope for tenant-specific services
            using var scope = _serviceProvider.CreateScope();
            _serviceProvider.GetRequiredService<IMultiTenantContextSetter>()
                .MultiTenantContext = new MultiTenantContext<ShahSchoolTenantInfo>()
                {
                    TenantInfo = currentTenant
                };
            // Initialize tenant-specific database
            await scope.ServiceProvider.GetRequiredService<ApplicationDbSeeder>()
                .InitializeDatabaseAsync(ct);
        }
    }
}
