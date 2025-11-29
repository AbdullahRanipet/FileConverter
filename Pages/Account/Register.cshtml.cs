using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.WebUtilities;
using System.Text;
using System.ComponentModel.DataAnnotations;
using FileConverter.Data;

namespace FileConverter.Pages.Account
{
    [AllowAnonymous]
    public class RegisterModel : PageModel
    {
        private readonly UserManager<ApplicationUser> _user_manager;
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly ILogger<RegisterModel> _logger;
        private readonly global::Microsoft.AspNetCore.Identity.UI.Services.IEmailSender _emailSender;
        private readonly IConfiguration _config;

        public RegisterModel(UserManager<ApplicationUser> userManager, SignInManager<ApplicationUser> signInManager, ILogger<RegisterModel> logger, global::Microsoft.AspNetCore.Identity.UI.Services.IEmailSender emailSender, IConfiguration config)
        {
            _user_manager = userManager;
            _signInManager = signInManager;
            _logger = logger;
            _emailSender = emailSender;
            _config = config;
        }

        [BindProperty]
        public InputModel Input { get; set; } = new InputModel();

        public string BrandLogoUrl => _config["Brand:LogoUrl"] ?? string.Empty;
        public string BrandName => _config["Brand:Name"] ?? "HealthCareAPI";

        public class InputModel
        {
            [Required]
            [Display(Name = "Full name")]
            public string FullName { get; set; }

            [Required]
            [EmailAddress]
            public string Email { get; set; }

            [Required]
            [DataType(DataType.Password)]
            public string Password { get; set; }

            [Required]
            [DataType(DataType.Password)]
            [Compare("Password", ErrorMessage = "The password and confirmation password do not match.")]
            public string ConfirmPassword { get; set; }
        }

        public void OnGet()
        {
        }

        public async Task<IActionResult> OnPostAsync()
        {
            if (!ModelState.IsValid) return Page();

            var user = new ApplicationUser { UserName = Input.Email, Email = Input.Email, EmailConfirmed = false, CreatedAt = TimeUtils.NowAbuDhabi(), FullName = Input.FullName };
            var result = await _user_manager.CreateAsync(user, Input.Password);
            if (!result.Succeeded)
            {
                foreach (var e in result.Errors) ModelState.AddModelError(string.Empty, e.Description);
                return Page();
            }

            // assign default role 'User'
            await _user_manager.AddToRoleAsync(user, "User");

            // send confirmation email
            var token = await _user_manager.GenerateEmailConfirmationTokenAsync(user);
            var code = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(token));

            // Build absolute URL to ConfirmEmail page
            var confirmUrl = Url.Page("/Account/ConfirmEmail", pageHandler: null, values: new { userId = user.Id, code }, protocol: Request.Scheme, host: Request.Host.Value);

            try
            {
                var html = $"Please confirm your account by <a href=\"{confirmUrl}\">clicking here</a>.<br/><br/>If the link does not work, copy and paste the following URL into your browser:<br/>{confirmUrl}";
                await _emailSender.SendEmailAsync(Input.Email, "Confirm your email", html);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to send confirmation email to {Email}", Input.Email);
                // do not fail registration if email sending fails; inform user
                ModelState.AddModelError(string.Empty, "Account created but confirmation email failed to send. Contact admin.");
                return Page();
            }

            return RedirectToPage("/Account/RegisterConfirmation");
        }
    }
}
