using System.Text.Json;
using ClosedXML.Excel;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;
using VRAcademy.Api.Domain;
using VRAcademy.Api.Models;
using VRAcademy.Api.Persistence;
using VRAcademy.Api.Services;

internal static class BatchChecks
{
    static void Check(bool ok, string message)
    {
        if (!ok) throw new Exception(message);
    }
    static int? Status(IResult result) => ((IStatusCodeHttpResult)result).StatusCode;
    static JsonElement Value(IResult result) => JsonSerializer.SerializeToElement(((IValueHttpResult)result).Value);

    public static async Task Run(ITrainingRepository repo, JobRoles jobs, UserProfileResponse actor, TrainingDbContext db)
    {
        var importer = new WorkerImports(repo, jobs, db);
        var template = (Microsoft.AspNetCore.Http.HttpResults.FileContentHttpResult)WorkerImports.Template();
        using var book = new XLWorkbook(new MemoryStream(template.FileContents.ToArray()));
        var sheet = book.Worksheet(1);
        var data = new[] { "Jane", "Smith", "jane@example.invalid", "0010", "Assembly", "Warehouse", "Plant 1" };
        for (var column = 1; column <= data.Length; column++)
            for (var row = 2; row <= 3; row++) sheet.Cell(row, column).Value = data[column - 1];
        using var buffer = new MemoryStream();
        book.SaveAs(buffer);
        async Task<IResult> Upload(string? token = null)
        {
            buffer.Position = 0;
            var http = new DefaultHttpContext();
            var request = http.Request;
            request.ContentType = "multipart/form-data; boundary=form";
            request.ContentLength = buffer.Length;
            request.Form = new FormCollection(new() { ["preview"] = token },
                new FormFileCollection { new FormFile(buffer, 0, buffer.Length, "file", "staff.xlsx") });
            return await importer.Read(request,actor.CompanyId,token != null);
        }
        var preview = Value(await Upload());
        Check(preview.GetProperty("rows")[1].GetProperty("Error").GetString() == "number", "detect duplicate number");
        Check(!repo.GetWorkers(actor.CompanyId).Any(w=>w.Email==data[2]), "no preview writes");
        var token = preview.GetProperty("preview").GetString()!;
        Check(Status(await Upload(token)) == 200 && Status(await Upload(token)) == 409, "only one import");
        var added = repo.GetWorkerByEmail(actor.CompanyId, data[2])!;
        Check(added.EmployeeNumber == "0010" && jobs.Report(actor.CompanyId).Workers.Single(w=>w.Id == added.Id)
            is { Location:"Plant 1", RoleId:not null }, "preserve number, role and location");

        var service = new TrainingCampaigns(repo,Options.Create(new BillingOptions()),new ConfigurationBuilder().Build(),db);
        var courses = repo.GetCourses().Where(c=>c.IsAvailable).Take(2).Select(c=>c.Id).ToArray();
        repo.CreateEnrollment(actor.CompanyId,new(added.Id,courses[0],null));
        var draft = new CampaignRequest("Pilot",DateTimeOffset.UtcNow.AddDays(15),[added.Id],courses,false);
        var plan = Value(service.Preview(actor,draft));
        Check(plan.GetProperty("costCents").GetInt32()==2999, "existing assignment not billed twice");
        var request = draft with { Id=plan.GetProperty("id").GetGuid(), Preview=plan.GetProperty("preview").GetString() };
        Check(Status(service.Launch(actor,request with {Name="changed"})) == 409, "stale campaign blocked");
        Check(Status(service.Launch(actor,request)) == 200 && Status(service.Launch(actor,request)) == 409, "prevent repeated campaign");
        Check(db.CampaignEnrollments.Count()==2 && db.CampaignEnrollments.Count(l=>l.NewAssignment)==1 &&
            repo.GetEnrollments(actor.CompanyId, added.Id).Count==2, "campaign linked and charged once");
    }
}
