using ClosedXML.Excel;

namespace VRAcademy.Api.Services;

public sealed record CompetencyExport(Guid[]? WorkerIds, Dictionary<string, string>? Labels);

public static class CompetencyWorkbook
{
    public static IResult Create(CompetencyReport report, CompetencyExport input)
    {
        if (input.WorkerIds is not { Length: > 0 } || input.Labels == null) return Results.BadRequest();
        var ids = input.WorkerIds.ToHashSet();
        var workers = report.Workers.Where(w => ids.Contains(w.Id)).ToArray();
        if (workers.Length != ids.Count) return Results.NotFound();

        // Localized headings are text, never formulas. Worker records are read only from this tenant.
        string Text(string key) => input.Labels.GetValueOrDefault(key) is { Length: > 0 and <= 200 } s ? s : key;
        var courses = workers.SelectMany(w => w.Cells).Select(c => c.CourseId).Distinct().ToArray();
        var roles = report.Roles.ToDictionary(r => r.Id, r => r.Name);
        using var book = new XLWorkbook();
        var sheet = book.AddWorksheet("VR Academy");
        var headers = new[] { "Worker", "Department", "Location", "Role", "Ready" }
            .Concat(courses.Select(id => id.ToString())).ToArray();
        for (var i = 0; i < headers.Length; i++)
        {
            sheet.Cell(1, i + 1).Value = Text(headers[i]);
            sheet.Column(i + 1).Width = i < 5 ? 25 : 40;
        }
        var heading = sheet.Range(1, 1, 1, headers.Length);
        heading.Style.Font.Bold = true;
        heading.Style.Font.FontColor = XLColor.White;
        heading.Style.Fill.BackgroundColor = XLColor.FromHtml("#105D57");
        sheet.Row(1).Height = 38;
        sheet.Style.Alignment.WrapText = true;
        var index = 1;
        foreach (var w in workers)
        {
            var row = sheet.Row(++index);
            row.Height = 90;
            row.Cell(1).Value = $"{w.FirstName} {w.LastName}";
            row.Cell(2).Value = w.Department;
            row.Cell(3).Value = w.Location;
            row.Cell(4).Value = roles.GetValueOrDefault(w.RoleId ?? Guid.Empty, Text("NoRole"));
            row.Cell(5).Value = w.Cells.Length == 0 ? "-" : $"{w.Cells.Count(c => c.Ready)}/{w.Cells.Length}";
            foreach (var c in w.Cells)
            {
                var cell = row.Cell(6 + Array.IndexOf(courses, c.CourseId));
                var lines = new List<string> { Text(c.Expiring ? "Expiring" : c.Digital) };
                if (c.ValidUntil != null) lines.Add($"{Text("Until")}: {c.ValidUntil:yyyy-MM-dd}");
                if (c.Practical != null) lines.Add($"{Text("Practical")}: {Text(c.Practical)}");
                if (c.Renewal != null) lines.Add($"{Text("Renewal")}: {Text(c.Renewal)}");
                if (!c.Ready) lines.Add($"{Text(c.Overdue ? "Overdue" : "Due")}: {c.DueAt:yyyy-MM-dd}");
                cell.Value = string.Join("\n", lines);
                cell.Style.Fill.BackgroundColor = XLColor.FromHtml(c.Overdue ? "#FFE3DE" : !c.Ready || c.Expiring ? "#FFF1CE" : "#DFF4EC");
            }
        }
        sheet.SheetView.Freeze(1, 1);
        sheet.RangeUsed()!.SetAutoFilter();
        using var buffer = new MemoryStream();
        book.SaveAs(buffer);
        return Results.File(buffer.ToArray(), "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", "VR-Academy.xlsx");
    }
}
