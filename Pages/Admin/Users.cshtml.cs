using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using System.ComponentModel.DataAnnotations;
using FileConverter.Data;

namespace FileConverter.Pages.Admin
{
    [Authorize(Roles = "Administrator")]
    public class UsersModel : PageModel
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly RoleManager<IdentityRole> _roleManager;
        private readonly ILogger<UsersModel> _logger;

        public UsersModel(UserManager<ApplicationUser> userManager, RoleManager<IdentityRole> roleManager, ILogger<UsersModel> logger)
        {
            _userManager = userManager;
            _roleManager = roleManager;
            _logger = logger;
        }

        public IList<UserWithRoles> Users { get; set; } = new List<UserWithRoles>();

        [BindProperty(SupportsGet = true)]
        [ValidateNever]
        public string? Search { get; set; }

        [BindProperty]
        public CreateUserModel NewUser { get; set; } = new CreateUserModel();

        public IList<string> Roles { get; set; } = new List<string>();

        public async Task OnGetAsync()
        {
            Roles = _roleManager.Roles.Select(r => r.Name).ToList();

            var allUsers = _userManager.Users.AsQueryable();
            if (!string.IsNullOrEmpty(Search))
            {
                allUsers = allUsers.Where(u => u.Email.Contains(Search));
            }
            var list = allUsers.ToList();
            Users.Clear();
            foreach (var u in list)
            {
                var roles = await _userManager.GetRolesAsync(u);
                var isLocked = u.LockoutEnd.HasValue && u.LockoutEnd > DateTimeOffset.UtcNow;
                Users.Add(new UserWithRoles { Id = u.Id, Email = u.Email, Roles = roles, IsLocked = isLocked });
            }
        }

        public async Task<IActionResult> OnPostAsync()
        {
            // repopulate roles in case of validation errors
            Roles = _roleManager.Roles.Select(r => r.Name).ToList();

            // Remove Search from ModelState so empty GET search does not make ModelState invalid on POST
            ModelState.Remove("Search");
            ModelState.Remove("search");
            ModelState.Remove("NewUser.Search");

            if (!ModelState.IsValid)
            {
                // Log detailed model state errors
                foreach (var kvp in ModelState)
                {
                    if (kvp.Value.Errors.Count > 0)
                    {
                        foreach (var err in kvp.Value.Errors)
                        {
                            _logger.LogWarning("ModelState error for {Key}: {Error}", kvp.Key, err.ErrorMessage);
                        }
                    }
                }

                await OnGetAsync();
                return Page();
            }

            try
            {
                // check if user already exists
                var existing = await _userManager.FindByEmailAsync(NewUser.Email);
                if (existing != null)
                {
                    ModelState.AddModelError(string.Empty, "A user with that email already exists.");
                    await OnGetAsync();
                    return Page();
                }

                var user = new ApplicationUser { Email = NewUser.Email, UserName = NewUser.Email, EmailConfirmed = true, CreatedAt = TimeUtils.NowAbuDhabi() };
                var result = await _userManager.CreateAsync(user, NewUser.Password);
                if (!result.Succeeded)
                {
                    foreach (var e in result.Errors) ModelState.AddModelError(string.Empty, e.Description);
                    await OnGetAsync();
                    return Page();
                }

                // ensure lockout disabled and 2FA off by default
                await _userManager.SetLockoutEnabledAsync(user, false);
                if (user.TwoFactorEnabled)
                {
                    user.TwoFactorEnabled = false;
                    await _userManager.UpdateAsync(user);
                }

                var role = (NewUser.Role ?? string.Empty).Trim();
                if (string.IsNullOrEmpty(role)) role = "User";

                // If role doesn't exist, create it (helps admin UI when roles missing)
                if (!await _roleManager.RoleExistsAsync(role))
                {
                    var roleCreate = await _roleManager.CreateAsync(new IdentityRole(role));
                    if (!roleCreate.Succeeded)
                    {
                        foreach (var err in roleCreate.Errors) ModelState.AddModelError(string.Empty, err.Description);
                        await OnGetAsync();
                        return Page();
                    }
                }

                var addRoleResult = await _userManager.AddToRoleAsync(user, role);
                if (!addRoleResult.Succeeded)
                {
                    foreach (var e in addRoleResult.Errors) ModelState.AddModelError(string.Empty, e.Description);
                    await OnGetAsync();
                    return Page();
                }

                TempData["Success"] = "User created.";
                _logger.LogInformation("Admin {Admin} created user {Email} with role {Role}.", User.Identity?.Name, NewUser.Email, role);
                return RedirectToPage();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating user");
                ModelState.AddModelError(string.Empty, "An error occurred while creating the user.");
                await OnGetAsync();
                return Page();
            }
        }
    }

    public class CreateUserModel
    {
        [Required]
        [EmailAddress]
        public string Email { get; set; }

        [Required]
        [DataType(DataType.Password)]
        public string Password { get; set; }

        public string Role { get; set; }
    }

    public class UserWithRoles
    {
        public string Id { get; set; }
        public string Email { get; set; }
        public IList<string> Roles { get; set; } = new List<string>();
        public bool IsLocked { get; set; }
    }
}
