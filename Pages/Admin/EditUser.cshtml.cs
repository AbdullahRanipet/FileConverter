using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using FileConverter.Data;

namespace FileConverter.Pages.Admin
{
    [Authorize(Roles = "Administrator")]
    public class EditUserModel : PageModel
    {
        private readonly UserManager<ApplicationUser> _user_manager;
        private readonly RoleManager<IdentityRole> _role_manager;
        private readonly ApplicationDbContext _db;

        public EditUserModel(UserManager<ApplicationUser> userManager, RoleManager<IdentityRole> roleManager, ApplicationDbContext db)
        {
            _user_manager = userManager;
            _role_manager = roleManager;
            _db = db;
        }

        [BindProperty]
        public string Id { get; set; }
        [BindProperty]
        public string Email { get; set; }
        [BindProperty]
        public bool IsLocked { get; set; }
        [BindProperty]
        public string SelectedRole { get; set; }
        public IList<string> AllRoles { get; set; } = new List<string>();

        public async Task<IActionResult> OnGetAsync(string id)
        {
            if (string.IsNullOrEmpty(id)) return RedirectToPage("/Admin/Users");
            var user = await _user_manager.FindByIdAsync(id);
            if (user == null) return RedirectToPage("/Admin/Users");

            Id = user.Id;
            Email = user.Email;
            IsLocked = user.LockoutEnd.HasValue && user.LockoutEnd > DateTimeOffset.UtcNow;
            AllRoles = _role_manager.Roles.Select(r => r.Name).ToList();
            var roles = await _user_manager.GetRolesAsync(user);
            SelectedRole = roles.FirstOrDefault();

            return Page();
        }

        public async Task<IActionResult> OnPostAsync()
        {
            var user = await _user_manager.FindByIdAsync(Id);
            if (user == null) return RedirectToPage("/Admin/Users");

            // handle lock/unlock
            var wasLocked = user.LockoutEnd.HasValue && user.LockoutEnd > DateTimeOffset.UtcNow;
            if (IsLocked && !wasLocked)
            {
                await _user_manager.SetLockoutEnabledAsync(user, true);
                await _user_manager.SetLockoutEndDateAsync(user, DateTimeOffset.UtcNow.AddYears(100));

                // audit
                _db.AdminAudits.Add(new AdminAudit {
                    AdminId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value,
                    AdminEmail = User.Identity?.Name,
                    Action = "LockUser",
                    TargetUserId = user.Id,
                    TargetUserEmail = user.Email,
                    Details = "Locked user",
                    CreatedAt = FileConverter.Data.TimeUtils.NowAbuDhabi()
                });
            }
            else if (!IsLocked && wasLocked)
            {
                await _user_manager.SetLockoutEndDateAsync(user, null);
                await _user_manager.SetLockoutEnabledAsync(user, false);

                _db.AdminAudits.Add(new AdminAudit {
                    AdminId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value,
                    AdminEmail = User.Identity?.Name,
                    Action = "UnlockUser",
                    TargetUserId = user.Id,
                    TargetUserEmail = user.Email,
                    Details = "Unlocked user",
                    CreatedAt = FileConverter.Data.TimeUtils.NowAbuDhabi()
                });
            }

            // handle role change - remove existing roles and add selected
            var currentRoles = await _user_manager.GetRolesAsync(user);
            if (currentRoles.Any())
            {
                await _user_manager.RemoveFromRolesAsync(user, currentRoles);
            }
            if (!string.IsNullOrEmpty(SelectedRole) && await _role_manager.RoleExistsAsync(SelectedRole))
            {
                await _user_manager.AddToRoleAsync(user, SelectedRole);

                _db.AdminAudits.Add(new AdminAudit {
                    AdminId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value,
                    AdminEmail = User.Identity?.Name,
                    Action = "ChangeRole",
                    TargetUserId = user.Id,
                    TargetUserEmail = user.Email,
                    Details = $"Assigned role {SelectedRole}",
                    CreatedAt = FileConverter.Data.TimeUtils.NowAbuDhabi()
                });
            }

            await _db.SaveChangesAsync();
            return RedirectToPage("/Admin/Users");
        }
    }
}
