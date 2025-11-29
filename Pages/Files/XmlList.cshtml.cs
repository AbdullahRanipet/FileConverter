using FileConverter.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace FileConverter.Pages.Files
{
    [Authorize]
    public class XmlListModel : PageModel
    {
        private readonly ApplicationDbContext _db;

        public List<PersonRecord> Records { get; set; } = new();

        [BindProperty(SupportsGet = true)]
        public DateTime? From { get; set; }
        [BindProperty(SupportsGet = true)]
        public DateTime? To { get; set; }
        [BindProperty(SupportsGet = true)]
        public string UnifiedNumber { get; set; }
        [BindProperty(SupportsGet = true)]
        public string FirstName { get; set; }
        [BindProperty(SupportsGet = true)]
        public string LastNameEn { get; set; }
        [BindProperty(SupportsGet = true)]
        public string PassportNumber { get; set; }
        [BindProperty(SupportsGet = true)]
        public string EmiratesIDNumber { get; set; }

        [BindProperty(SupportsGet = true)]
        public int PageIndex { get; set; } = 1;
        public int PageSize { get; set; } = 20;
        public bool HasMore { get; set; }

        public XmlListModel(ApplicationDbContext db)
        {
            _db = db;
        }

        public async Task OnGetAsync()
        {
            var q = _db.PersonRecords.Include(x => x.UploadedFile).AsNoTracking().AsQueryable();

            if (From.HasValue)
            {
                q = q.Where(x => x.TransactionDate >= From.Value.Date);
            }
            if (To.HasValue)
            {
                q = q.Where(x => x.TransactionDate <= To.Value.Date.AddDays(1).AddTicks(-1));
            }
            if (!string.IsNullOrWhiteSpace(UnifiedNumber)) q = q.Where(x => EF.Functions.Like(x.UnifiedNumber ?? string.Empty, "%" + UnifiedNumber + "%"));
            if (!string.IsNullOrWhiteSpace(FirstName)) q = q.Where(x => EF.Functions.Like(x.FirstName ?? string.Empty, "%" + FirstName + "%"));
            if (!string.IsNullOrWhiteSpace(LastNameEn)) q = q.Where(x => EF.Functions.Like(x.LastNameEn ?? string.Empty, "%" + LastNameEn + "%"));
            if (!string.IsNullOrWhiteSpace(PassportNumber)) q = q.Where(x => EF.Functions.Like(x.PassportNumber ?? string.Empty, "%" + PassportNumber + "%"));
            if (!string.IsNullOrWhiteSpace(EmiratesIDNumber)) q = q.Where(x => EF.Functions.Like(x.EmiratesIDNumber ?? string.Empty, "%" + EmiratesIDNumber + "%"));

            var skip = (PageIndex - 1) * PageSize;
            var items = await q.OrderByDescending(x => x.Id).Skip(skip).Take(PageSize + 1).ToListAsync();

            HasMore = items.Count > PageSize;
            if (HasMore) items.RemoveAt(items.Count - 1);

            Records = items;
        }
    }
}
