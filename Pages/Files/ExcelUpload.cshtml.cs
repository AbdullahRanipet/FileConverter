using ClosedXML.Excel;
using FileConverter.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;

namespace FileConverter.Pages.Files
{
    [Authorize]
    public class ExcelUploadModel : PageModel
    {
        private readonly ApplicationDbContext _db;
        private readonly IWebHostEnvironment _env;
        private readonly UserManager<ApplicationUser> _userManager;

        public ExcelUploadModel(ApplicationDbContext db, IWebHostEnvironment env, UserManager<ApplicationUser> userManager)
        {
            _db = db;
            _env = env;
            _userManager = userManager;
        }

        public List<string> TemplateNames { get; set; } = new();

        [BindProperty]
        public string SelectedTemplate { get; set; }

        [BindProperty]
        public IFormFile ExcelFile { get; set; }

        public List<string> Columns { get; set; } = new();
        public List<Dictionary<string, string>> Rows { get; set; } = new();

        [BindProperty]
        public string ParsedJson { get; set; }

        // Mapping JSON: keys are logical target fields (e.g. PolicyNumber) values are column names
        [BindProperty]
        public string MappingJson { get; set; }

        // store id of uploaded file saved during Parse so Save can reuse it
        [BindProperty]
        public int? SavedUploadedFileId { get; set; }

        public string ErrorMessage { get; set; }
        public string SuccessMessage { get; set; }

        private static readonly string[] AllowedExtensions = new[] { ".xlsx", ".xls" };

        public void OnGet()
        {
            LoadTemplates();
        }

        private void LoadTemplates()
        {
            var templatesRoot = Path.Combine(_env.ContentRootPath, "wwwroot", "templates");
            if (!Directory.Exists(templatesRoot))
            {
                TemplateNames = new List<string> { "Other" };
                return;
            }

            var dirs = Directory.GetDirectories(templatesRoot).Select(Path.GetFileName).Where(n => !string.IsNullOrWhiteSpace(n)).ToList();
            TemplateNames = dirs.OrderBy(n => n).ToList();
            // ensure specific known templates are present (if templates are files rather than dirs)
            var files = Directory.GetFiles(templatesRoot).Select(Path.GetFileNameWithoutExtension).ToList();
            foreach (var f in files) if (!TemplateNames.Contains(f)) TemplateNames.Add(f);

            // add Other option which should not be saved to DB
            if (!TemplateNames.Contains("Other")) TemplateNames.Add("Other");

            // remove xmlprtemplate if present
            TemplateNames = TemplateNames.Where(t => !string.Equals(t, "xmlprtemplate", StringComparison.OrdinalIgnoreCase)).ToList();
        }

        public async Task<IActionResult> OnPostParseAsync()
        {
            LoadTemplates();

            if (ExcelFile == null || ExcelFile.Length == 0)
            {
                ErrorMessage = "No file selected.";
                return Page();
            }

            var ext = Path.GetExtension(ExcelFile.FileName).ToLowerInvariant();
            if (!AllowedExtensions.Contains(ext))
            {
                ErrorMessage = "Unsupported file extension.";
                return Page();
            }

            try
            {
                // save uploaded file to disk and create UploadedFile record now so Save can reference it
                var uploads = Path.Combine(_env.ContentRootPath, "wwwroot", "uploads");
                if (!Directory.Exists(uploads)) Directory.CreateDirectory(uploads);
                var fileName = Path.GetFileName(ExcelFile.FileName);
                var unique = Guid.NewGuid().ToString();
                var filePath = Path.Combine(uploads, unique + "_" + fileName);
                using (var stream = System.IO.File.Create(filePath))
                {
                    await ExcelFile.CopyToAsync(stream);
                }

                var fileEntry = new UploadedFile
                {
                    FileName = fileName,
                    Extension = Path.GetExtension(fileName),
                    ContentType = ExcelFile.ContentType,
                    Size = ExcelFile.Length,
                    Path = "/uploads/" + Path.GetFileName(filePath),
                    UploadedAt = TimeUtils.NowAbuDhabi(),
                    TypeName = SelectedTemplate
                };

                try
                {
                    if (User?.Identity?.IsAuthenticated == true && _userManager != null)
                    {
                        var user = await _userManager.GetUserAsync(User);
                        if (user != null)
                        {
                            fileEntry.UploadedById = user.Id;
                            fileEntry.UploadedByEmail = user.Email ?? User.Identity?.Name;
                        }
                        else
                        {
                            fileEntry.UploadedById = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
                            fileEntry.UploadedByEmail = User.Identity?.Name;
                        }
                    }
                    else
                    {
                        fileEntry.UploadedById = User?.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
                        fileEntry.UploadedByEmail = User?.Identity?.Name;
                    }
                }
                catch { }

                _db.UploadedFiles.Add(fileEntry);
                await _db.SaveChangesAsync();
                SavedUploadedFileId = fileEntry.Id;

                // parse file contents for preview
                using var ms = new MemoryStream();
                ExcelFile.OpenReadStream().Position = 0; // ensure stream at start
                await ExcelFile.CopyToAsync(ms);
                ms.Position = 0;

                using var wb = new XLWorkbook(ms);
                var ws = wb.Worksheets.First();

                // assume first row is header
                var headerRow = ws.FirstRowUsed();
                if (headerRow == null)
                {
                    ErrorMessage = "Worksheet has no data.";
                    return Page();
                }

                var headerCells = headerRow.CellsUsed().ToList();
                Columns = headerCells.Select(c => c.GetString().Trim()).Where(s => !string.IsNullOrEmpty(s)).ToList();

                // read data rows
                var dataRows = new List<Dictionary<string, string>>();
                foreach (var row in ws.RowsUsed().Skip(1))
                {
                    var dict = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                    int i = 0;
                    foreach (var cell in row.Cells(1, Columns.Count))
                    {
                        var key = Columns.ElementAtOrDefault(i) ?? ("Column" + (i + 1));
                        dict[key] = cell.GetValue<string>()?.Trim();
                        i++;
                    }
                    // if at least one cell has value, add
                    if (dict.Values.Any(v => !string.IsNullOrEmpty(v))) dataRows.Add(dict);
                }

                Rows = dataRows;
                ParsedJson = JsonSerializer.Serialize(Rows);

                // prepare default mappings for known templates (unchanged)
                if (SelectedTemplate == "SDPolicy")
                {
                    var defaultMappings = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                    var logical = new[] { "PolicyNumber", "PolicyType", "PolicyOwnerType", "PolicyOwnerName", "PolicyOwnerID", "PlanName", "PolicyIssueDate", "PolicyStartDate", "PolicyExpiryDate" };
                    foreach (var l in logical)
                    {
                        var found = Columns.FirstOrDefault(c => string.Equals(c, l, StringComparison.OrdinalIgnoreCase));
                        if (found == null)
                        {
                            found = Columns.FirstOrDefault(c => string.Equals(Normalize(c), Normalize(l), StringComparison.OrdinalIgnoreCase));
                        }
                        if (found == null)
                        {
                            found = Columns.FirstOrDefault(c => c.IndexOf(l.Replace("Policy", ""), StringComparison.OrdinalIgnoreCase) >= 0 && l.StartsWith("Policy") == false);
                        }
                        defaultMappings[l] = found ?? string.Empty;
                    }

                    MappingJson = JsonSerializer.Serialize(defaultMappings);
                }
            }
            catch (Exception ex)
            {
                ErrorMessage = "Failed to parse Excel file: " + ex.Message;
                return Page();
            }

            return Page();
        }

        public async Task<IActionResult> OnPostSaveAsync()
        {
            LoadTemplates();

            if (string.IsNullOrWhiteSpace(SelectedTemplate))
            {
                ErrorMessage = "Select a template type.";
                return Page();
            }

            // do not persist if Other
            if (SelectedTemplate == "Other")
            {
                SuccessMessage = "Parsed data displayed (Other). No database records were created.";
                return Page();
            }

            if (string.IsNullOrWhiteSpace(ParsedJson))
            {
                ErrorMessage = "No parsed data to save. Please parse the file first.";
                return Page();
            }

            List<Dictionary<string, string>> parsedRows;
            try
            {
                parsedRows = JsonSerializer.Deserialize<List<Dictionary<string, string>>>(ParsedJson) ?? new();
            }
            catch
            {
                ErrorMessage = "Failed to read parsed data.";
                return Page();
            }

            // read mappings if any
            Dictionary<string, string> mappings = new(StringComparer.OrdinalIgnoreCase);
            if (!string.IsNullOrWhiteSpace(MappingJson))
            {
                try
                {
                    mappings = JsonSerializer.Deserialize<Dictionary<string, string>>(MappingJson) ?? new();
                }
                catch { }
            }

            // server-side validation for required mapping when SDPolicy
            if (SelectedTemplate == "SDPolicy")
            {
                if (!mappings.TryGetValue("PolicyNumber", out var policyCol) || string.IsNullOrWhiteSpace(policyCol))
                {
                    ErrorMessage = "Saving SDPolicy requires mapping: PolicyNumber must be mapped to a column.";
                    return Page();
                }
            }

            // determine fileEntryId: prefer newly uploaded file in this Save request, otherwise use SavedUploadedFileId from Parse
            int? fileEntryId = null;
            if (ExcelFile != null && ExcelFile.Length > 0)
            {
                // save file fresh (user re-uploaded)
                var uploads = Path.Combine(_env.ContentRootPath, "wwwroot", "uploads");
                if (!Directory.Exists(uploads)) Directory.CreateDirectory(uploads);
                var fileName = Path.GetFileName(ExcelFile.FileName);
                var unique = Guid.NewGuid().ToString();
                var filePath = Path.Combine(uploads, unique + "_" + fileName);
                using (var stream = System.IO.File.Create(filePath))
                {
                    await ExcelFile.CopyToAsync(stream);
                }

                var fileEntry = new UploadedFile
                {
                    FileName = fileName,
                    Extension = Path.GetExtension(fileName),
                    ContentType = ExcelFile.ContentType,
                    Size = ExcelFile.Length,
                    Path = "/uploads/" + Path.GetFileName(filePath),
                    UploadedAt = TimeUtils.NowAbuDhabi(),
                    TypeName = SelectedTemplate
                };

                try
                {
                    if (User?.Identity?.IsAuthenticated == true && _userManager != null)
                    {
                        var user = await _userManager.GetUserAsync(User);
                        if (user != null)
                        {
                            fileEntry.UploadedById = user.Id;
                            fileEntry.UploadedByEmail = user.Email ?? User.Identity?.Name;
                        }
                        else
                        {
                            fileEntry.UploadedById = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
                            fileEntry.UploadedByEmail = User.Identity?.Name;
                        }
                    }
                    else
                    {
                        fileEntry.UploadedById = User?.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
                        fileEntry.UploadedByEmail = User?.Identity?.Name;
                    }
                }
                catch { }

                _db.UploadedFiles.Add(fileEntry);
                await _db.SaveChangesAsync();
                fileEntryId = fileEntry.Id;
            }
            else if (SavedUploadedFileId.HasValue)
            {
                fileEntryId = SavedUploadedFileId;
            }

            // save template-specific records (unchanged, use fileEntryId when creating policies/members)
            if (SelectedTemplate == "SDPolicy")
            {
                foreach (var group in parsedRows.GroupBy(r => GetMappedValue(r, mappings, "PolicyNumber") ?? string.Empty))
                {
                    var policyNumber = group.Key;
                    if (string.IsNullOrEmpty(policyNumber)) continue;

                    var first = group.First();

                    // check if policy already exists
                    var existingPolicy = await _db.Policies.FirstOrDefaultAsync(p => p.PolicyNumber == policyNumber);
                    int policyIdToUse;
                    if (existingPolicy != null)
                    {
                        policyIdToUse = existingPolicy.Id;
                    }
                    else
                    {
                        var policy = new Policy
                        {
                            PolicyNumber = policyNumber,
                            PolicyType = GetMappedValue(first, mappings, "PolicyType"),
                            PolicyOwnerType = GetMappedValue(first, mappings, "PolicyOwnerType"),
                            PolicyOwnerName = GetMappedValue(first, mappings, "PolicyOwnerName"),
                            PolicyOwnerID = GetMappedValue(first, mappings, "PolicyOwnerID"),
                            PlanName = GetMappedValue(first, mappings, "PlanName"),
                            UploadedFileId = fileEntryId
                        };

                        policy.PolicyIssueDate = TryParseDate(GetMappedValue(first, mappings, "PolicyIssueDate"));
                        policy.PolicyStartDate = TryParseDate(GetMappedValue(first, mappings, "PolicyStartDate"));
                        policy.PolicyExpiryDate = TryParseDate(GetMappedValue(first, mappings, "PolicyExpiryDate"));

                        _db.Policies.Add(policy);
                        await _db.SaveChangesAsync();
                        policyIdToUse = policy.Id;
                    }

                    // members
                    foreach (var row in group)
                    {
                        var member = new Member
                        {
                            PolicyId = policyIdToUse,
                            PolicyNumber = policyNumber,
                            MemberJson = JsonSerializer.Serialize(row),
                            UploadedFileId = fileEntryId,

                            FirstName = GetAnyMappedValue(row, mappings, "FirstName", new[] { "FirstName", "First Name", "GivenName" }),
                            LastName = GetAnyMappedValue(row, mappings, "LastName", new[] { "LastName", "Last Name", "FamilyName" }),
                            FirstNameEn = GetAnyMappedValue(row, mappings, "FirstNameEn", new[] { "FirstNameEn", "First Name En", "FirstNameEnglish" }),
                            LastNameEn = GetAnyMappedValue(row, mappings, "LastNameEn", new[] { "LastNameEn", "Last Name En", "LastNameEnglish" }),
                            BirthDate = TryParseDate(GetAnyMappedValue(row, mappings, "BirthDate", new[] { "BirthDate", "DateOfBirth", "DOB" })),
                            Gender = GetAnyMappedValue(row, mappings, "Gender", new[] { "Gender", "Sex" }),
                            Nationality = GetAnyMappedValue(row, mappings, "Nationality", new[] { "Nationality", "Country" }),
                            PassportNumber = GetAnyMappedValue(row, mappings, "PassportNumber", new[] { "PassportNumber", "Passport No", "Passport" }),
                            EmiratesIDNumber = GetAnyMappedValue(row, mappings, "EmiratesIDNumber", new[] { "EmiratesIDNumber", "Emirates ID", "EmiratesID" }),
                            ContactNumber = GetAnyMappedValue(row, mappings, "ContactNumber", new[] { "ContactNumber", "Mobile", "Phone" }) ?? string.Empty,

                            BirthCertNo = GetAnyMappedValue(row, mappings, "BirthCertNo", new[] { "BirthCertNo", "Birth Cert No", "BirthCertificate" }),
                            ClassName = GetAnyMappedValue(row, mappings, "ClassName", new[] { "ClassName", "Class" }),
                            EmiratesOfLivingCode = ParseNullableInt(GetAnyMappedValue(row, mappings, "EmiratesOfLivingCode", new[] { "EmiratesOfLivingCode", "EmiratesOfLiving", "LivingEmirates", "EmiratesLivingCode" })),
                            EmiratesOfVisaCode = ParseNullableInt(GetAnyMappedValue(row, mappings, "EmiratesOfVisaCode", new[] { "EmiratesOfVisaCode", "EmiratesOfVisa", "VisaEmirates", "EmiratesVisaCode" })),
                            FirstNameAr = GetAnyMappedValue(row, mappings, "FirstNameAr", new[] { "FirstNameAr", "First Name Ar", "GivenNameAr" }),
                            FullNameAr = GetAnyMappedValue(row, mappings, "FullNameAr", new[] { "FullNameAr", "Full Name Ar" }),
                            LastNameAr = GetAnyMappedValue(row, mappings, "LastNameAr", new[] { "LastNameAr", "Last Name Ar", "FamilyNameAr" }),
                            MaritalStatus = ParseNullableInt(GetAnyMappedValue(row, mappings, "MaritalStatus", new[] { "MaritalStatus", "Marital Status" })),
                            MembershipCardNo = GetAnyMappedValue(row, mappings, "MembershipCardNo", new[] { "MembershipCardNo", "Membership Card No", "CardNo" }),
                            MiddleNameAr = GetAnyMappedValue(row, mappings, "MiddleNameAr", new[] { "MiddleNameAr", "Middle Name Ar" }),
                            OccupationDesc = GetAnyMappedValue(row, mappings, "OccupationDesc", new[] { "OccupationDesc", "Occupation" }),
                            PolicyOwnerType = ParseNullableInt(GetMappedValue(row, mappings, "PolicyOwnerType")),
                            PolicyType = ParseNullableInt(GetMappedValue(row, mappings, "PolicyType")),
                            RelationWithSponsor = ParseNullableInt(GetAnyMappedValue(row, mappings, "RelationWithSponsor", new[] { "RelationWithSponsor", "Relation With Sponsor", "Relation" })),
                            SponsorIDNo = GetAnyMappedValue(row, mappings, "SponsorIDNo", new[] { "SponsorIDNo", "Sponsor ID No", "SponsorID" }),
                            SponsorIDType = GetAnyMappedValue(row, mappings, "SponsorIDType", new[] { "SponsorIDType", "Sponsor ID Type" }),
                            VisaFileNo = GetAnyMappedValue(row, mappings, "VisaFileNo", new[] { "VisaFileNo", "Visa File No", "VisaFile" }),

                            MemberType = ParseNullableInt(GetAnyMappedValue(row, mappings, "MemberType", new[] { "MemberType", "Type" }))
                        };

                        // fallback: if passport number still empty, look for any column name containing 'passport'
                        if (string.IsNullOrWhiteSpace(member.PassportNumber))
                        {
                            var anyPassport = row.FirstOrDefault(kvp => kvp.Key.IndexOf("passport", StringComparison.OrdinalIgnoreCase) >= 0).Value;
                            if (!string.IsNullOrWhiteSpace(anyPassport)) member.PassportNumber = anyPassport.Trim();
                        }

                        // fallback: if EmiratesIDNumber empty, search for likely column names
                        if (string.IsNullOrWhiteSpace(member.EmiratesIDNumber))
                        {
                            var anyEid = row.FirstOrDefault(kvp => kvp.Key.IndexOf("emirate", StringComparison.OrdinalIgnoreCase) >= 0 || kvp.Key.IndexOf("eid", StringComparison.OrdinalIgnoreCase) >= 0).Value;
                            if (!string.IsNullOrWhiteSpace(anyEid)) member.EmiratesIDNumber = anyEid.Trim();
                        }

                        _db.Members.Add(member);
                    }

                    await _db.SaveChangesAsync();
                }

                SuccessMessage = "SDPolicy records saved.";
            }
            else
            {
                // generic: save member rows as Member entries with MemberJson
                foreach (var row in parsedRows)
                {
                    var member = new Member
                    {
                        PolicyNumber = GetFirstMatchingValue(row, new[] { "PolicyNumber", "Policy Number", "Policy_No", "PolicyNo", "Policy" }) ?? string.Empty,
                        MemberJson = JsonSerializer.Serialize(row),
                        UploadedFileId = fileEntryId,
                        FirstName = GetAnyMappedValue(row, mappings, "FirstName", new[] { "FirstName", "First Name", "GivenName" }),
                        LastName = GetAnyMappedValue(row, mappings, "LastName", new[] { "LastName", "Last Name", "FamilyName" }),
                        PassportNumber = GetAnyMappedValue(row, mappings, "PassportNumber", new[] { "PassportNumber", "Passport No", "Passport" }),
                        EmiratesIDNumber = GetAnyMappedValue(row, mappings, "EmiratesIDNumber", new[] { "EmiratesIDNumber", "Emirates ID", "EmiratesID" }),
                        ContactNumber = GetAnyMappedValue(row, mappings, "ContactNumber", new[] { "ContactNumber", "Mobile", "Phone" }) ?? string.Empty,

                        // additional mapped fields
                        BirthCertNo = GetAnyMappedValue(row, mappings, "BirthCertNo", new[] { "BirthCertNo", "Birth Cert No", "BirthCertificate" }),
                        ClassName = GetAnyMappedValue(row, mappings, "ClassName", new[] { "ClassName", "Class" }),
                        EmiratesOfLivingCode = ParseNullableInt(GetAnyMappedValue(row, mappings, "EmiratesOfLivingCode", new[] { "EmiratesOfLivingCode", "EmiratesOfLiving", "LivingEmirates", "EmiratesLivingCode" })),
                        EmiratesOfVisaCode = ParseNullableInt(GetAnyMappedValue(row, mappings, "EmiratesOfVisaCode", new[] { "EmiratesOfVisaCode", "EmiratesOfVisa", "VisaEmirates", "EmiratesVisaCode" })),
                        FirstNameAr = GetAnyMappedValue(row, mappings, "FirstNameAr", new[] { "FirstNameAr", "First Name Ar", "GivenNameAr" }),
                        FullNameAr = GetAnyMappedValue(row, mappings, "FullNameAr", new[] { "FullNameAr", "Full Name Ar" }),
                        LastNameAr = GetAnyMappedValue(row, mappings, "LastNameAr", new[] { "LastNameAr", "Last Name Ar", "FamilyNameAr" }),
                        MaritalStatus = ParseNullableInt(GetAnyMappedValue(row, mappings, "MaritalStatus", new[] { "MaritalStatus", "Marital Status" })),
                        MembershipCardNo = GetAnyMappedValue(row, mappings, "MembershipCardNo", new[] { "MembershipCardNo", "Membership Card No", "CardNo" }),
                        MiddleNameAr = GetAnyMappedValue(row, mappings, "MiddleNameAr", new[] { "MiddleNameAr", "Middle Name Ar" }),
                        OccupationDesc = GetAnyMappedValue(row, mappings, "OccupationDesc", new[] { "OccupationDesc", "Occupation" }),
                        PolicyOwnerType = ParseNullableInt(GetAnyMappedValue(row, mappings, "PolicyOwnerType", new[] { "PolicyOwnerType", "Policy Owner Type" })),
                        PolicyType = ParseNullableInt(GetAnyMappedValue(row, mappings, "PolicyType", new[] { "PolicyType", "Policy Type" })),
                        RelationWithSponsor = ParseNullableInt(GetAnyMappedValue(row, mappings, "RelationWithSponsor", new[] { "RelationWithSponsor", "Relation With Sponsor", "Relation" })),
                        SponsorIDNo = GetAnyMappedValue(row, mappings, "SponsorIDNo", new[] { "SponsorIDNo", "Sponsor ID No", "SponsorID" }),
                        SponsorIDType = GetAnyMappedValue(row, mappings, "SponsorIDType", new[] { "SponsorIDType", "Sponsor ID Type" }),
                        VisaFileNo = GetAnyMappedValue(row, mappings, "VisaFileNo", new[] { "VisaFileNo", "Visa File No", "VisaFile" }),

                        MemberType = ParseNullableInt(GetAnyMappedValue(row, mappings, "MemberType", new[] { "MemberType", "Type" }))
                    };

                    if (string.IsNullOrWhiteSpace(member.PassportNumber))
                    {
                        var anyPassport = row.FirstOrDefault(kvp => kvp.Key.IndexOf("passport", StringComparison.OrdinalIgnoreCase) >= 0).Value;
                        if (!string.IsNullOrWhiteSpace(anyPassport)) member.PassportNumber = anyPassport.Trim();
                    }

                    _db.Members.Add(member);
                }
                await _db.SaveChangesAsync();
                SuccessMessage = "Parsed rows saved as generic Members.";
            }

            return Page();
        }

        private static string GetValue(Dictionary<string, string> row, string key)
        {
            if (row == null) return null;
            if (row.TryGetValue(key, out var v)) return v;
            // try case-insensitive
            var found = row.FirstOrDefault(kvp => string.Equals(kvp.Key, key, StringComparison.OrdinalIgnoreCase));
            return found.Value;
        }

        private static string GetFirstMatchingValue(Dictionary<string, string> row, string[] candidates)
        {
            foreach (var c in candidates)
            {
                var v = GetValue(row, c);
                if (!string.IsNullOrEmpty(v)) return v;
            }
            // fallback: try any column named like policy
            var any = row.FirstOrDefault(kvp => kvp.Key.IndexOf("policy", StringComparison.OrdinalIgnoreCase) >= 0);
            if (!string.IsNullOrEmpty(any.Value)) return any.Value;
            return null;
        }

        private static string GetMappedValue(Dictionary<string, string> row, Dictionary<string, string> mappings, string logicalKey)
        {
            if (mappings != null && mappings.TryGetValue(logicalKey, out var col) && !string.IsNullOrWhiteSpace(col))
            {
                if (row.TryGetValue(col, out var v)) return v;
                // try case-insensitive match
                var found = row.FirstOrDefault(kvp => string.Equals(kvp.Key, col, StringComparison.OrdinalIgnoreCase));
                return found.Value;
            }
            // fallback to direct logicalKey column
            return GetValue(row, logicalKey);
        }

        private static string GetAnyMappedValue(Dictionary<string, string> row, Dictionary<string, string> mappings, string logicalKey, string[] candidates)
        {
            // try explicit mapping first
            var v = GetMappedValue(row, mappings, logicalKey);
            if (!string.IsNullOrEmpty(v)) return v;

            // try candidates
            foreach (var c in candidates)
            {
                var vv = GetValue(row, c);
                if (!string.IsNullOrEmpty(vv)) return vv;
            }

            // try any column with similar name
            var any = row.FirstOrDefault(kvp => kvp.Key.IndexOf(Normalize(logicalKey), StringComparison.OrdinalIgnoreCase) >= 0);
            if (!string.IsNullOrEmpty(any.Value)) return any.Value;

            return null;
        }

        private static DateTime? TryParseDate(string s)
        {
            if (string.IsNullOrWhiteSpace(s)) return null;
            if (DateTime.TryParse(s, out var dt)) return dt;
            // try parse Excel serial number
            if (double.TryParse(s, out var dbl))
            {
                try
                {
                    var baseDate = new DateTime(1899, 12, 30);
                    return baseDate.AddDays(dbl);
                }
                catch { }
            }
            return null;
        }

        private static string Normalize(string s)
        {
            if (string.IsNullOrEmpty(s)) return s;
            return new string(s.Where(c => !char.IsWhiteSpace(c) && c != '_' && c != '-').ToArray());
        }

        private static int? ParseNullableInt(string s)
        {
            if (string.IsNullOrWhiteSpace(s)) return null;
            if (int.TryParse(s, out var v)) return v;
            // try remove non-digits
            var digits = new string(s.Where(c => char.IsDigit(c) || c == '-').ToArray());
            if (int.TryParse(digits, out var v2)) return v2;
            return null;
        }
    }
}
