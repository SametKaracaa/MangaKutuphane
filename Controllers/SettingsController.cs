using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using MangaKutuphane.Models;

namespace MangaKutuphane.Controllers
{
    [Authorize]
    [ApiController]
    [Route("api/[controller]")]
    public class SettingsController : ControllerBase
    {
        private readonly UserManager<ApplicationUser> _userManager;

        public SettingsController(UserManager<ApplicationUser> userManager)
        {
            _userManager = userManager;
        }

        [HttpPost("ChangeTheme")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangeTheme([FromBody] ThemeRequest request)
        {
            if (string.IsNullOrEmpty(request.Theme))
                return BadRequest("Geçersiz tema");

            // İzin verilen temalar: light, dark, space, pillarmen
            var allowedThemes = new[] { "light", "dark", "space", "pillarmen" };
            if (!System.Array.Exists(allowedThemes, t => t == request.Theme))
                return BadRequest("Desteklenmeyen tema");

            var user = await _userManager.GetUserAsync(User);
            if (user == null)
                return Unauthorized();

            user.ThemePreference = request.Theme;
            var result = await _userManager.UpdateAsync(user);

            if (result.Succeeded)
                return Ok(new { success = true, theme = request.Theme });

            return StatusCode(500, "Tema güncellenirken bir hata oluştu");
        }
    }

    public class ThemeRequest
    {
        public string Theme { get; set; } = string.Empty;
    }
}
