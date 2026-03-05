using Microsoft.EntityFrameworkCore;
using MesApi.Data;
using MesApi.DTOs;

namespace MesApi.Services;

public class ProductionService : IProductionService
{
    private readonly MesDbContext _db;

    public ProductionService(MesDbContext db) => _db = db;

    // ── GET /production/hourly?woid={id}&from=...&to=... ────────────────────────
    /// <summary>
    /// Groups ProductionLog 'Output'/'Scrap' events by hour.
    /// If workOrderId is null aggregates across all WorkOrders. Optional from/to filters by LogTime.
    /// Returns data shaped for Recharts BarChart.
    /// </summary>
    public async Task<ApiResponse<List<HourlyProductionDto>>> GetHourlyAsync(int? workOrderId, DateTime? from, DateTime? to)
    {
        if (workOrderId is not null)
        {
            if (!await _db.WorkOrders.AnyAsync(w => w.WorkOrderId == workOrderId))
                return ApiResponse<List<HourlyProductionDto>>.Fail($"WorkOrder #{workOrderId} not found.");
        }

        var query = _db.ProductionLogs
            .Where(l => (l.EventType == "Output" || l.EventType == "Scrap"));

        if (workOrderId is not null)
            query = query.Where(l => l.WorkOrderId == workOrderId);

        if (from is not null)
            query = query.Where(l => l.LogTime >= from.Value);
        if (to is not null)
            query = query.Where(l => l.LogTime <= to.Value);

        var logs = await query.ToListAsync();

        var grouped = logs
            .GroupBy(l => new DateTime(
                l.LogTime.Year, l.LogTime.Month, l.LogTime.Day,
                l.LogTime.Hour, 0, 0))
            .OrderBy(g => g.Key)
            .Select(g => new HourlyProductionDto(
                Hour:       g.Key.ToString("yyyy-MM-dd HH:00"),
                GoodQty:    g.Sum(l => l.GoodQty),
                ScrapQty:   g.Sum(l => l.ScrapQty),
                EventCount: g.Count()
            ))
            .ToList();

        var msg = workOrderId is not null
            ? $"{grouped.Count} hour slots returned for WO #{workOrderId}."
            : $"{grouped.Count} hour slots returned for all WorkOrders.";

        return ApiResponse<List<HourlyProductionDto>>.Ok(grouped, msg);
    }

    // ── POST /production/record ──────────────────────────────────────────────
    public async Task<ApiResponse<ProductionRecordResponseDto>> RecordAsync(ProductionRecordRequest req)
    {
        var wo = await _db.WorkOrders.FirstOrDefaultAsync(w => w.WorkOrderId == req.WorkOrderId);
        if (wo is null)
            return ApiResponse<ProductionRecordResponseDto>.Fail($"WorkOrder #{req.WorkOrderId} not found.");

        if (wo.Status is "Completed" or "Cancelled")
            return ApiResponse<ProductionRecordResponseDto>.Fail($"WorkOrder '{wo.WONumber}' is '{wo.Status}'. Cannot record production.");

        // If not already InProgress, set to InProgress
        if (wo.Status != "InProgress")
        {
            wo.Status = "InProgress";
            if (wo.ActualStartAt is null) wo.ActualStartAt = DateTime.UtcNow;
        }

        // Create ProductionLog entry (use EventType = "Output")
        var log = new Models.ProductionLog
        {
            WorkOrderId  = req.WorkOrderId,
            LineId       = wo.LineId,
            ShiftId      = wo.ShiftId,
            EventType    = "Output",
            LogTime      = DateTime.UtcNow,
            GoodQty      = req.GoodQty,
            ScrapQty     = req.ScrapQty,
            OperatorId   = req.Operator,
            OperatorName = req.Operator,
            CreatedAt    = DateTime.UtcNow
        };

        _db.ProductionLogs.Add(log);
        await _db.SaveChangesAsync();

        // Recalculate totals from Output/Scrap logs to keep WorkOrder totals authoritative
        var totals = await _db.ProductionLogs
            .Where(l => l.WorkOrderId == wo.WorkOrderId && (l.EventType == "Output" || l.EventType == "Scrap"))
            .GroupBy(_ => 1)
            .Select(g => new { Good = g.Sum(l => l.GoodQty), Scrap = g.Sum(l => l.ScrapQty) })
            .FirstOrDefaultAsync();

        wo.ActualQty = totals?.Good ?? wo.ActualQty;
        wo.ScrapQty  = totals?.Scrap ?? wo.ScrapQty;
        wo.UpdatedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync();

        var resp = new ProductionRecordResponseDto(
            Message: "Production recorded successfully",
            ActualQty: wo.ActualQty,
            ScrapQty: wo.ScrapQty,
            Status: wo.Status
        );

        return ApiResponse<ProductionRecordResponseDto>.Ok(resp);
    }
}
