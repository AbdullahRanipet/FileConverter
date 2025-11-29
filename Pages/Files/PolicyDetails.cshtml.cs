using FileConverter.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace FileConverter.Pages.Files
{
    [Authorize]
    public class PolicyDetailsModel : PageModel
    {
        private readonly ApplicationDbContext _db;
        public PolicyDetailsModel(ApplicationDbContext db)
        {
            _db = db;
        }

        public Policy Policy { get; set; }
        public List<Member> Members { get; set; } = new();

        public async Task OnGetAsync(int id)
        {
            Policy = await _db.Policies.Include(p => p.UploadedFile).FirstOrDefaultAsync(p => p.Id == id);
            if (Policy != null)
            {
                Members = await _db.Members.Include(m => m.UploadedFile).Where(m => m.PolicyId == Policy.Id).ToListAsync();
            }
        }
    }
}
