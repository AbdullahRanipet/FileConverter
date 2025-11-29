using FileConverter.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace FileConverter.Pages.Files
{
    [Authorize]
    public class PoliciesListModel : PageModel
    {
        private readonly ApplicationDbContext _db;
        public PoliciesListModel(ApplicationDbContext db)
        {
            _db = db;
        }

        public class Item
        {
            public int Id { get; set; }
            public string PolicyNumber { get; set; }
            public string PolicyOwnerName { get; set; }
            public string PlanName { get; set; }
            public DateTime? Start { get; set; }
            public DateTime? Expiry { get; set; }
            public string UploadedBy { get; set; }
            public string UploadedById { get; set; }
            public string UploadedFileName { get; set; }
            public string UploadedFilePath { get; set; }
            public int MembersCount { get; set; }
        }

        public List<Item> Policies { get; set; } = new();

        public int PageIndex { get; set; } = 1;
        public int PageSize { get; set; } = 20;
        public bool HasMore { get; set; }

        public string Search { get; set; }
        public bool IsElevated { get; set; }

        public async Task OnGetAsync(int pageIndex = 1, string search = null)
        {
            PageIndex = pageIndex;
            Search = search;

            var q = _db.Policies.Include(p => p.UploadedFile).Include(p => p.Members).AsNoTracking();

            // role-based filtering: managers and administrators see all, others see only their uploads
            IsElevated = User.IsInRole("Administrator") || User.IsInRole("Manager");
            if (!IsElevated)
            {
                var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (!string.IsNullOrEmpty(userId))
                {
                    q = q.Where(p => p.UploadedFile != null && p.UploadedFile.UploadedById == userId);
                }
                else
                {
                    // if user id not available, show none
                    q = q.Where(p => false);
                }
            }

            if (!string.IsNullOrWhiteSpace(search))
            {
                q = q.Where(p => p.PolicyNumber.Contains(search) || p.PolicyOwnerName.Contains(search) || p.PlanName.Contains(search));
            }

            var skip = (PageIndex - 1) * PageSize;
            var items = await q.OrderByDescending(p => p.Id).Skip(skip).Take(PageSize + 1).ToListAsync();
            HasMore = items.Count > PageSize;
            if (HasMore) items.RemoveAt(items.Count - 1);

            // map to view model
            foreach (var p in items)
            {
                Policies.Add(new Item
                {
                    Id = p.Id,
                    PolicyNumber = p.PolicyNumber,
                    PolicyOwnerName = p.PolicyOwnerName,
                    PlanName = p.PlanName,
                    Start = p.PolicyStartDate,
                    Expiry = p.PolicyExpiryDate,
                    UploadedBy = p.UploadedFile?.UploadedByEmail,
                    UploadedById = p.UploadedFile?.UploadedById,
                    UploadedFileName = p.UploadedFile?.FileName,
                    UploadedFilePath = p.UploadedFile?.Path,
                    MembersCount = p.Members?.Count ?? 0
                });
            }
        }
    }
}
