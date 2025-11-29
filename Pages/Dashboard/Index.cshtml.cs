using FileConverter.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace FileConverter.Pages.Dashboard
{
    [Authorize]
    public class IndexModel : PageModel
    {
        private readonly ApplicationDbContext _db;
        public IndexModel(ApplicationDbContext db)
        {
            _db = db;
        }

        public int TotalUploads { get; set; }
        public int PoliciesCount { get; set; }
        public int MembersCount { get; set; }
        public string LatestUploadFileName { get; set; }

        public List<(string Date, int Count)> UploadsByDate { get; set; } = new();

        public async Task OnGetAsync()
        {
            TotalUploads = await _db.UploadedFiles.CountAsync();
            PoliciesCount = await _db.Policies.CountAsync();
            MembersCount = await _db.Members.CountAsync();
            var latest = await _db.UploadedFiles.OrderByDescending(u => u.UploadedAt).FirstOrDefaultAsync();
            LatestUploadFileName = latest?.FileName ?? "-";

            // last 7 days
            var today = DateTime.UtcNow.Date;
            var from = today.AddDays(-6);
            var data = await _db.UploadedFiles
                .Where(u => u.UploadedAt >= from)
                .AsNoTracking()
                .GroupBy(u => u.UploadedAt.Date)
                .Select(g => new { Date = g.Key, Count = g.Count() })
                .ToListAsync();

            for (int i = 0; i < 7; i++)
            {
                var d = from.AddDays(i);
                var found = data.FirstOrDefault(x => x.Date == d);
                UploadsByDate.Add((d.ToString("yyyy-MM-dd"), found?.Count ?? 0));
            }
        }
    }
}
