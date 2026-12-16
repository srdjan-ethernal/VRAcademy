using System.Data;
using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using VRAcademy.Api.Persistence;

namespace VRAcademy.Api.Services;

internal static class AdminBatch
{
    internal static string Fingerprint(object plan) =>
        Convert.ToHexString(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(plan)));

    // Preview is read-only. Rebuild it under the same transaction as the confirmed writes.
    internal static IResult Write(TrainingDbContext? db, ITrainingRepository repository, Func<IResult> execute)
    {
        if (db == null)
        {
            lock (repository) return execute();
        }
        return db.Database.CreateExecutionStrategy().Execute(() =>
        {
            db.ChangeTracker.Clear();
            using var transaction = db.Database.BeginTransaction(IsolationLevel.Serializable);
            try
            {
                var response = execute();
                if (response is IStatusCodeHttpResult { StatusCode: 200 })
                {
                    db.SaveChanges();
                    transaction.Commit();
                }
                return response;
            }
            catch (DbUpdateException ex) when (ex.InnerException is Microsoft.Data.SqlClient.SqlException { Number: 2601 or 2627 })
            {
                return Results.Conflict();
            }
        });
    }
}
