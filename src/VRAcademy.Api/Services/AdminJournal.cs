using Microsoft.EntityFrameworkCore;
using VRAcademy.Api.Domain;
using VRAcademy.Api.Models;
using VRAcademy.Api.Persistence;

namespace VRAcademy.Api.Services;

public sealed class AdminJournal(TrainingDbContext? db = null)
{
    private readonly List<AdminActivity> _entries = [];

    public void Append(AdminActivity entry)
    {
        if (db is null)
        {
            lock (_entries) _entries.Add(entry);
            return;
        }
        db.AdminActivities.Add(entry);
        db.SaveChanges();
    }

    public IReadOnlyList<AdminActivity> Page(Guid? companyId, int page)
    {
        const int size = 25;
        if (db is null)
        {
            lock (_entries) return _entries.Where(a => companyId == null || companyId == a.CompanyId)
                .OrderByDescending(a => a.OccurredAt).ThenBy(a => a.Id).Skip((page - 1) * size).Take(size + 1).ToList();
        }
        return db.AdminActivities.AsNoTracking().Where(a => companyId == null || companyId == a.CompanyId)
            .OrderByDescending(a => a.OccurredAt).ThenBy(a => a.Id).Skip((page - 1) * size).Take(size + 1).ToList();
    }

    // Only identifiers and fixed action names belong here. Request bodies may contain passwords.
    public static AdminActivity Entry(UserProfileResponse actor, string action, object? value, HttpRequest request)
    {
        var (company, target) = value switch
        {
            CompanyResponse c => (c.Id, (Guid?)c.Id),
            UserProfileResponse u => (u.CompanyId, u.Id),
            InvitationResponse i => (i.User.CompanyId, i.User.Id),
            Worker w => (w.CompanyId, w.Id),
            Enrollment e => (actor.CompanyId, e.Id),
            EnrollmentCompletionResponse result => (actor.CompanyId, result.Enrollment.Id),
            PracticalAssigned assigned => (actor.CompanyId, assigned.Id),
            CampaignCreated campaign => (actor.CompanyId, campaign.Id),
            _ when action == "practicalCancelled" && Guid.TryParse(request.RouteValues["id"]?.ToString(), out var assessmentId)
                => (actor.CompanyId, assessmentId),
            _ when Guid.TryParse(request.RouteValues["companyId"]?.ToString(), out var id) => (id, id),
            _ => (actor.CompanyId, (Guid?)null)
        };
        return new(Guid.NewGuid(), company, actor.Id, actor.Email, action, target, DateTimeOffset.UtcNow);
    }
}
