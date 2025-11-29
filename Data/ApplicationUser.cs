using Microsoft.AspNetCore.Identity;

namespace FileConverter.Data
{
    public class ApplicationUser : IdentityUser
    {
        public DateTime CreatedAt { get; set; }
        public string? FullName { get; set; }
    }
}
