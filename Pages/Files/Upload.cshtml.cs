using FileConverter.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace FileConverter.Pages.Files
{
    [Authorize]
    public class UploadModel : PageModel
    {
        private readonly ApplicationDbContext _db;
        private readonly IWebHostEnvironment _env;
        private readonly UserManager<ApplicationUser> _userManager;

        private static readonly string[] AllowedTypes = new[] {
            "image/jpeg",
            "image/png",
            "application/pdf",
            "application/xml",
            "text/xml",
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            "application/vnd.ms-excel"
        };
        private static readonly string[] AllowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".pdf", ".xml", ".xlsx", ".xls" };
        private const long MaxFileSize = 10 * 1024 * 1024; // 10 MB

        [BindProperty]
        public IFormFile File { get; set; }

        public UploadedFile SavedFile { get; set; }
        public string ErrorMessage { get; set; }
        public string SuccessMessage { get; set; }

        public UploadModel(ApplicationDbContext db, IWebHostEnvironment env, UserManager<ApplicationUser> userManager)
        {
            _db = db;
            _env = env;
            _userManager = userManager;
        }

        public void OnGet()
        {
        }

        public async Task<IActionResult> OnPostAsync()
        {
            // defensive checks
            if (_db == null)
            {
                ErrorMessage = "Database is not available.";
                return Page();
            }

            if (_env == null)
            {
                ErrorMessage = "Server environment is not configured.";
                return Page();
            }

            if (File == null || File.Length == 0)
            {
                ErrorMessage = "No file selected.";
                return Page();
            }

            if (File.Length > MaxFileSize)
            {
                ErrorMessage = "File too large.";
                return Page();
            }

            if (!AllowedTypes.Contains(File.ContentType))
            {
                ErrorMessage = "Unsupported file type.";
                return Page();
            }

            var ext = Path.GetExtension(File.FileName).ToLowerInvariant();
            if (!AllowedExtensions.Contains(ext))
            {
                ErrorMessage = "Unsupported file extension.";
                return Page();
            }

            var uploads = Path.Combine(_env.ContentRootPath, "wwwroot", "uploads");
            if (!Directory.Exists(uploads)) Directory.CreateDirectory(uploads);

            var fileName = Path.GetFileName(File.FileName);
            var unique = Guid.NewGuid().ToString();
            var filePath = Path.Combine(uploads, unique + "_" + fileName);

            try
            {
                using (var stream = System.IO.File.Create(filePath))
                {
                    await File.CopyToAsync(stream);
                }
            }
            catch (Exception ex)
            {
                ErrorMessage = "Failed to save file.";
                return Page();
            }

            var entry = new UploadedFile
            {
                FileName = fileName,
                Extension = ext,
                ContentType = File.ContentType,
                Size = File.Length,
                Path = "/uploads/" + Path.GetFileName(filePath),
                UploadedAt = TimeUtils.NowAbuDhabi()
            };

            // set uploader info - prefer UserManager when available, fallback to claims
            try
            {
                if (User?.Identity?.IsAuthenticated == true && _userManager != null)
                {
                    var user = await _userManager.GetUserAsync(User);
                    if (user != null)
                    {
                        entry.UploadedById = user.Id;
                        entry.UploadedByEmail = user.Email ?? User.Identity?.Name;
                    }
                    else
                    {
                        entry.UploadedById = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
                        entry.UploadedByEmail = User.Identity?.Name;
                    }
                }
                else
                {
                    // not authenticated or UserManager missing - use claims if present
                    entry.UploadedById = User?.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
                    entry.UploadedByEmail = User?.Identity?.Name;
                }
            }
            catch
            {
                // ignore failures resolving user, continue saving file
                entry.UploadedById = entry.UploadedById ?? User?.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
                entry.UploadedByEmail = entry.UploadedByEmail ?? User?.Identity?.Name;
            }

            _db.UploadedFiles.Add(entry);
            await _db.SaveChangesAsync();

            SavedFile = entry;
            SuccessMessage = "File uploaded successfully.";

            return Page();
        }
    }
}
