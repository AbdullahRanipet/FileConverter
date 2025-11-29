using FileConverter.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace FileConverter.Pages.Files
{
    public class ListModel : PageModel
    {
        private readonly ApplicationDbContext _db;

        public class FileItem
        {
            public int Id { get; set; }
            public string FileName { get; set; }
            public string Path { get; set; }
            public string Extension { get; set; }
            public string ContentType { get; set; }
            public long Size { get; set; }
            public DateTime UploadedAt { get; set; }
            public string UploadedByEmail { get; set; }
            public string UploadedById { get; set; }
        }

        public List<FileItem> Files { get; set; } = new();

        [BindProperty(SupportsGet = true)]
        public string Query { get; set; }
        [BindProperty(SupportsGet = true)]
        public DateTime? From { get; set; }
        [BindProperty(SupportsGet = true)]
        public DateTime? To { get; set; }
        [BindProperty(SupportsGet = true)]
        public string UserFilter { get; set; }

        [BindProperty(SupportsGet = true)]
        public int PageIndex { get; set; } = 1;
        public int PageSize { get; set; } = 20;
        public bool HasMore { get; set; }

        public ListModel(ApplicationDbContext db)
        {
            _db = db;
        }

        public async Task OnGetAsync()
        {
            var q = _db.UploadedFiles.AsNoTracking().AsQueryable();

            var isElevated = User.IsInRole("Administrator") || User.IsInRole("Manager");
            if (!isElevated)
            {
                var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (!string.IsNullOrEmpty(userId))
                {
                    q = q.Where(x => x.UploadedById == userId);
                }
                else
                {
                    q = q.Where(x => false);
                }
            }

            if (!string.IsNullOrWhiteSpace(Query))
            {
                q = q.Where(x => x.FileName.Contains(Query));
            }

            if (From.HasValue)
            {
                var fromDate = From.Value.Date;
                q = q.Where(x => x.UploadedAt >= fromDate);
            }

            if (To.HasValue)
            {
                var toDate = To.Value.Date.AddDays(1).AddTicks(-1);
                q = q.Where(x => x.UploadedAt <= toDate);
            }

            if (!string.IsNullOrWhiteSpace(UserFilter) && isElevated)
            {
                q = q.Where(x => x.UploadedByEmail.Contains(UserFilter));
            }

            var skip = (PageIndex - 1) * PageSize;
            var items = await q.OrderByDescending(x => x.UploadedAt).Skip(skip).Take(PageSize + 1).ToListAsync();

            HasMore = items.Count > PageSize;
            if (HasMore) items.RemoveAt(items.Count - 1);

            Files = items.Select(x => new FileItem
            {
                Id = x.Id,
                FileName = x.FileName,
                Path = x.Path,
                Extension = x.Extension,
                ContentType = x.ContentType,
                Size = x.Size,
                UploadedAt = x.UploadedAt,
                UploadedByEmail = x.UploadedByEmail,
                UploadedById = x.UploadedById
            }).ToList();
        }
    }
}
