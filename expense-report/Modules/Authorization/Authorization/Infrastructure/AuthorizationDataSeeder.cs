using Authorization.Domain.Models;
using Expense.Shared.Data.Seed;
using Microsoft.EntityFrameworkCore;

namespace Authorization.Infrastructure;

internal sealed class AuthorizationDataSeeder(AuthorizationContext context) : IDataSeeder
{
    private static readonly string[] UserScopes =
    [
        "expense-reports:create",
        "expense-reports:read",
        "expense-reports:update",
        "expense-reports:delete",
        "expense-reports:submit",
        "expense-reports:reset",
        "expense-items:create",
        "expense-items:update",
        "expense-items:delete"
    ];

    private static readonly string[] AdminScopes =
    [
        "expense-reports:read-all",
        "expense-reports:approve",
        "expense-reports:reject"
    ];

    private const string DefaultPassword = "Qwer123!@#";

    public async Task SeedAllAsync()
    {
        await SeedRolesAsync();
        await SeedFunctionsAsync();
        await context.SaveChangesAsync();

        await SeedRoleFunctionsAsync();
        await context.SaveChangesAsync();

        await SeedUsersAsync();
        await context.SaveChangesAsync();
    }

    private async Task SeedRolesAsync()
    {
        foreach (var name in new[] { "user", "admin" })
        {
            var exists = await context.Roles.AnyAsync(r => r.Name == name);
            if (!exists)
            {
                context.Roles.Add(Role.Create(name));
            }
        }
    }

    private async Task SeedFunctionsAsync()
    {
        var allScopes = UserScopes.Concat(AdminScopes);
        foreach (var scope in allScopes)
        {
            var exists = await context.Functions.AnyAsync(f => f.Scope == scope);
            if (!exists)
            {
                context.Functions.Add(Function.Create(scope));
            }
        }
    }

    private async Task SeedRoleFunctionsAsync()
    {
        var userRole = await context.Roles.FirstAsync(r => r.Name == "user");
        var adminRole = await context.Roles.FirstAsync(r => r.Name == "admin");

        await SeedRoleScopesAsync(userRole.Id, UserScopes);
        await SeedRoleScopesAsync(adminRole.Id, AdminScopes);
    }

    private async Task SeedRoleScopesAsync(Guid roleId, string[] scopes)
    {
        foreach (var scope in scopes)
        {
            var exists = await context.Set<RoleFunction>()
                .AnyAsync(rf => rf.RoleId == roleId && rf.Scope == scope);

            if (!exists)
            {
                context.Set<RoleFunction>().Add(new RoleFunction { RoleId = roleId, Scope = scope });
            }
        }
    }

    private async Task SeedUsersAsync()
    {
        var hashedPassword = BCrypt.Net.BCrypt.HashPassword(DefaultPassword);

        var adminRole = await context.Roles.FirstAsync(r => r.Name == "admin");
        var userRole = await context.Roles.FirstAsync(r => r.Name == "user");

        await SeedUserAsync("Admin", "User", "admin@gmail.com", hashedPassword, [adminRole.Id, userRole.Id]);
        await SeedUserAsync("Normal", "User", "user@gmail.com", hashedPassword, [userRole.Id]);
    }

    private async Task SeedUserAsync(string firstName, string lastName, string email, string hashedPassword, List<Guid> roleIds)
    {
        var exists = await context.Users.AnyAsync(u => u.Email == email);
        if (exists)
        {
            return;
        }

        var user = User.Create(firstName, lastName, email);
        user.AssginRoles(roleIds);
        user.RegisterCredential(hashedPassword);
        context.Users.Add(user);
    }
}
