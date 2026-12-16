using System.IO.Compression;
using System.Text;
using ClosedXML.Excel;
using Microsoft.VisualBasic.FileIO;
using VRAcademy.Api.Domain;
using VRAcademy.Api.Models;
using VRAcademy.Api.Persistence;

namespace VRAcademy.Api.Services;

public sealed record WorkerImportRow(int Number, string FirstName, string LastName, string Email,
    string EmployeeNumber, string Department, string JobRole, string Location, Guid? RoleId, string? Error);

public sealed class WorkerImports(ITrainingRepository repository, JobRoles jobs, TrainingDbContext? db = null)
{
    private static readonly string[] Columns = ["firstName", "lastName", "email", "employeeNumber", "department", "jobRole", "location"];
    private const int Limit = 1000;

    public static IResult Template()
    {
        using var book = new XLWorkbook();
        var sheet = book.AddWorksheet("Workers");
        for (var i = 0; i < Columns.Length; i++)
        {
            sheet.Cell(1, i + 1).Value = Columns[i];
            sheet.Column(i + 1).Width = i == 2 ? 36 : 24;
            sheet.Column(i + 1).Style.NumberFormat.Format = "@";
        }
        var heading = sheet.Range(1, 1, 1, Columns.Length);
        heading.Style.Fill.BackgroundColor = XLColor.FromHtml("#105D57");
        heading.Style.Font.FontColor = XLColor.White;
        heading.Style.Font.Bold = true;
        sheet.SheetView.FreezeRows(1);
        using var buffer = new MemoryStream();
        book.SaveAs(buffer);
        return Results.File(buffer.ToArray(), "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", "VR-Academy-Workers.xlsx");
    }

    public async Task<IResult> Read(HttpRequest request, Guid company, bool confirm)
    {
        request.HttpContext.Response.Headers.CacheControl = "private, no-store";
        if (!request.HasFormContentType || request.ContentLength is null or > 2_200_000) return Results.BadRequest();
        List<(int Number, string[] Fields)> rows;
        string preview;
        try
        {
            var form = await request.ReadFormAsync(request.HttpContext.RequestAborted);
            var file = form.Files.GetFile("file");
            if (file == null || file.Length is 0 or > 2_097_152) return Results.BadRequest();
            preview = form["preview"].ToString();
            using var stream = new MemoryStream();
            await file.CopyToAsync(stream, request.HttpContext.RequestAborted);
            stream.Position = 0;
            rows = Path.GetExtension(file.FileName).ToLowerInvariant() switch
            {
                ".xlsx" => Excel(stream),
                ".csv" => Csv(stream),
                _ => throw new InvalidDataException()
            };
        }
        catch (Exception ex) when (ex is not (OperationCanceledException or OutOfMemoryException))
        {
            return Results.BadRequest();
        }
        if (rows.Count == 0) return Results.BadRequest();
        var header = rows[0].Fields.Select(Header).ToArray();
        var hasHeader = header.Contains(0) || header.Contains(1) || header.Contains(3);
        if (hasHeader)
        {
            if (!new[] { 0, 1, 3 }.All(x => header.Count(h => h == x) == 1) ||
                header.Any(x => x < 0) || header.Distinct().Count() != header.Length) return Results.BadRequest();
            rows.RemoveAt(0);
        }
        if (rows.Count is 0 or > Limit) return Results.BadRequest();
        IResult Process()
        {
            var records = Validate(company, rows, hasHeader ? header : null);
            var key = AdminBatch.Fingerprint(new { company, records });
            if (!confirm) return Results.Ok(new { preview = key, rows = records });
            var valid = records.Where(r => r.Error == null).ToList();
            if (key != preview || valid.Count == 0) return Results.Conflict();
            var ids = new List<Guid>();
            foreach (var r in valid)
            {
                var worker = new CreateWorkerRequest(r.FirstName, r.LastName, r.Email, r.EmployeeNumber, r.Department);
                if (db != null)
                {
                    var entity = EfTrainingRepository.NewWorker(company, worker);
                    db.Workers.Add(entity);
                    ids.Add(entity.Id);
                    if (r.RoleId != null || r.Location != "")
                        db.WorkerPositions.Add(new(entity.Id, company, r.RoleId, r.Location, entity.CreatedAt, Guid.NewGuid()));
                }
                else
                {
                    var result = repository.CreateWorker(company, worker);
                    if (!result.IsSuccess) return Results.Conflict();
                    ids.Add(result.Value!.Id);
                    if (r.RoleId != null || r.Location != "")
                        jobs.Place(company, new(r.RoleId, r.Location, [new(result.Value.Id, null)]));
                }
            }
            return Results.Ok(new { count = ids.Count, ids });
        }
        return confirm ? AdminBatch.Write(db, repository, Process) : Process();
    }

    private static int Header(string value) => value.ToLowerInvariant().Replace(" ", "").Replace("_", "") switch
    {
        "firstname" or "ime" => 0, "lastname" or "prezime" => 1, "email" or "mail" or "e-mail" => 2,
        "employeenumber" or "brojzaposlenog" or "broj" => 3, "department" or "odeljenje" => 4,
        "jobrole" or "radnomesto" => 5, "location" or "lokacija" => 6, _ => -1
    };

    private List<WorkerImportRow> Validate(Guid company, List<(int Number, string[] Fields)> rows, int[]? header)
    {
        var existing = repository.GetWorkers(company);
        var numbers = existing.Select(w => w.EmployeeNumber.Trim()).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var emails = existing.Select(w => w.Email.Trim()).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var roles = jobs.Roles(company).ToDictionary(r => r.NormalizedName);
        var records = new List<WorkerImportRow>();
        foreach (var (number, fields) in rows)
        {
            var mapping = header ?? (fields.Length is 3 or 4 && !fields[2].Contains('@') ? [0,1,3,4] : [0,1,2,3,4,5,6]);
            string Get(int key) => Array.IndexOf(mapping, key) is var i && i >= 0 && i < fields.Length ? fields[i] : "";
            var first = Get(0); var last = Get(1); var email = Get(2);
            var employee = Get(3); var department = Get(4); var title = Get(5); var site = Get(6);
            var role = roles.GetValueOrDefault(title.ToUpperInvariant());
            string? error = null;
            if (fields.Length > mapping.Length || first.Length is 0 or > 100 || last.Length is 0 or > 100 ||
                employee.Length is 0 or > 80 || department.Length > 160 || site.Length > 100 ||
                fields.Any(s => s.Any(char.IsControl) || s.StartsWith('=') || s.StartsWith('+') || s.StartsWith('@') ||
                    (s.StartsWith('-') && s.Length > 1) || s.Contains('<') || s.Contains('>')))
                error = "invalid";
            else if (email != "" && (email.Length > 200 || !SmtpEmailNotificationService.IsSingleAddress(email))) error = "email";
            else if (title != "" && role == null) error = "role";
            else if (numbers.Contains(employee)) error = "number";
            else if (email != "" && emails.Contains(email)) error = "duplicateEmail";
            else { numbers.Add(employee); emails.Add(email); }
            records.Add(new(number,first,last,email,employee,department == "" ? "-" : department,title,site,role?.Id,error));
        }
        return records;
    }

    private static List<(int, string[])> Csv(Stream stream)
    {
        using var reader = new StreamReader(stream, new UTF8Encoding(false, true), true);
        var text = reader.ReadToEnd();
        var first = text.Split('\n', 2)[0];
        using var parser = new TextFieldParser(new StringReader(text)) { HasFieldsEnclosedInQuotes = true };
        parser.SetDelimiters(first.Count(c => c == ';') > first.Count(c => c == ',') ? ";" : ",");
        var rows = new List<(int, string[])>();
        while (!parser.EndOfData)
        {
            var number = (int)parser.LineNumber;
            var fields = parser.ReadFields()!.Select(s => s.Trim()).ToArray();
            if (fields.Length > Columns.Length || rows.Count > Limit) throw new InvalidDataException();
            if (fields.Any(s => s.Length > 0)) rows.Add((number, fields));
        }
        return rows;
    }

    private static List<(int, string[])> Excel(Stream stream)
    {
        using (var zip = new ZipArchive(stream, ZipArchiveMode.Read, true))
        {
            if (zip.Entries.Count > 150 || zip.Entries.Sum(e => e.Length) > 12_000_000 ||
                zip.Entries.Any(e => e.FullName.Contains("vbaProject", StringComparison.OrdinalIgnoreCase)))
                throw new InvalidDataException();
        }
        stream.Position = 0;
        using var book = new XLWorkbook(stream);
        var sheet = book.Worksheets.First();
        var count = sheet.LastColumnUsed()?.ColumnNumber() ?? 0;
        if (count is < 3 or > 7 || sheet.LastRowUsed()?.RowNumber() > Limit + 1) throw new InvalidDataException();
        var rows = new List<(int, string[])>();
        foreach (var row in sheet.RowsUsed())
        {
            var cells = Enumerable.Range(1, count).Select(i => row.Cell(i)).ToArray();
            if (cells.Any(c => c.HasFormula)) throw new InvalidDataException();
            rows.Add((row.RowNumber(), cells.Select(c => c.GetString().Trim()).ToArray()));
        }
        return rows;
    }
}
