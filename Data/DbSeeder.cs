using MangaKutuphane.Models;
using Microsoft.AspNetCore.Identity;

namespace MangaKutuphane.Data
{
    /// <summary>
    /// Uygulama açılışında çalışıp Admin/User rollerini ve varsayılan admin
    /// kullanıcısını veritabanına ekleyen yardımcı sınıf.
    /// </summary>
    public static class DbSeeder
    {
        public const string AdminRoleName = "Admin";
        public const string UserRoleName = "User";

        public static async Task SeedAsync(IServiceProvider services)
        {
            var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
            var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();
            var config = services.GetRequiredService<IConfiguration>();

            foreach (var role in new[] { AdminRoleName, UserRoleName })
            {
                if (!await roleManager.RoleExistsAsync(role))
                    await roleManager.CreateAsync(new IdentityRole(role));
            }

            var adminEmail = config["AdminUser:Email"] ?? "admin@manga.local";
            var adminPassword = config["AdminUser:Password"] ?? "Admin123!";
            var adminFullName = config["AdminUser:TamAd"] ?? "Sistem Yöneticisi";

            var admin = await userManager.FindByEmailAsync(adminEmail);
            if (admin == null)
            {
                admin = new ApplicationUser
                {
                    UserName = adminEmail,
                    Email = adminEmail,
                    EmailConfirmed = true,
                    TamAd = adminFullName
                };
                var result = await userManager.CreateAsync(admin, adminPassword);
                if (!result.Succeeded)
                    throw new Exception("Admin oluşturulamadı: " +
                        string.Join(", ", result.Errors.Select(e => e.Description)));
            }

            if (!await userManager.IsInRoleAsync(admin, AdminRoleName))
                await userManager.AddToRoleAsync(admin, AdminRoleName);

            // appsettings'teki TamAd değişmişse mevcut admin kullanıcısının TamAd'ını güncelle
            if (admin.TamAd != adminFullName)
            {
                admin.TamAd = adminFullName;
                await userManager.UpdateAsync(admin);
            }
        }
    }
}
