using System.Collections.Concurrent;
using HTTTHD.Api.Contracts;
using HTTTHD.Api.Customers;
using Microsoft.EntityFrameworkCore;

namespace HTTTHD.Tests.Customers;

internal sealed class InMemoryFileStore : IContractFileStore
{
    private readonly ConcurrentDictionary<string, byte[]> _files = new();
    public bool FailOnSave { get; set; }
    public int Count => _files.Count;
    public bool Has(string key) => _files.ContainsKey(key);

    public Task SaveAsync(string key, byte[] content, CancellationToken cancellationToken = default)
    {
        if (FailOnSave) throw new IOException("disk full");
        _files[key] = content;
        return Task.CompletedTask;
    }

    public Task<Stream?> OpenReadAsync(string key, CancellationToken cancellationToken = default) =>
        Task.FromResult<Stream?>(_files.TryGetValue(key, out var bytes) ? new MemoryStream(bytes) : null);

    public Task DeleteAsync(string key, CancellationToken cancellationToken = default)
    {
        _files.TryRemove(key, out _);
        return Task.CompletedTask;
    }
}

public sealed class AttachmentValidatorTests
{
    private static byte[] Pdf(int extra = 0) =>
        System.Text.Encoding.ASCII.GetBytes("%PDF-1.4\n" + new string('x', extra));

    [Fact]
    public void ARealPdfIsAccepted() =>
        Assert.Null(AttachmentValidator.Check(new AttachmentUpload("a.pdf", "application/pdf", Pdf())));

    [Fact]
    public void ContentTypeParametersAndCaseAreTolerated() =>
        Assert.Null(AttachmentValidator.Check(new AttachmentUpload("a.pdf", "Application/PDF; charset=binary", Pdf())));

    [Theory]
    [InlineData(null, "MISSING")]
    public void MissingContentIsRejected(byte[]? content, string code) =>
        Assert.Equal(code, AttachmentValidator.Check(new AttachmentUpload("a.pdf", "application/pdf", content)));

    [Fact]
    public void EmptyFileIsRejected() =>
        Assert.Equal("EMPTY", AttachmentValidator.Check(new AttachmentUpload("a.pdf", "application/pdf", [])));

    [Fact]
    public void ExactlyTenMegabytesIsAcceptedButOneByteMoreIsNot() // CTR-BR-03
    {
        Assert.Null(AttachmentValidator.Check(new AttachmentUpload("a.pdf", "application/pdf",
            Pdf(AttachmentValidator.MaxBytes - 9))));
        Assert.Equal("TOO_LARGE", AttachmentValidator.Check(new AttachmentUpload("a.pdf", "application/pdf",
            Pdf(AttachmentValidator.MaxBytes - 8))));
    }

    [Fact]
    public void ClaimedPdfTypeWithOtherBytesIsRejected() // CTR-AC-06: fake MIME
    {
        var zip = new byte[] { 0x50, 0x4B, 0x03, 0x04, 0, 0, 0, 0 };
        Assert.Equal("NOT_PDF", AttachmentValidator.Check(new AttachmentUpload("a.pdf", "application/pdf", zip)));
        Assert.Equal("NOT_PDF", AttachmentValidator.Check(new AttachmentUpload("a.pdf", "text/plain", Pdf())));
        Assert.Equal("NOT_PDF", AttachmentValidator.Check(new AttachmentUpload("a.pdf", null, Pdf())));
    }

    [Theory]
    [InlineData("hop dong.pdf", "hop dong.pdf")]
    [InlineData(@"C:\Users\x\secret.pdf", "secret.pdf")]
    [InlineData("../../etc/passwd", "passwd")]
    [InlineData("  ", "contract.pdf")]
    [InlineData(null, "contract.pdf")]
    public void FileNameNeverKeepsAPath(string? raw, string expected) =>
        Assert.Equal(expected, AttachmentValidator.CleanFileName(raw));

    [Fact]
    public void LongFileNamesAreCut() =>
        Assert.Equal(255, AttachmentValidator.CleanFileName(new string('a', 400)).Length);
}

public sealed class LocalContractFileStoreTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "httthd-files-" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(_root)) Directory.Delete(_root, recursive: true);
    }

    [Fact]
    public async Task SavesReadsAndDeletesByOpaqueKey()
    {
        var store = new LocalContractFileStore(_root);
        var key = Guid.NewGuid().ToString("N");

        await store.SaveAsync(key, [1, 2, 3]);
        await using (var stream = await store.OpenReadAsync(key))
        {
            using var copy = new MemoryStream();
            await stream!.CopyToAsync(copy);
            Assert.Equal(new byte[] { 1, 2, 3 }, copy.ToArray());
        }
        await store.DeleteAsync(key);
        Assert.Null(await store.OpenReadAsync(key));
    }

    [Fact]
    public async Task FailedMoveKeepsOriginalFileAndRemovesTemporaryBytes() // CTR-AC-08
    {
        var store = new LocalContractFileStore(_root);
        var key = Guid.NewGuid().ToString("N");
        await store.SaveAsync(key, [1, 2, 3]);

        await Assert.ThrowsAsync<IOException>(() => store.SaveAsync(key, [4, 5, 6]));

        var folder = Path.Combine(_root, key[..2]);
        Assert.False(File.Exists(Path.Combine(folder, key + ".tmp")));
        await using var stream = await store.OpenReadAsync(key);
        using var copy = new MemoryStream();
        await stream!.CopyToAsync(copy);
        Assert.Equal(new byte[] { 1, 2, 3 }, copy.ToArray());
    }

    [Theory]
    [InlineData("../evil")]
    [InlineData("abc")]
    [InlineData("")]
    [InlineData("ZZZZZZZZZZZZZZZZZZZZZZZZZZZZZZZZ")]
    public async Task RejectsKeysThatCouldLeaveTheRoot(string key)
    {
        var store = new LocalContractFileStore(_root);
        await Assert.ThrowsAsync<ArgumentException>(() => store.SaveAsync(key, [1]));
    }

    [Fact]
    public async Task UnknownKeyReadsAsMissing() =>
        Assert.Null(await new LocalContractFileStore(_root).OpenReadAsync(Guid.NewGuid().ToString("N")));
}

public sealed class ContractAttachmentPostgresTests
{
    private static DateOnly Today => DateOnly.FromDateTime(DateTime.UtcNow);

    private static ContractInput Input(Guid customerId) =>
        new(customerId, Today, Today.AddYears(1), 1_000_000m, "VND", "30 ngày", "Bảo trì", 4m);

    private static AttachmentUpload Pdf(string name = "a.pdf", int extra = 0) =>
        new(name, "application/pdf", System.Text.Encoding.ASCII.GetBytes("%PDF-1.4\n" + new string('x', extra)));

    private static async Task<(Guid Customer, Guid Contract)> DraftAsync(ServiceEnv env)
    {
        var customer = await env.NewCustomerAsync(env.Owner1);
        var contract = (await env.Contracts().CreateAsync(env.Owner1, Input(customer))).Value!;
        return (customer, contract.Id);
    }

    [PostgresFact]
    public async Task ContractPaperFollowsTheDraftUntilItsTermsChange()
    {
        await ServiceEnv.RunAsync(async env =>
        {
            var store = new InMemoryFileStore();
            var (customer, contract) = await DraftAsync(env);
            var paper = Pdf() with { PaperVersion = 1 };
            var saved = await env.Attachments(store).AddAsync(env.Owner1, contract, paper);
            Assert.Equal(1, saved.Value!.PaperVersion);
            Assert.Equal(AttachmentOutcome.ConcurrentUpdate,
                (await env.Attachments(store).AddAsync(env.Owner1, contract, paper)).Outcome);
            await env.Attachments(store).AddAsync(env.Owner1, contract, Pdf("signed.pdf"));
            var files = await env.Attachments(store).ListAsync(env.Owner1, contract);
            Assert.Equal(2, files.Items!.Count);
            var changed = await env.Contracts().UpdateAsync(env.Owner1, contract, 3,
                Input(customer) with { ServiceTerms = "Dịch vụ khác" });
            Assert.Equal(ContractOutcome.Success, changed.Outcome);
            var latest = await env.Attachments(store).ListAsync(env.Owner1, contract);
            Assert.Equal("signed.pdf", Assert.Single(latest.Items!).FileName);
            Assert.Equal(2, store.Count);
        });
    }

    [PostgresFact]
    public async Task OwnerAddsAPdfAndItIsListedAuditedAndStored() // CTR-AC-06
    {
        await ServiceEnv.RunAsync(async env =>
        {
            var store = new InMemoryFileStore();
            var (_, contract) = await DraftAsync(env);

            var added = await env.Attachments(store).AddAsync(env.Owner1, contract, Pdf(@"C:\x\hop dong.pdf"));

            Assert.Equal(AttachmentOutcome.Success, added.Outcome);
            Assert.Equal("hop dong.pdf", added.Value!.FileName);
            Assert.Equal("application/pdf", added.Value.ContentType);
            Assert.Equal("sales1", added.Value.UploadedByUserName);
            var list = await env.Attachments(store).ListAsync(env.Owner1, contract);
            Assert.Equal(added.Value.Id, Assert.Single(list.Items!).Id);
            Assert.Equal(1, store.Count);

            await using var db = env.NewContext();
            var audit = await db.AuditRecords.AsNoTracking().SingleAsync(a => a.Action == "CONTRACT_ATTACHMENT_ADD");
            Assert.Equal(contract, audit.TargetId);
            Assert.DoesNotContain("StorageKey", audit.AfterJson);
            var row = await db.ContractAttachments.AsNoTracking().SingleAsync();
            Assert.DoesNotContain(row.StorageKey, audit.AfterJson);
            Assert.True(store.Has(row.StorageKey));
        });
    }

    [PostgresFact]
    public async Task InvalidFilesAreRejectedWithoutAnyStoredFileMetadataOrAudit() // CTR-AC-06
    {
        await ServiceEnv.RunAsync(async env =>
        {
            var store = new InMemoryFileStore();
            var (_, contract) = await DraftAsync(env);
            var service = env.Attachments(store);

            var empty = await service.AddAsync(env.Owner1, contract, new AttachmentUpload("a.pdf", "application/pdf", []));
            var huge = await service.AddAsync(env.Owner1, contract, Pdf(extra: AttachmentValidator.MaxBytes));
            var fake = await service.AddAsync(env.Owner1, contract,
                new AttachmentUpload("a.pdf", "application/pdf", [0x50, 0x4B, 3, 4]));
            var missing = await service.AddAsync(env.Owner1, contract, new AttachmentUpload(null, null, null));

            Assert.All(new[] { empty, huge, fake, missing }, r => Assert.Equal(AttachmentOutcome.InvalidFile, r.Outcome));
            Assert.Equal(new[] { "EMPTY", "TOO_LARGE", "NOT_PDF", "MISSING" },
                new[] { empty.FileError, huge.FileError, fake.FileError, missing.FileError });
            Assert.Equal(0, store.Count);
            await using var db = env.NewContext();
            Assert.Equal(0, await db.ContractAttachments.CountAsync());
            Assert.Equal(0, await db.AuditRecords.CountAsync(a => a.Action.StartsWith("CONTRACT_ATTACHMENT")));
        });
    }

    [PostgresFact]
    public async Task AFailingStoreLeavesNoMetadataAndNoAudit() // CTR-AC-08
    {
        await ServiceEnv.RunAsync(async env =>
        {
            var store = new InMemoryFileStore { FailOnSave = true };
            var (_, contract) = await DraftAsync(env);

            await Assert.ThrowsAsync<IOException>(() => env.Attachments(store).AddAsync(env.Owner1, contract, Pdf()));

            await using var db = env.NewContext();
            Assert.Equal(0, await db.ContractAttachments.CountAsync());
            Assert.Equal(0, await db.AuditRecords.CountAsync(a => a.Action.StartsWith("CONTRACT_ATTACHMENT")));
            Assert.Equal(0, store.Count);
        });
    }

    [PostgresFact]
    public async Task AtMostTenActiveFilesEvenWhenUploadsRace() // CTR-BR-03
    {
        await ServiceEnv.RunAsync(async env =>
        {
            var store = new InMemoryFileStore();
            var (_, contract) = await DraftAsync(env);

            var results = await Task.WhenAll(Enumerable.Range(0, 13).Select(i =>
                env.Attachments(store).AddAsync(env.Owner1, contract, Pdf($"f{i}.pdf"))));

            Assert.Equal(10, results.Count(r => r.Outcome == AttachmentOutcome.Success));
            Assert.Equal(3, results.Count(r => r.Outcome == AttachmentOutcome.LimitReached));
            Assert.Equal(10, store.Count); // rejected uploads stored nothing
            await using var db = env.NewContext();
            Assert.Equal(10, await db.ContractAttachments.CountAsync(f => f.RemovedAtUtc == null));
            Assert.Equal(10, await db.AuditRecords.CountAsync(a => a.Action == "CONTRACT_ATTACHMENT_ADD"));

            // Replacing is still possible at the limit and keeps the count at ten.
            var first = (await env.Attachments(store).ListAsync(env.Owner1, contract)).Items![0];
            var replaced = await env.Attachments(store).ReplaceAsync(env.Owner1, contract, first.Id, Pdf("new.pdf"));
            Assert.Equal(AttachmentOutcome.Success, replaced.Outcome);
            Assert.Equal(10, (await env.Attachments(store).ListAsync(env.Owner1, contract)).Items!.Count);
        });
    }

    [PostgresFact]
    public async Task ReplaceKeepsHistoryAndRemoveIsSoft() // CTR-AC-09, CTR-AC-10
    {
        await ServiceEnv.RunAsync(async env =>
        {
            var store = new InMemoryFileStore();
            var (_, contract) = await DraftAsync(env);
            var original = (await env.Attachments(store).AddAsync(env.Owner1, contract, Pdf("v1.pdf"))).Value!;

            var replaced = (await env.Attachments(store).ReplaceAsync(env.Owner1, contract, original.Id, Pdf("v2.pdf"))).Value!;

            var list = (await env.Attachments(store).ListAsync(env.Owner1, contract)).Items!;
            Assert.Equal(replaced.Id, Assert.Single(list).Id);
            Assert.Equal("v2.pdf", list[0].FileName);
            Assert.Equal(AttachmentOutcome.AttachmentNotFound,
                (await env.Attachments(store).DownloadAsync(env.Owner1, contract, original.Id)).Outcome);
            Assert.Equal(AttachmentOutcome.AttachmentNotFound,
                (await env.Attachments(store).ReplaceAsync(env.Owner1, contract, original.Id, Pdf())).Outcome);
            Assert.Equal(2, store.Count); // the replaced file's bytes are kept

            Assert.Equal(AttachmentOutcome.Success, (await env.Attachments(store).RemoveAsync(env.Owner1, contract, replaced.Id)).Outcome);
            Assert.Empty((await env.Attachments(store).ListAsync(env.Owner1, contract)).Items!);
            Assert.Equal(AttachmentOutcome.AttachmentNotFound,
                (await env.Attachments(store).RemoveAsync(env.Owner1, contract, replaced.Id)).Outcome);
            Assert.Equal(2, store.Count);

            await using var db = env.NewContext();
            var rows = await db.ContractAttachments.AsNoTracking().ToListAsync();
            Assert.Equal(2, rows.Count);
            var oldRow = rows.Single(r => r.Id == original.Id);
            Assert.Equal(replaced.Id, oldRow.ReplacedByAttachmentId);
            Assert.NotNull(oldRow.RemovedAtUtc);
            Assert.Equal(env.Owner1, oldRow.RemovedByAccountId);
            Assert.NotNull(rows.Single(r => r.Id == replaced.Id).RemovedAtUtc);
            var actions = await db.AuditRecords.AsNoTracking().Where(a => a.Action.StartsWith("CONTRACT_ATTACHMENT"))
                .OrderBy(a => a.OccurredAtUtc).Select(a => a.Action).ToListAsync();
            Assert.Equal(new[] { "CONTRACT_ATTACHMENT_ADD", "CONTRACT_ATTACHMENT_REPLACE", "CONTRACT_ATTACHMENT_REMOVE" }, actions);
            var replace = await db.AuditRecords.AsNoTracking().SingleAsync(a => a.Action == "CONTRACT_ATTACHMENT_REPLACE");
            Assert.Contains("v1.pdf", replace.BeforeJson);
            Assert.Contains("v2.pdf", replace.AfterJson);
        });
    }

    [PostgresFact]
    public async Task OnlyTheOwnerOfAnEditableDraftOfAnActiveCustomerMayChangeFiles() // CTR-AC-08, 09, 10
    {
        await ServiceEnv.RunAsync(async env =>
        {
            var store = new InMemoryFileStore();
            var (customer, contract) = await DraftAsync(env);
            var file = (await env.Attachments(store).AddAsync(env.Owner1, contract, Pdf())).Value!;

            Assert.Equal(AttachmentOutcome.ContractNotFound, (await env.Attachments(store).AddAsync(env.Owner2, contract, Pdf())).Outcome);
            Assert.Equal(AttachmentOutcome.ContractNotFound, (await env.Attachments(store).RemoveAsync(env.Owner2, contract, file.Id)).Outcome);
            Assert.Equal(AttachmentOutcome.Forbidden, (await env.Attachments(store).AddAsync(env.Admin, contract, Pdf())).Outcome);
            Assert.Equal(AttachmentOutcome.ContractNotFound, (await env.Attachments(store).AddAsync(env.Owner1, Guid.NewGuid(), Pdf())).Outcome);

            await env.SetStatusAsync(contract, "Submitted");
            Assert.Equal(AttachmentOutcome.NotEditable, (await env.Attachments(store).AddAsync(env.Owner1, contract, Pdf())).Outcome);
            Assert.Equal(AttachmentOutcome.NotEditable, (await env.Attachments(store).ReplaceAsync(env.Owner1, contract, file.Id, Pdf())).Outcome);
            Assert.Equal(AttachmentOutcome.NotEditable, (await env.Attachments(store).RemoveAsync(env.Owner1, contract, file.Id)).Outcome);
            await env.SetStatusAsync(contract, "Draft");

            await env.Customers().SuspendAsync(env.Owner1, customer, null);
            Assert.Equal(AttachmentOutcome.CustomerSuspended, (await env.Attachments(store).AddAsync(env.Owner1, contract, Pdf())).Outcome);
            Assert.Equal(AttachmentOutcome.CustomerSuspended, (await env.Attachments(store).ReplaceAsync(env.Owner1, contract, file.Id, Pdf())).Outcome);
            Assert.Equal(AttachmentOutcome.CustomerSuspended, (await env.Attachments(store).RemoveAsync(env.Owner1, contract, file.Id)).Outcome);

            Assert.Equal(1, store.Count);
            await using var db = env.NewContext();
            Assert.Equal(1, await db.ContractAttachments.CountAsync(f => f.RemovedAtUtc == null));
            Assert.Equal(1, await db.AuditRecords.CountAsync(a => a.Action.StartsWith("CONTRACT_ATTACHMENT")));
        });
    }

    [PostgresFact]
    public async Task DownloadFollowsViewScopeAndStillWorksWhileTheCustomerIsSuspended() // CTR-AC-05, 07
    {
        await ServiceEnv.RunAsync(async env =>
        {
            var store = new InMemoryFileStore();
            var (customer, contract) = await DraftAsync(env);
            var upload = Pdf("hd.pdf", extra: 50);
            var file = (await env.Attachments(store).AddAsync(env.Owner1, contract, upload)).Value!;
            await env.Customers().SuspendAsync(env.Owner1, customer, null);

            foreach (var viewer in new[] { env.Owner1, env.Admin })
            {
                var (outcome, download) = await env.Attachments(store).DownloadAsync(viewer, contract, file.Id);
                Assert.Equal(AttachmentOutcome.Success, outcome);
                await using var content = download!.Content;
                using var copy = new MemoryStream();
                await content.CopyToAsync(copy);
                Assert.Equal(upload.Content, copy.ToArray());
                Assert.Equal("hd.pdf", download.FileName);
            }
            Assert.Equal(AttachmentOutcome.ContractNotFound, (await env.Attachments(store).DownloadAsync(env.Owner2, contract, file.Id)).Outcome);
            Assert.True((await env.Attachments(store).ListAsync(env.Owner2, contract)).NotFound);
            Assert.Equal(AttachmentOutcome.AttachmentNotFound,
                (await env.Attachments(store).DownloadAsync(env.Owner1, contract, Guid.NewGuid())).Outcome);
        });
    }

    [PostgresFact]
    public async Task UploadsRacingWithASuspensionAreSplitCleanlyAndLeaveNoOrphans() // CTR-AC-08
    {
        await ServiceEnv.RunAsync(async env =>
        {
            var store = new InMemoryFileStore();
            var (customer, contract) = await DraftAsync(env);

            var uploads = Enumerable.Range(0, 6).Select(i =>
                env.Attachments(store).AddAsync(env.Owner1, contract, Pdf($"f{i}.pdf"))).ToList();
            var suspend = env.Customers().SuspendAsync(env.Owner1, customer, null);
            var results = await Task.WhenAll(uploads);
            Assert.Equal(CustomerOutcome.Success, (await suspend).Outcome);

            Assert.All(results, r => Assert.True(
                r.Outcome is AttachmentOutcome.Success or AttachmentOutcome.CustomerSuspended, r.Outcome.ToString()));
            var succeeded = results.Count(r => r.Outcome == AttachmentOutcome.Success);
            Assert.Equal(succeeded, store.Count);
            await using var db = env.NewContext();
            Assert.Equal(succeeded, await db.ContractAttachments.CountAsync());
            var suspendedAt = (await db.AuditRecords.AsNoTracking().SingleAsync(a => a.Action == "CUSTOMER_SUSPEND")).OccurredAtUtc;
            var times = await db.AuditRecords.AsNoTracking().Where(a => a.Action == "CONTRACT_ATTACHMENT_ADD")
                .Select(a => a.OccurredAtUtc).ToListAsync();
            Assert.All(times, time => Assert.True(time <= suspendedAt));
        });
    }
}
