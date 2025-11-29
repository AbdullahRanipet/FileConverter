using Microsoft.AspNetCore.Localization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace FileConverter.Pages
{
    public class SetLanguageModel : PageModel
    {
        public IActionResult OnPost(string culture, string returnUrl = null)
        {
            if (string.IsNullOrEmpty(culture)) culture = "en-US";
            Response.Cookies.Append(
                CookieRequestCultureProvider.DefaultCookieName,
                CookieRequestCultureProvider.MakeCookieValue(new RequestCulture(culture)),
                new Microsoft.AspNetCore.Http.CookieOptions { Expires = DateTimeOffset.UtcNow.AddYears(1) }
            );
            if (string.IsNullOrEmpty(returnUrl)) returnUrl = "/";
            return LocalRedirect(returnUrl);
        }
    }
}
