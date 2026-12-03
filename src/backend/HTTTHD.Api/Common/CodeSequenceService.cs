using HTTTHD.Api.Customers;
using HTTTHD.Api.Data;
using Microsoft.EntityFrameworkCore;

namespace HTTTHD.Api.Common;

/// <summary>
/// Issues business codes (KH-YYYY-000001, later HD-YYYY-000001). The counter row is incremented with a
/// single atomic upsert, so concurrent callers are serialised on the row. It MUST be called inside the
/// same transaction that stores the record: if that transaction rolls back, the number rolls back with it,
/// and a committed number is never issued twice.
/// </summary>
public sealed class CodeSequenceService(AppDbContext db)
{
    public async Task<string> NextAsync(string prefix, DateTimeOffset now, CancellationToken cancellationToken = default)
    {
        var year = now.UtcDateTime.Year;
        var rows = await db.Database.SqlQuery<int>($"""
            INSERT INTO "CodeSequences" ("Prefix", "Year", "LastNumber") VALUES ({prefix}, {year}, 1)
            ON CONFLICT ("Prefix", "Year") DO UPDATE SET "LastNumber" = "CodeSequences"."LastNumber" + 1
            RETURNING "LastNumber" AS "Value"
            """).ToListAsync(cancellationToken);
        return Format(prefix, year, rows.Single());
    }

    public static string Format(string prefix, int year, int number) => $"{prefix}-{year:0000}-{number:000000}";
}
