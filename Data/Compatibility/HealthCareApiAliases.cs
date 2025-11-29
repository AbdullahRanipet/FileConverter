using System;
using Microsoft.EntityFrameworkCore;
using FileConverter.Data;

namespace HealthCareAPI.Data
{
    // Compatibility shims for any generated code that references the old project namespace.
    public class ApplicationDbContext : FileConverter.Data.ApplicationDbContext
    {
        public ApplicationDbContext(DbContextOptions<FileConverter.Data.ApplicationDbContext> options)
            : base(options)
        {
        }
    }

    public class ApplicationUser : FileConverter.Data.ApplicationUser { }
    public class UploadedFile : FileConverter.Data.UploadedFile { }
    public class PersonRecord : FileConverter.Data.PersonRecord { }
    public class AdminAudit : FileConverter.Data.AdminAudit { }
    public class Policy : FileConverter.Data.Policy { }
    public class Member : FileConverter.Data.Member { }
}
