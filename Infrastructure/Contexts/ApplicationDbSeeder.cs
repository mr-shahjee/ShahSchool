using Finbuckle.MultiTenant.Abstractions;
using Infrastructure.Constants;
using Infrastructure.Identity.Models;
using Infrastructure.Tenancy;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

namespace Infrastructure.Contexts
{
    public class ApplicationDbSeeder(
        IMultiTenantContextAccessor<ShahSchoolTenantInfo> tenantInfoContextAccessor,
        RoleManager<ApplicationRole> roleManager,
        UserManager<ApplicationUser> userManager,
        ApplicationDbContext applicationDbContext)
    {
        private readonly IMultiTenantContextAccessor<ShahSchoolTenantInfo> _tenantInfoContextAccessor = tenantInfoContextAccessor;
        private readonly RoleManager<ApplicationRole> _roleManager = roleManager;
        private readonly UserManager<ApplicationUser> _userManager = userManager;
        private readonly ApplicationDbContext _applicationDbContext = applicationDbContext;

        public async Task InitializeDatabaseAsync(CancellationToken cancellationToken)
        {
            if (_applicationDbContext.Database.GetMigrations().Any())
            {
                if ((await _applicationDbContext.Database.GetPendingMigrationsAsync(cancellationToken)).Any())
                {
                    await _applicationDbContext.Database.MigrateAsync(cancellationToken);
                }
                if (await _applicationDbContext.Database.CanConnectAsync(cancellationToken))
                {
                    //Seeding
                    // Default Roles > Assign permission/claims
                    await InitializeDefaultRolesAsync(cancellationToken);
                    // Users > Assign roles
                    await InitializeAdminUserAsync();
                }
            }

        }
        private async Task InitializeDefaultRolesAsync(CancellationToken ct)
        {
            foreach (var roleName in RoleConstants.DefaultRoles)
            {
                if (await _roleManager.Roles.SingleOrDefaultAsync(role => role.Name == roleName, ct) is not ApplicationRole incomingRole)
                {
                    incomingRole = new ApplicationRole()
                    {
                        Name = roleName,
                        Description = $"{roleName} Role",
                    };
                    await _roleManager.CreateAsync(incomingRole);
                }
                // Assign Permission
                if (roleName == RoleConstants.Basic)
                {
                    // Assign Basic Permission
                    await AssignPermissionToRoles(SchoolPermissions.Basic, incomingRole, ct);
                }
                else if (roleName == RoleConstants.Admin)
                {
                    // Assign Admin Permission
                    await AssignPermissionToRoles(SchoolPermissions.Admin, incomingRole, ct);
                    if (_tenantInfoContextAccessor.MultiTenantContext.TenantInfo.Id == TenancyConstants.Root.Id)
                    {
                        await AssignPermissionToRoles(SchoolPermissions.Root, incomingRole, ct);
                    }
                }
            }
        }
        private async Task AssignPermissionToRoles(IReadOnlyList<SchoolPermission> rolePermissions,
            ApplicationRole role,
            CancellationToken ct)
        {
            var currentClaims = await _roleManager.GetClaimsAsync(role);
            foreach (var rolePermission in rolePermissions)
            {
                if (!currentClaims.Any(c => c.Type == ClaimConstants.Permission && c.Value == rolePermission.Name))
                {
                    await _applicationDbContext.RoleClaims.AddAsync(new ApplicationRoleClaim
                    {
                        RoleId = role.Id,
                        ClaimType = ClaimConstants.Permission,
                        ClaimValue = rolePermission.Name,
                        Description = rolePermission.Description,
                        Group = rolePermission.Group,
                    }, ct);
                    await _applicationDbContext.SaveChangesAsync(ct);
                }
            }
        }

        private async Task InitializeAdminUserAsync()
        {
            if (string.IsNullOrEmpty(_tenantInfoContextAccessor.MultiTenantContext.TenantInfo.Email)) return;

            // Create Default Admin User
            if (await _userManager.Users.SingleOrDefaultAsync(user => user.Email == _tenantInfoContextAccessor.MultiTenantContext.TenantInfo.Email) is not ApplicationUser adminUser)
            {
                adminUser = new ApplicationUser()
                {
                    FirstName = TenancyConstants.FirstName,
                    LastName = TenancyConstants.LastName,
                    Email = _tenantInfoContextAccessor.MultiTenantContext.TenantInfo.Email,
                    UserName = _tenantInfoContextAccessor.MultiTenantContext.TenantInfo.Email,
                    NormalizedEmail = _tenantInfoContextAccessor.MultiTenantContext.TenantInfo.Email.ToUpperInvariant(),
                    NormalizedUserName = _tenantInfoContextAccessor.MultiTenantContext.TenantInfo.Email.ToUpperInvariant(),
                    EmailConfirmed = true,
                    PhoneNumberConfirmed = true,
                    IsActive = true,
                };
                var passwordHasher = new PasswordHasher<ApplicationUser>();
                adminUser.PasswordHash = passwordHasher.HashPassword(adminUser, TenancyConstants.DefaultPassword);
                await _userManager.CreateAsync(adminUser);
            }
            if (!await _userManager.IsInRoleAsync(adminUser, RoleConstants.Admin))
            {
                await _userManager.AddToRoleAsync(adminUser, RoleConstants.Admin);
            }
        }
    }
}
