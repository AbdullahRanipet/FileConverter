using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc;

namespace FileConverter.Areas.Identity.Pages.Account
{
    public class RegisterRedirectModel : PageModel
    {
        public IActionResult OnGet()
        {
            return RedirectToPage("/Account/Register");
        }
    }
}
