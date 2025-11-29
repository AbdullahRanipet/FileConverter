using FileConverter.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FileConverter.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class FilesController : ControllerBase
    {
        private readonly ApplicationDbContext _db;
        private readonly IWebHostEnvironment _env;
        private readonly ILogger<FilesController> _logger;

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

        public FilesController(ApplicationDbContext db, IWebHostEnvironment env, ILogger<FilesController> logger)
        {
            _db = db;
            _env = env;
            _logger = logger;
        }

        [HttpPost("upload")]
        [Authorize]
        public async Task<IActionResult> Upload(IFormFile file)
        {
            if (file == null || file.Length == 0) return BadRequest(new { error = "No file uploaded." });
            if (file.Length > MaxFileSize) return BadRequest(new { error = "File too large." });
            if (!AllowedTypes.Contains(file.ContentType)) return BadRequest(new { error = "Unsupported file type." });

            var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
            if (!AllowedExtensions.Contains(ext)) return BadRequest(new { error = "Unsupported file extension." });

            var uploads = Path.Combine(_env.ContentRootPath, "wwwroot", "uploads");
            if (!Directory.Exists(uploads)) Directory.CreateDirectory(uploads);

            var fileName = Path.GetFileName(file.FileName);
            var unique = Guid.NewGuid().ToString();
            var filePath = Path.Combine(uploads, unique + "_" + fileName);

            try
            {
                using (var stream = System.IO.File.Create(filePath))
                {
                    await file.CopyToAsync(stream);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to save uploaded file.");
                return StatusCode(500, new { error = "Failed to save file." });
            }

            var entry = new UploadedFile
            {
                FileName = fileName,
                ContentType = file.ContentType,
                Size = file.Length,
                Path = "/uploads/" + Path.GetFileName(filePath),
                UploadedAt = TimeUtils.NowAbuDhabi()
            };
            _db.UploadedFiles.Add(entry);
            await _db.SaveChangesAsync();

            return CreatedAtAction(nameof(Get), new { id = entry.Id }, entry);
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> Get(int id)
        {
            var file = await _db.UploadedFiles.FindAsync(id);
            if (file == null) return NotFound();
            return Ok(file);
        }
    }
}
