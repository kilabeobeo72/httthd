using HTTTHD.Api.Identity.Audit;

namespace HTTTHD.Tests.Identity.Audit;

public sealed class AuditQueryParserTests
{
    [Fact]
    public void EmptyQueryUsesDefaults()
    {
        var ok = AuditQueryParser.TryParse(null, null, null, null, null, null, null, out var query, out var errors);

        Assert.True(ok);
        Assert.Empty(errors);
        Assert.Equal(1, query.Page);
        Assert.Equal(20, query.PageSize);
        Assert.Null(query.ActorId);
        Assert.Null(query.Action);
    }

    [Theory]
    [InlineData(0, 1)]
    [InlineData(-5, 1)]
    [InlineData(3, 3)]
    public void PageIsAtLeastOne(int page, int expected)
    {
        AuditQueryParser.TryParse(page, null, null, null, null, null, null, out var query, out _);
        Assert.Equal(expected, query.Page);
    }

    [Theory]
    [InlineData(0, 1)]
    [InlineData(50, 50)]
    [InlineData(1000, 100)]
    public void PageSizeIsClampedToOneThroughHundred(int size, int expected)
    {
        AuditQueryParser.TryParse(null, size, null, null, null, null, null, out var query, out _);
        Assert.Equal(expected, query.PageSize);
    }

    [Fact]
    public void ParsesFiltersAndTrimsAction()
    {
        var actor = Guid.NewGuid();
        var target = Guid.NewGuid();

        var ok = AuditQueryParser.TryParse(2, 10, actor.ToString(), target.ToString(), "  USER_LOCK ",
            "2026-11-01T00:00:00Z", "2026-11-30T23:59:59+07:00", out var query, out _);

        Assert.True(ok);
        Assert.Equal(actor, query.ActorId);
        Assert.Equal(target, query.TargetId);
        Assert.Equal("USER_LOCK", query.Action);
        Assert.Equal(new DateTimeOffset(2026, 11, 1, 0, 0, 0, TimeSpan.Zero), query.From);
        Assert.Equal(new DateTimeOffset(2026, 11, 30, 16, 59, 59, TimeSpan.Zero), query.To!.Value.ToUniversalTime());
    }

    [Fact]
    public void ReportsFieldLevelErrors()
    {
        var ok = AuditQueryParser.TryParse(null, null, "not-a-guid", "x", new string('A', 101), "yesterday",
            null, out _, out var errors);

        Assert.False(ok);
        Assert.Equal("INVALID_FORMAT", errors["actor"]);
        Assert.Equal("INVALID_FORMAT", errors["target"]);
        Assert.Equal("TOO_LONG", errors["action"]);
        Assert.Equal("INVALID_FORMAT", errors["from"]);
    }

    [Fact]
    public void RejectsReversedTimeRange()
    {
        var ok = AuditQueryParser.TryParse(null, null, null, null, null, "2026-11-10T00:00:00Z",
            "2026-11-01T00:00:00Z", out _, out var errors);

        Assert.False(ok);
        Assert.Equal("INVALID_RANGE", errors["from"]);
    }
}
