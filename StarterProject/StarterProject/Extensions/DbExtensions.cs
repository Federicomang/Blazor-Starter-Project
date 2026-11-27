using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using StarterProject.Client.Infrastructure;
using StarterProject.Database;
using StarterProject.Database.Entities;

namespace StarterProject.Extensions
{
    public static class DbExtensions
    {
        public static async Task InitDb(this IApplicationBuilder app)
        {
            using var scope = app.ApplicationServices.CreateScope();

            using var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

            context.Database.Migrate();

            var operationsContextFactory = scope.ServiceProvider.GetRequiredService<IDbContextFactory<DurableOperationsDbContext>>();
            await using (var operationsContext = await operationsContextFactory.CreateDbContextAsync())
            {
                await operationsContext.Database.MigrateAsync();
            }

            using (var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>())
            {
                var allRoles = ApplicationRoles.GetAllRoles();

                var dbRoles = await context.Roles.Select(x => x.Name).ToListAsync();

                foreach (var role in allRoles)
                {
                    if (!dbRoles.Contains(role))
                    {
                        await roleManager.CreateAsync(new IdentityRole(role));
                    }
                }
            }

            const string superadminMail = "federicomangini10@gmail.com";
            const string superadminName = "Federico";
            const string suepradminLastName = "Mangini";

            using var userManager = scope.ServiceProvider.GetRequiredService<UserManager<User>>();
            var exists = await context.Users.AnyAsync(x => x.Email == superadminMail);

            if (!exists)
            {
                var user = new User()
                {
                    UserName = superadminMail,
                    FirstName = superadminName,
                    LastName = suepradminLastName,
                    Email = superadminMail,
                    EmailConfirmed = true
                };

                await userManager.CreateAsync(user, "Dev1234!");
                await userManager.AddToRoleAsync(user, ApplicationRoles.Superadmin);
            }
        }
    }
}
