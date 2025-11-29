using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.WebUtilities;
using System.Text;
using FileConverter.Data;

namespace FileConverter.Pages.Account
{
    public class ConfirmEmailModel : PageModel
    {
        private readonly UserManager<ApplicationUser> _userManager;

        public ConfirmEmailModel(UserManager<ApplicationUser> userManager)
        {
            _userManager = userManager;
        }

        public async Task<IActionResult> OnGetAsync(string userId, string code)
        {
            if (string.IsNullOrEmpty(userId) || string.IsNullOrEmpty(code))
            {
                return RedirectToPage("/Index");
            }

            var user = await _userManager.FindByIdAsync(userId);
            if (user == null) return NotFound("User not found");

            try
            {
                var tokenBytes = WebEncoders.Base64UrlDecode(code);
                var token = Encoding.UTF8.GetString(tokenBytes);
                var result = await _userManager.ConfirmEmailAsync(user, token);
                if (result.Succeeded)
                {
                    return Page();
                }
            }
            catch
            {
                var result = await _userManager.ConfirmEmailAsync(user, code);
                if (result.Succeeded) return Page();
            }

            return BadRequest("Failed to confirm email.");
        }
    }
}
