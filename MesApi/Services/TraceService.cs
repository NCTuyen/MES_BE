using Microsoft.EntityFrameworkCore;
using MesApi.Data;
using MesApi.DTOs;

namespace MesApi.Services;

public class TraceService : ITraceService
{
    private readonly MesDbContext _db;

    public TraceService(MesDbContext db) => _db = db;

    // ── GET /trace?product_code={code} ───────────────────────────────────────
    /// <summary>
    /// Full product life-history: joins Product → WorkOrders → Lines → Shifts
    ///                                         → MaterialInputs
    ///                                         → ProductionLogs
    /// </summary>
    public async Task<ApiResponse<ProductTraceDto>> GetByProductCodeAsync(string productCode)
    {
        var product = await _db.Products
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.ProductCode == productCode);

        if (product is null)
            return ApiResponse<ProductTraceDto>.Fail($"Product '{productCode}' not found.");

        // Load all WOs for this product with related data
        var workOrders = await _db.WorkOrders
            .AsNoTracking()
            .Include(w => w.Line)
            .Include(w => w.Shift)
            .Include(w => w.MaterialInputs)
            .Include(w => w.ProductionLogs.OrderBy(l => l.LogTime))
            .Where(w => w.ProductId == product.ProductId)
            .OrderByDescending(w => w.CreatedAt)
            .ToListAsync();

        var woDtos = workOrders.Select(wo => new WorkOrderTraceDto(
            WorkOrderId:  wo.WorkOrderId,
            WONumber:     wo.WONumber,
            Status:       wo.Status,
            LineCode:     wo.Line.LineCode,
            LineName:     wo.Line.LineName,
            ShiftName:    wo.Shift?.ShiftName,
            ActualStartAt: wo.ActualStartAt,
            ActualEndAt:   wo.ActualEndAt,
            ActualQty:    wo.ActualQty,
            ScrapQty:     wo.ScrapQty,

            Materials: wo.MaterialInputs
                .OrderBy(m => m.InputAt)
                .Select(m => new MaterialSummaryDto(
                    m.MaterialInputId,
                    m.MaterialCode,
                    m.MaterialName,
                    m.LotNumber,
                    m.Supplier,
                    m.ActualQty,
                    m.Unit,
                    m.InputAt
                )).ToList(),

            Events: wo.ProductionLogs
                .Select(l => new ProductionEventDto(
                    l.ProductionLogId,
                    l.LogTime,
                    l.EventType,
                    l.GoodQty,
                    l.ScrapQty,
                    l.SerialNumber,
                    l.OperatorName,
                    l.StationCode,
                    l.FailureCode,
                    l.Remark
                )).ToList()
        )).ToList();

        var result = new ProductTraceDto(
            ProductCode: product.ProductCode,
            ProductName: product.ProductName,
            WorkOrders:  woDtos
        );

        return ApiResponse<ProductTraceDto>.Ok(result,
            $"Found {workOrders.Count} work order(s) for product '{productCode}'.");
    }
}
