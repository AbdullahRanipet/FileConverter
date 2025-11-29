using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;

namespace FileConverter.Data
{
    public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        public DbSet<UploadedFile> UploadedFiles { get; set; }
        public DbSet<AdminAudit> AdminAudits { get; set; }
        public DbSet<PersonRecord> PersonRecords { get; set; }

        // New DbSets for Excel templates
        public DbSet<Policy> Policies { get; set; }
        public DbSet<Member> Members { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Ensure CreatedAt has default value for ApplicationUser (Abu Dhabi = UTC+4)
            modelBuilder.Entity<ApplicationUser>(b =>
            {
                b.Property(u => u.CreatedAt).HasDefaultValueSql("DATEADD(hour, 4, GETUTCDATE())");
            });

            // Indexes to improve search performance
            modelBuilder.Entity<PersonRecord>(b =>
            {
                b.HasIndex(p => p.TransactionDate).HasDatabaseName("IX_PersonRecords_TransactionDate");
                b.HasIndex(p => p.UnifiedNumber).HasDatabaseName("IX_PersonRecords_UnifiedNumber");
                b.HasIndex(p => p.FirstName).HasDatabaseName("IX_PersonRecords_FirstName");
                b.HasIndex(p => p.LastNameEn).HasDatabaseName("IX_PersonRecords_LastNameEn");
                b.HasIndex(p => p.PassportNumber).HasDatabaseName("IX_PersonRecords_PassportNumber");
                b.HasIndex(p => p.EmiratesIDNumber).HasDatabaseName("IX_PersonRecords_EmiratesIDNumber");
            });

            // Policy indexes and relationships
            modelBuilder.Entity<Policy>(b =>
            {
                b.HasIndex(p => p.PolicyNumber).HasDatabaseName("IX_Policies_PolicyNumber");
                b.HasIndex(p => p.UploadedFileId).HasDatabaseName("IX_Policies_UploadedFileId");
                b.HasMany(p => p.Members).WithOne(m => m.Policy).HasForeignKey(m => m.PolicyId).OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<Member>(b =>
            {
                b.HasIndex(m => m.PolicyNumber).HasDatabaseName("IX_Members_PolicyNumber");
                b.HasIndex(m => m.UploadedFileId).HasDatabaseName("IX_Members_UploadedFileId");
                // add indexes on common member columns
                b.HasIndex(m => m.FirstName).HasDatabaseName("IX_Members_FirstName");
                b.HasIndex(m => m.LastName).HasDatabaseName("IX_Members_LastName");
                b.HasIndex(m => m.PassportNumber).HasDatabaseName("IX_Members_PassportNumber");
                b.HasIndex(m => m.EmiratesIDNumber).HasDatabaseName("IX_Members_EmiratesIDNumber");
                // additional lookup indexes
                b.HasIndex(m => m.ContactNumber).HasDatabaseName("IX_Members_ContactNumber");
                b.HasIndex(m => m.Nationality).HasDatabaseName("IX_Members_Nationality");
                // new indexes for sponsor or card may be added later
            });
        }
    }

    public class UploadedFile
    {
        public int Id { get; set; }
        public string FileName { get; set; }
        public string Extension { get; set; }
        public string ContentType { get; set; }
        public long Size { get; set; }
        public string Path { get; set; }
        public DateTime UploadedAt { get; set; }

        // New: store uploader information
        public string UploadedById { get; set; }
        public string UploadedByEmail { get; set; }

        // Optional type name (template name) selected at upload
        public string TypeName { get; set; }
    }

    // Stores individual Person entries parsed from the XML template
    public class PersonRecord
    {
        public int Id { get; set; }

        // link to the uploaded file record (the XML file)
        public int UploadedFileId { get; set; }
        public UploadedFile UploadedFile { get; set; }

        public DateTime? TransactionDate { get; set; }

        // basic fields from template (nullable to allow migration without defaults)
        public string? UnifiedNumber { get; set; }
        public string? FirstName { get; set; }
        public string? FirstNameEn { get; set; }
        public string? MiddleNameEn { get; set; }
        public string? LastNameEn { get; set; }
        public string? FirstNameAr { get; set; }
        public string? MiddleNameAr { get; set; }
        public string? LastNameAr { get; set; }
        public string? ContactNumber { get; set; }
        public string? BirthDate { get; set; }
        public string? Gender { get; set; }
        public string? Nationality { get; set; }
        public string? NationalityCode { get; set; }
        public string? City { get; set; }
        public string? CityCode { get; set; }
        public string? PassportNumber { get; set; }
        public string? EmiratesIDNumber { get; set; }
        public string? SponsorNumber { get; set; }
        public string? SponsorNameEn { get; set; }
        public string? SponsorNameAr { get; set; }

        // Member/Contract may repeat; store JSON representation to preserve all details
        public string? MemberJson { get; set; }

        // store raw XML for the person element to ensure no data loss
        public string? RawXml { get; set; }
    }

    public class AdminAudit
    {
        public int Id { get; set; }
        public string AdminId { get; set; }
        public string AdminEmail { get; set; }
        public string Action { get; set; }
        public string TargetUserId { get; set; }
        public string TargetUserEmail { get; set; }
        public string Details { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    // New: Policy entity for SDPolicy template
    public class Policy
    {
        public int Id { get; set; }
        public string PolicyNumber { get; set; }
        public string PolicyType { get; set; }
        public string PolicyOwnerType { get; set; }
        public string PolicyOwnerName { get; set; }
        public string PolicyOwnerID { get; set; }
        public string PlanName { get; set; }
        public DateTime? PolicyIssueDate { get; set; }
        public DateTime? PolicyStartDate { get; set; }
        public DateTime? PolicyExpiryDate { get; set; }

        public int? UploadedFileId { get; set; }
        public UploadedFile UploadedFile { get; set; }

        public List<Member> Members { get; set; } = new();
    }

    // New: Members entity that holds member rows and references policy
    public class Member
    {
        public int Id { get; set; }

        // reference by id/number
        public int? PolicyId { get; set; }
        public Policy Policy { get; set; }
        public string PolicyNumber { get; set; }

        // policy-related fields (as integers where requested)
        [Range(0, int.MaxValue)]
        public int? PolicyType { get; set; }
        [Range(0, int.MaxValue)]
        public int? PolicyOwnerType { get; set; }

        // explicit member columns (split from MemberJson)
        [MaxLength(200)]
        [StringLength(200)]
        public string? FirstName { get; set; }
        [MaxLength(200)]
        [StringLength(200)]
        public string? LastName { get; set; }
        [MaxLength(200)]
        [StringLength(200)]
        public string? FirstNameEn { get; set; }
        [MaxLength(200)]
        [StringLength(200)]
        public string? LastNameEn { get; set; }

        // Arabic names
        [MaxLength(300)]
        [StringLength(300)]
        public string? FullNameAr { get; set; }
        [MaxLength(200)]
        [StringLength(200)]
        public string? FirstNameAr { get; set; }
        [MaxLength(200)]
        [StringLength(200)]
        public string? MiddleNameAr { get; set; }
        [MaxLength(200)]
        [StringLength(200)]
        public string? LastNameAr { get; set; }

        public DateTime? BirthDate { get; set; }
        [MaxLength(50)]
        [StringLength(50)]
        public string? Gender { get; set; }
        [MaxLength(100)]
        [StringLength(100)]
        public string? Nationality { get; set; }
        [MaxLength(100)]
        [StringLength(100)]
        public string? PassportNumber { get; set; }
        [MaxLength(100)]
        [StringLength(100)]
        public string? EmiratesIDNumber { get; set; }
        [MaxLength(50)]
        [StringLength(50)]
        [DataType(DataType.PhoneNumber)]
        [Phone]
        public string? ContactNumber { get; set; }

        // new nullable columns
        [MaxLength(100)]
        [StringLength(100)]
        public string? VisaFileNo { get; set; }
        [MaxLength(100)]
        [StringLength(100)]
        public string? BirthCertNo { get; set; }

        // marital status and relation codes as integers
        [Range(0, int.MaxValue)]
        public int? MaritalStatus { get; set; }
        [Range(0, int.MaxValue)]
        public int? RelationWithSponsor { get; set; }

        // MemberType as integer (replaces previous string column)
        [Range(0, int.MaxValue)]
        public int? MemberType { get; set; }

        // Sponsor and membership details
        [MaxLength(100)]
        [StringLength(100)]
        public string? SponsorIDNo { get; set; }
        [MaxLength(50)]
        [StringLength(50)]
        public string? SponsorIDType { get; set; }
        [MaxLength(100)]
        [StringLength(100)]
        public string? MembershipCardNo { get; set; }
        [MaxLength(100)]
        [StringLength(100)]
        public string? ClassName { get; set; }
        [MaxLength(250)]
        [StringLength(250)]
        public string? OccupationDesc { get; set; }

        // emirates codes as integers
        [Range(0, int.MaxValue)]
        public int? EmiratesOfVisaCode { get; set; }
        [Range(0, int.MaxValue)]
        public int? EmiratesOfLivingCode { get; set; }

        // keep raw JSON for completeness
        public string? MemberJson { get; set; }

        public int? UploadedFileId { get; set; }
        public UploadedFile? UploadedFile { get; set; }
    }
}
