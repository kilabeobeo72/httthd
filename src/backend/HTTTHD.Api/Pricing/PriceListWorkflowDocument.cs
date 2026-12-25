using HTTTHD.Api.Data;
using HTTTHD.Api.Identity.Audit;
using HTTTHD.Api.Workflow;
using Microsoft.EntityFrameworkCore;

namespace HTTTHD.Api.Pricing;

public sealed class PriceListWorkflowDocument(AppDbContext db, PriceListService prices, AuditWriter audit)
    : IWorkflowDocumentHandler
{
    public string DocumentType => "PriceList";
    public string ViewPermission => "PRICELIST_VIEW";
    public string SubmitPermission => "PRICELIST_SUBMIT";
    public string ErrorPrefix => "PRICELIST";

    public async Task<WorkflowDocument> VisibleAsync(Guid actor, Guid id, CancellationToken ct)
    {
        var row = await prices.VisibleAsync(actor, id, ct); return ToDocument(row);
    }

    public async Task<WorkflowDocument> LockAsync(Guid id, CancellationToken ct) => ToDocument(await prices.LockAsync(id, ct));

    public async Task<string> SnapshotAsync(WorkflowDocument document, CancellationToken ct)
    {
        var row = await db.PriceLists.AsNoTracking().SingleAsync(item => item.Id == document.Id, ct);
        await prices.ValidateForSubmitAsync(row, ct);
        return WorkflowJson.Serialize(PriceListService.Snapshot(row));
    }

    public async Task<WorkflowDocument> TransitionAsync(Guid id, string status, Guid actor, DateTimeOffset now, CancellationToken ct)
    {
        var row = await prices.TransitionAsync(id, status, actor, ct);
        await audit.WriteAsync(actor, "PRICELIST_STATUS", "PriceList", id, null, PriceListService.Snapshot(row), null, ct,
            DocumentType, id);
        return ToDocument(row);
    }

    private static WorkflowDocument ToDocument(PriceList row) => new(row.Id, row.Code, row.OwnerAccountId, row.Status, row.Version);
}
