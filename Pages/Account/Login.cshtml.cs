using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.ComponentModel.DataAnnotations;
using System.Net.Http;
using System.Text.Json;
using FileConverter.Data;

namespace FileConverter.Pages.Account
{
    [AllowAnonymous]
    public class LoginModel : PageModel
    {
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly IConfiguration _config;
        private readonly ILogger<LoginModel> _logger;
        private readonly UserManager<ApplicationUser> _userManager;

        public LoginModel(SignInManager<ApplicationUser> signInManager, IConfiguration config, ILogger<LoginModel> logger, UserManager<ApplicationUser> userManager)
        {
            _signInManager = signInManager;
            _config = config;
            _logger = logger;
            _userManager = userManager;
        }

        [BindProperty]
        public InputModel Input { get; set; } = new InputModel();

        public string ReCaptchaSiteKey => _config["ReCaptcha:SiteKey"];
        public bool ReCaptchaEnabled => bool.TryParse(_config["ReCaptcha:Enabled"], out var e) && e;

        // Configurable brand/logo
        public string BrandLogoUrl => _config["Brand:LogoUrl"] ?? string.Empty;
        public string BrandName => _config["Brand:Name"] ?? "HealthCareAPI";

        public class InputModel
        {
            [Required]
            [EmailAddress]
            public string Email { get; set; }

            [Required]
            [DataType(DataType.Password)]
            public string Password { get; set; }

            public bool RememberMe { get; set; }
        }

        public void OnGet()
        {
        }

        public async Task<IActionResult> OnPostAsync()
        {
            if (!ModelState.IsValid) return Page();

            // If reCAPTCHA is enabled, validate it before attempting sign in
            if (ReCaptchaEnabled)
            {
                var recaptchaResponse = Request.Form["g-recaptcha-response"].ToString();
                if (string.IsNullOrWhiteSpace(recaptchaResponse))
                {
                    ModelState.AddModelError(string.Empty, "Please complete the reCAPTCHA.");
                    return Page();
                }

                var secret = _config["ReCaptcha:SecretKey"];
                try
                {
                    using var http = new HttpClient();
                    var values = new Dictionary<string, string>
                    {
                        { "secret", secret },
                        { "response", recaptchaResponse },
                        { "remoteip", Request.HttpContext.Connection.RemoteIpAddress?.ToString() ?? string.Empty }
                    };

                    var content = new FormUrlEncodedContent(values);
                    var verifyResp = await http.PostAsync("https://www.google.com/recaptcha/api/siteverify", content);
                    var json = await verifyResp.Content.ReadAsStringAsync();
                    using var doc = JsonDocument.Parse(json);
                    var root = doc.RootElement;
                    var success = root.GetProperty("success").GetBoolean();
                    if (!success)
                    {
                        ModelState.AddModelError(string.Empty, "reCAPTCHA validation failed. Please try again.");
                        _logger.LogWarning("reCAPTCHA failed for {Email}. Response: {Response}", Input.Email, json);
                        return Page();
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error validating reCAPTCHA for {Email}", Input.Email);
                    ModelState.AddModelError(string.Empty, "Error validating reCAPTCHA. Please try again later.");
                    return Page();
                }
            }

            _logger.LogInformation("Login attempt for {Email}", Input.Email);
            var result = await _signInManager.PasswordSignInAsync(Input.Email, Input.Password, Input.RememberMe, lockoutOnFailure: true);

            if (result.Succeeded)
            {
                // load user to log full name if available
                var user = await _userManager.FindByEmailAsync(Input.Email);
                _logger.LogInformation("User {Email} logged in. FullName: {FullName}", Input.Email, user?.FullName ?? "");
                return LocalRedirect("/Dashboard/Index");
            }

            if (result.IsLockedOut)
            {
                _logger.LogWarning("User {Email} account locked out.", Input.Email);
                ModelState.AddModelError(string.Empty, "Account locked out.");
                return Page();
            }

            if (result.IsNotAllowed)
            {
                _logger.LogWarning("User {Email} not allowed to sign in (maybe email not confirmed).", Input.Email);
                ModelState.AddModelError(string.Empty, "Not allowed to sign in. Make sure your email is confirmed.");
                return Page();
            }

            if (result.RequiresTwoFactor)
            {
                _logger.LogWarning("User {Email} required two-factor, but 2FA is disabled. Treating as failed.", Input.Email);
                ModelState.AddModelError(string.Empty, "Two-factor authentication is disabled for this application.");
                return Page();
            }

            _logger.LogWarning("Invalid login attempt for {Email}.", Input.Email);
            ModelState.AddModelError(string.Empty, "Invalid login attempt.");
            return Page();
        }

    }
}
