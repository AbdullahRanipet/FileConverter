using ClosedXML.Excel;
using FileConverter.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using System.Data;
using System.Text;
using System.Text.Json;
using System.Xml;
using System.Xml.Linq;

namespace FileConverter.Pages.Files
{
    [Authorize]
    public class XmlUploadModel : PageModel
    {
        private readonly ApplicationDbContext _db;
        private readonly IWebHostEnvironment _env;
        private readonly UserManager<ApplicationUser> _userManager;

        [BindProperty]
        public IFormFile File { get; set; }

        [BindProperty]
        public bool IncludeRawXml { get; set; }

        [BindProperty]
        public bool ExportAsCsv { get; set; }

        [BindProperty]
        public string FileType { get; set; } = "Person"; // Person | Other

        public string ErrorMessage { get; set; }
        public string ExcelDownloadPath { get; set; }
        public int ProcessedCount { get; set; }

        // 10 MB limit for generated export
        private const long MaxExportBytes = 10 * 1024 * 1024;

        public XmlUploadModel(ApplicationDbContext db, IWebHostEnvironment env, UserManager<ApplicationUser> userManager)
        {
            _db = db;
            _env = env;
            _userManager = userManager;
        }

        public void OnGet()
        {
        }

        private DateTime? ParseTransactionDate(string tx)
        {
            if (string.IsNullOrWhiteSpace(tx)) return null;
            // format dd/MM/yyyy HH:mm
            if (DateTime.TryParseExact(tx, new[] { "dd/MM/yyyy H:mm", "dd/MM/yyyy HH:mm", "d/M/yyyy H:mm", "d/M/yyyy HH:mm" }, System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.AssumeLocal, out var dt))
            {
                // ensure seconds are zero and convert assumed local to Abu Dhabi
                var dtNoSec = new DateTime(dt.Year, dt.Month, dt.Day, dt.Hour, dt.Minute, 0, DateTimeKind.Unspecified);
                // treat parsed value as local and convert to Abu Dhabi by adjusting offset
                // simpler: take parsed as local and convert to UTC then to AbuDhabi when saving
                return dtNoSec;
            }
            // fallback
            if (DateTime.TryParse(tx, out var dt2)) return new DateTime(dt2.Year, dt2.Month, dt2.Day, dt2.Hour, dt2.Minute, 0, DateTimeKind.Unspecified);
            return null;
        }

        public async Task<IActionResult> OnPostAsync()
        {
            if (File == null || File.Length == 0)
            {
                ErrorMessage = "Please select an XML file.";
                return Page();
            }

            if (Path.GetExtension(File.FileName).ToLowerInvariant() != ".xml")
            {
                ErrorMessage = "Only XML files are allowed.";
                return Page();
            }

            var uploads = Path.Combine(_env.ContentRootPath, "wwwroot", "uploads");
            if (!Directory.Exists(uploads)) Directory.CreateDirectory(uploads);

            var unique = Guid.NewGuid().ToString();
            var savedName = unique + "_" + Path.GetFileName(File.FileName);
            var savedPath = Path.Combine(uploads, savedName);

            using (var stream = System.IO.File.Create(savedPath))
            {
                await File.CopyToAsync(stream);
            }

            UploadedFile uploadedFile = null;
            if (FileType == "Person")
            {
                uploadedFile = new UploadedFile
                {
                    FileName = File.FileName,
                    Extension = Path.GetExtension(File.FileName),
                    ContentType = File.ContentType,
                    Size = File.Length,
                    Path = "/uploads/" + savedName,
                    UploadedAt = TimeUtils.NowAbuDhabi()
                };

                // set uploader info
                try
                {
                    if (User?.Identity?.IsAuthenticated == true && _userManager != null)
                    {
                        var user = await _userManager.GetUserAsync(User);
                        if (user != null)
                        {
                            uploadedFile.UploadedById = user.Id;
                            uploadedFile.UploadedByEmail = user.Email ?? User.Identity?.Name;
                        }
                        else
                        {
                            uploadedFile.UploadedById = User?.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
                            uploadedFile.UploadedByEmail = User?.Identity?.Name;
                        }
                    }
                }
                catch { }

                _db.UploadedFiles.Add(uploadedFile);
                await _db.SaveChangesAsync();
            }
            else
            {
                // For Other type we still create a logical UploadedFile to include in export metadata but do not save to DB
                uploadedFile = new UploadedFile
                {
                    FileName = File.FileName,
                    Extension = Path.GetExtension(File.FileName),
                    ContentType = File.ContentType,
                    Size = File.Length,
                    Path = "/uploads/" + savedName,
                    UploadedAt = TimeUtils.NowAbuDhabi(),
                    UploadedByEmail = User?.Identity?.Name
                };
            }

            // parse XML into dataset-like structure
            var doc = XDocument.Load(savedPath);

            // attempt to read TransactionDate from Header if present
            DateTime? transactionDate = null;
            try
            {
                var tx = doc.Root?.Element("Header")?.Element("TransactionDate")?.Value;
                var parsed = ParseTransactionDate(tx);
                if (parsed.HasValue)
                {
                    // parsed is unspecified; treat as local and convert to Abu Dhabi by shifting to UTC+4 representation
                    // We'll store TransactionDate as Abu Dhabi local time (Kind = Unspecified)
                    transactionDate = parsed.Value; // already unspecified local
                }
            }
            catch { }

            var people = doc.Root?.Elements("Person") ?? Enumerable.Empty<XElement>();

            var records = new List<PersonRecord>();

            foreach (var p in people)
            {
                var memberElements = p.Elements("Member");
                string memberJson = null;
                try
                {
                    var memberList = memberElements.Select(m => new
                    {
                        ID = m.Element("ID")?.Value,
                        Relation = m.Element("Relation")?.Value,
                        RelationTo = m.Element("RelationTo")?.Value,
                        RelationToEmiratesIDNumber = m.Element("RelationToEmiratesIDNumber")?.Value,
                        RelationToUnifiedNumber = m.Element("RelationToUnifiedNumber")?.Value,
                        Contract = m.Element("Contract") != null ? new
                        {
                            PackageName = m.Element("Contract")?.Element("PackageName")?.Value,
                            StartDate = m.Element("Contract")?.Element("StartDate")?.Value,
                            RenewalDate = m.Element("Contract")?.Element("RenewalDate")?.Value,
                            ExpiryDate = m.Element("Contract")?.Element("ExpiryDate")?.Value,
                            GrossPremium = m.Element("Contract")?.Element("GrossPremium")?.Value,
                            PolicyHolder = m.Element("Contract")?.Element("PolicyHolder")?.Value,
                            CompanyID = m.Element("Contract")?.Element("CompanyID")?.Value,
                            CollectedPremium = m.Element("Contract")?.Element("CollectedPremium")?.Value,
                            VAT = m.Element("Contract")?.Element("VAT")?.Value,
                            VATPercent = m.Element("Contract")?.Element("VATPercent")?.Value,
                            Status = m.Element("Contract")?.Element("Status")?.Value
                        } : null
                    }).ToList();

                    memberJson = JsonSerializer.Serialize(memberList);
                }
                catch { memberJson = null; }

                var r = new PersonRecord
                {
                    UploadedFileId = uploadedFile?.Id ?? 0,
                    TransactionDate = transactionDate,
                    UnifiedNumber = p.Element("UnifiedNumber")?.Value,
                    FirstName = p.Element("FirstName")?.Value,
                    FirstNameEn = p.Element("FirstNameEn")?.Value,
                    MiddleNameEn = p.Element("MiddleNameEn")?.Value,
                    LastNameEn = p.Element("LastNameEn")?.Value,
                    FirstNameAr = p.Element("FirstNameAr")?.Value,
                    MiddleNameAr = p.Element("MiddleNameAr")?.Value,
                    LastNameAr = p.Element("LastNameAr")?.Value,
                    ContactNumber = p.Element("ContactNumber")?.Value,
                    BirthDate = p.Element("BirthDate")?.Value,
                    Gender = p.Element("Gender")?.Value,
                    Nationality = p.Element("Nationality")?.Value,
                    NationalityCode = p.Element("NationalityCode")?.Value,
                    City = p.Element("City")?.Value,
                    CityCode = p.Element("CityCode")?.Value,
                    PassportNumber = p.Element("PassportNumber")?.Value,
                    EmiratesIDNumber = p.Element("EmiratesIDNumber")?.Value,
                    SponsorNumber = p.Element("SponsorNumber")?.Value,
                    SponsorNameEn = p.Element("SponsorNameEn")?.Value,
                    SponsorNameAr = p.Element("SponsorNameAr")?.Value,
                    MemberJson = memberJson,
                    RawXml = p.ToString()
                };
                records.Add(r);
            }

            if (FileType == "Person" && records.Count > 0)
            {
                _db.PersonRecords.AddRange(records);
                await _db.SaveChangesAsync();
            }

            // generate export
            var exportNameBase = Path.GetFileNameWithoutExtension(File.FileName) + "_" + TimeUtils.NowAbuDhabi().ToString("yyyyMMddHHmmss");
            var exportPath = Path.Combine(uploads, exportNameBase + (ExportAsCsv ? ".csv" : ".xlsx"));

            // format for display and saving: dd/MM/yyyy HH:mm:ss (with zero seconds)
            string FormatTx(DateTime? dt) => dt?.ToString("dd/MM/yyyy HH:mm:ss") ?? string.Empty;

            if (ExportAsCsv)
            {
                // create CSV of main fields (keep MemberJson inline for CSV)
                var sb = new StringBuilder();
                var headers = new[] { "Id", "UploadedFileName", "UploadedAt", "UploadedByEmail", "TransactionDate", "UnifiedNumber", "FirstName", "FirstNameEn", "LastNameEn", "PassportNumber", "EmiratesIDNumber", "MemberJson" };
                sb.AppendLine(string.Join(',', headers));
                foreach (var rec in records)
                {
                    var row = new[] {
                        rec.Id.ToString(),
                        EscapeCsv(uploadedFile.FileName),
                        EscapeCsv(TimeUtils.NowAbuDhabi().ToString("dd/MM/yyyy HH:mm:ss")),
                        EscapeCsv(uploadedFile.UploadedByEmail ?? ""),
                        EscapeCsv(FormatTx(rec.TransactionDate)),
                        EscapeCsv(rec.UnifiedNumber),
                        EscapeCsv(rec.FirstName),
                        EscapeCsv(rec.FirstNameEn),
                        EscapeCsv(rec.LastNameEn),
                        EscapeCsv(rec.PassportNumber),
                        EscapeCsv(rec.EmiratesIDNumber),
                        EscapeCsv(rec.MemberJson)
                    };
                    sb.AppendLine(string.Join(',', row));
                }

                var bytes = Encoding.UTF8.GetBytes(sb.ToString());
                if (bytes.Length > MaxExportBytes)
                {
                    ErrorMessage = "Generated CSV exceeds the 10 MB limit. Try excluding raw/member data or filter records.";
                    return Page();
                }

                await System.IO.File.WriteAllBytesAsync(exportPath, bytes);
                ExcelDownloadPath = "/uploads/" + Path.GetFileName(exportPath);
                ProcessedCount = records.Count;
                return Page();
            }
            else
            {
                using (var wb = new XLWorkbook())
                {
                    var ws = wb.Worksheets.Add("Persons");
                    var headers = new[] {
                        "Id","UploadedFileName","UploadedAt","UploadedByEmail","TransactionDate","UnifiedNumber","FirstName","FirstNameEn","MiddleNameEn","LastNameEn","FirstNameAr","MiddleNameAr","LastNameAr","ContactNumber","BirthDate","Gender","Nationality","NationalityCode","City","CityCode","PassportNumber","EmiratesIDNumber","SponsorNumber","SponsorNameEn","SponsorNameAr"
                    };
                    for (int i = 0; i < headers.Length; i++) ws.Cell(1, i + 1).Value = headers[i];
                    for (int r = 0; r < records.Count; r++)
                    {
                        var rec = records[r];
                        var row = r + 2;
                        ws.Cell(row, 1).Value = rec.Id;
                        ws.Cell(row, 2).Value = uploadedFile.FileName;
                        ws.Cell(row, 3).Value = TimeUtils.NowAbuDhabi().ToString("dd/MM/yyyy HH:mm:ss");
                        ws.Cell(row, 4).Value = uploadedFile.UploadedByEmail;
                        ws.Cell(row, 5).Value = FormatTx(rec.TransactionDate);
                        ws.Cell(row, 6).Value = rec.UnifiedNumber;
                        ws.Cell(row, 7).Value = rec.FirstName;
                        ws.Cell(row, 8).Value = rec.FirstNameEn;
                        ws.Cell(row, 9).Value = rec.MiddleNameEn;
                        ws.Cell(row, 10).Value = rec.LastNameEn;
                        ws.Cell(row, 11).Value = rec.FirstNameAr;
                        ws.Cell(row, 12).Value = rec.MiddleNameAr;
                        ws.Cell(row, 13).Value = rec.LastNameAr;
                        ws.Cell(row, 14).Value = rec.ContactNumber;
                        ws.Cell(row, 15).Value = rec.BirthDate;
                        ws.Cell(row, 16).Value = rec.Gender;
                        ws.Cell(row, 17).Value = rec.Nationality;
                        ws.Cell(row, 18).Value = rec.NationalityCode;
                        ws.Cell(row, 19).Value = rec.City;
                        ws.Cell(row, 20).Value = rec.CityCode;
                        ws.Cell(row, 21).Value = rec.PassportNumber;
                        ws.Cell(row, 22).Value = rec.EmiratesIDNumber;
                        ws.Cell(row, 23).Value = rec.SponsorNumber;
                        ws.Cell(row, 24).Value = rec.SponsorNameEn;
                        ws.Cell(row, 25).Value = rec.SponsorNameAr;
                    }

                    // Members sheet always created to keep main sheet clean
                    var memberWs = wb.Worksheets.Add("Members");
                    memberWs.Cell(1, 1).Value = "PersonId";
                    memberWs.Cell(1, 2).Value = "MemberIndex";
                    memberWs.Cell(1, 3).Value = "MemberJson";
                    int memberRow = 2;
                    for (int r = 0; r < records.Count; r++)
                    {
                        var rec = records[r];
                        if (string.IsNullOrWhiteSpace(rec.MemberJson)) continue;
                        try
                        {
                            using var jsonDoc = JsonDocument.Parse(rec.MemberJson);
                            int idx = 0;
                            foreach (var el in jsonDoc.RootElement.EnumerateArray())
                            {
                                memberWs.Cell(memberRow, 1).Value = rec.Id;
                                memberWs.Cell(memberRow, 2).Value = idx;
                                memberWs.Cell(memberRow, 3).Value = JsonSerializer.Serialize(el);
                                memberRow++; idx++;
                            }
                        }
                        catch
                        {
                            memberWs.Cell(memberRow, 1).Value = rec.Id;
                            memberWs.Cell(memberRow, 2).Value = 0;
                            memberWs.Cell(memberRow, 3).Value = rec.MemberJson;
                            memberRow++;
                        }
                    }

                    if (IncludeRawXml)
                    {
                        var rawWs = wb.Worksheets.Add("RawXml");
                        rawWs.Cell(1, 1).Value = "PersonId";
                        rawWs.Cell(1, 2).Value = "RawXml";
                        for (int r = 0; r < records.Count; r++)
                        {
                            var rec = records[r];
                            rawWs.Cell(r + 2, 1).Value = rec.Id;
                            rawWs.Cell(r + 2, 2).Value = rec.RawXml;
                        }
                        rawWs.Columns().AdjustToContents();
                    }

                    ws.Columns().AdjustToContents();
                    memberWs.Columns().AdjustToContents();

                    using var ms = new MemoryStream();
                    wb.SaveAs(ms);
                    if (ms.Length > MaxExportBytes)
                    {
                        if (IncludeRawXml)
                        {
                            // try again without raw sheet
                            using var wb2 = new XLWorkbook();
                            var ws2 = wb2.Worksheets.Add("Persons");
                            for (int i = 0; i < headers.Length; i++) ws2.Cell(1, i + 1).Value = headers[i];
                            for (int r = 0; r < records.Count; r++)
                            {
                                var rec = records[r];
                                var row = r + 2;
                                ws2.Cell(row, 1).Value = rec.Id;
                                ws2.Cell(row, 2).Value = uploadedFile.FileName;
                                ws2.Cell(row, 3).Value = TimeUtils.NowAbuDhabi().ToString("dd/MM/yyyy HH:mm:ss");
                                ws2.Cell(row, 4).Value = uploadedFile.UploadedByEmail;
                                ws2.Cell(row, 5).Value = FormatTx(rec.TransactionDate);
                                ws2.Cell(row, 6).Value = rec.UnifiedNumber;
                                ws2.Cell(row, 7).Value = rec.FirstName;
                                ws2.Cell(row, 8).Value = rec.FirstNameEn;
                                ws2.Cell(row, 9).Value = rec.MiddleNameEn;
                                ws2.Cell(row, 10).Value = rec.LastNameEn;
                                ws2.Cell(row, 11).Value = rec.FirstNameAr;
                                ws2.Cell(row, 12).Value = rec.MiddleNameAr;
                                ws2.Cell(row, 13).Value = rec.LastNameAr;
                                ws2.Cell(row, 14).Value = rec.ContactNumber;
                                ws2.Cell(row, 15).Value = rec.BirthDate;
                                ws2.Cell(row, 16).Value = rec.Gender;
                                ws2.Cell(row, 17).Value = rec.Nationality;
                                ws2.Cell(row, 18).Value = rec.NationalityCode;
                                ws2.Cell(row, 19).Value = rec.City;
                                ws2.Cell(row, 20).Value = rec.CityCode;
                                ws2.Cell(row, 21).Value = rec.PassportNumber;
                                ws2.Cell(row, 22).Value = rec.EmiratesIDNumber;
                                ws2.Cell(row, 23).Value = rec.SponsorNumber;
                                ws2.Cell(row, 24).Value = rec.SponsorNameEn;
                                ws2.Cell(row, 25).Value = rec.SponsorNameAr;
                            }
                            ws2.Columns().AdjustToContents();

                            using var ms2 = new MemoryStream();
                            wb2.SaveAs(ms2);
                            if (ms2.Length > MaxExportBytes)
                            {
                                ErrorMessage = "Generated Excel exceeds the 10 MB limit. Try filtering records or export as CSV.";
                                return Page();
                            }

                            await System.IO.File.WriteAllBytesAsync(exportPath, ms2.ToArray());
                            ExcelDownloadPath = "/uploads/" + Path.GetFileName(exportPath);
                            ProcessedCount = records.Count;
                            return Page();
                        }
                        else
                        {
                            ErrorMessage = "Generated Excel exceeds the 10 MB limit. Try filtering records or export as CSV.";
                            return Page();
                        }
                    }

                    await System.IO.File.WriteAllBytesAsync(exportPath, ms.ToArray());
                    ExcelDownloadPath = "/uploads/" + Path.GetFileName(exportPath);
                    ProcessedCount = records.Count;
                    return Page();
                }
            }

            }

            private static string EscapeCsv(string? input)
            {
                if (string.IsNullOrEmpty(input)) return "";
                var s = input.Replace("\"", "\"\"");
                if (s.Contains(',') || s.Contains('\n') || s.Contains('\r') || s.Contains('"'))
                {
                    return '"' + s + '"';
                }
                return s;
            }
        }
    }
