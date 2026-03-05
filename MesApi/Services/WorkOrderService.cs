using Microsoft.EntityFrameworkCore;
using MesApi.Data;
using MesApi.DTOs;
using MesApi.Models;

namespace MesApi.Services;

public class WorkOrderService : IWorkOrderService
{
    private readonly MesDbContext _db;
    private readonly ILogger<WorkOrderService> _logger;

    public WorkOrderService(MesDbContext db, ILogger<WorkOrderService> logger)
    {
        _db = db;
        _logger = logger;
    }

    // ── GET /workorders?eventType=... ─────────────────────────────────────────────
    public async Task<ApiResponse<List<WorkOrderDto>>> GetListAsync(string? eventType)
    {
        var query = _db.WorkOrders
            .Include(w => w.Product)
            .Include(w => w.Line)
            .Include(w => w.Shift)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(eventType))
        {
            // Filter work orders that have at least one ProductionLog with the specified EventType
            query = query.Where(w => _db.ProductionLogs.Any(pl => pl.WorkOrderId == w.WorkOrderId && pl.EventType == eventType));
        }

        var list = await query
            .OrderByDescending(w => w.CreatedAt)
            .Select(w => new WorkOrderDto(
                w.WorkOrderId,
                w.WONumber,
                w.Product.ProductCode,
                w.Product.ProductName,
                w.Line.LineCode,
                w.Line.LineName,
                w.Shift != null ? w.Shift.ShiftName : null,
                w.PlannedQty,
                w.ActualQty,
                w.ScrapQty,
                w.Status,
                w.PlannedStartAt,
                w.PlannedEndAt,
                w.ActualStartAt,
                w.ActualEndAt,
                w.Remark,
                w.CreatedAt
            ))
            .ToListAsync();

        return ApiResponse<List<WorkOrderDto>>.Ok(list);
    }

    // ── POST /workorders ──────────────────────────────────────────────────────
    public async Task<ApiResponse<WorkOrderDto>> CreateAsync(CreateWorkOrderRequest req)
    {
        // Validation: duplicate WO number
        if (await _db.WorkOrders.AnyAsync(w => w.WONumber == req.WONumber))
            return ApiResponse<WorkOrderDto>.Fail($"WO number '{req.WONumber}' already exists.");

        if (!await _db.Products.AnyAsync(p => p.ProductId == req.ProductId))
            return ApiResponse<WorkOrderDto>.Fail($"Product #{req.ProductId} not found.");

        if (!await _db.Lines.AnyAsync(l => l.LineId == req.LineId))
            return ApiResponse<WorkOrderDto>.Fail($"Line #{req.LineId} not found.");

        if (req.PlannedQty <= 0)
            return ApiResponse<WorkOrderDto>.Fail("PlannedQty must be greater than 0.");

        var wo = new WorkOrder
        {
            WONumber     = req.WONumber,
            ProductId    = req.ProductId,
            LineId       = req.LineId,
            ShiftId      = req.ShiftId,
            PlannedQty   = req.PlannedQty,
            Status       = "New",
            PlannedStartAt = req.PlannedStartAt,
            PlannedEndAt   = req.PlannedEndAt,
            Remark       = req.Remark,
            CreatedBy    = req.CreatedBy,
            CreatedAt    = DateTime.UtcNow,
            UpdatedAt    = DateTime.UtcNow
        };

        _db.WorkOrders.Add(wo);
        await _db.SaveChangesAsync();

        var dto = await BuildWoDto(wo.WorkOrderId);
        return ApiResponse<WorkOrderDto>.Ok(dto!, $"Work Order '{wo.WONumber}' created successfully.");
    }

    // ── POST /workorders/start ────────────────────────────────────────────────
    public async Task<ApiResponse<WorkOrderDto>> StartAsync(StartWorkOrderRequest req)
    {
        var wo = await _db.WorkOrders
            .Include(w => w.Product)
            .Include(w => w.Line)
            .Include(w => w.Shift)
            .FirstOrDefaultAsync(w => w.WorkOrderId == req.WorkOrderId);

        if (wo is null)
            return ApiResponse<WorkOrderDto>.Fail($"WorkOrder #{req.WorkOrderId} not found.");

        if (wo.Status is "InProgress")
            return ApiResponse<WorkOrderDto>.Fail($"WorkOrder '{wo.WONumber}' is already In Progress.");

        if (wo.Status is "Completed" or "Cancelled")
            return ApiResponse<WorkOrderDto>.Fail($"Cannot start a WorkOrder with status '{wo.Status}'.");

        wo.Status       = "InProgress";
        wo.ActualStartAt = DateTime.UtcNow;
        wo.UpdatedAt     = DateTime.UtcNow;

        // First ProductionLog entry
        var log = new ProductionLog
        {
            WorkOrderId  = wo.WorkOrderId,
            LineId       = wo.LineId,
            ShiftId      = wo.ShiftId,
            EventType    = "Start",
            LogTime      = DateTime.UtcNow,
            OperatorId   = req.OperatorId,
            OperatorName = req.OperatorName,
            StationCode  = req.StationCode,
            MachineCode  = req.MachineCode,
            Remark       = $"WO '{wo.WONumber}' started.",
            CreatedAt    = DateTime.UtcNow
        };

        _db.ProductionLogs.Add(log);
        await _db.SaveChangesAsync();

        var dto = await BuildWoDto(wo.WorkOrderId);
        return ApiResponse<WorkOrderDto>.Ok(dto!, $"WorkOrder '{wo.WONumber}' is now In Progress.");
    }

    // ── POST /workorders/complete ─────────────────────────────────────────────
    public async Task<ApiResponse<WorkOrderDto>> CompleteAsync(CompleteWorkOrderRequest req)
    {
        var wo = await _db.WorkOrders
            .Include(w => w.Product)
            .Include(w => w.Line)
            .Include(w => w.Shift)
            .FirstOrDefaultAsync(w => w.WorkOrderId == req.WorkOrderId);

        if (wo is null)
            return ApiResponse<WorkOrderDto>.Fail($"WorkOrder #{req.WorkOrderId} not found.");

        if (wo.Status == "Completed")
            return ApiResponse<WorkOrderDto>.Fail($"WorkOrder '{wo.WONumber}' is already Completed.");

        if (wo.Status != "InProgress")
            return ApiResponse<WorkOrderDto>.Fail($"WorkOrder must be 'InProgress' to complete. Current: '{wo.Status}'.");

        // Sum up actual qty from ProductionLog
        var totals = await _db.ProductionLogs
            .Where(l => l.WorkOrderId == wo.WorkOrderId && l.EventType == "Output")
            .GroupBy(_ => 1)
            .Select(g => new { Good = g.Sum(l => l.GoodQty), Scrap = g.Sum(l => l.ScrapQty) })
            .FirstOrDefaultAsync();

        wo.ActualQty   = totals?.Good  ?? wo.ActualQty;
        wo.ScrapQty    = totals?.Scrap ?? wo.ScrapQty;
        wo.Status      = "Completed";
        wo.ActualEndAt = DateTime.UtcNow;
        wo.UpdatedAt   = DateTime.UtcNow;
        if (req.Remark is not null) wo.Remark = req.Remark;

        // Final ProductionLog entry
        var log = new ProductionLog
        {
            WorkOrderId  = wo.WorkOrderId,
            LineId       = wo.LineId,
            ShiftId      = wo.ShiftId,
            EventType    = "Stop",
            LogTime      = DateTime.UtcNow,
            Remark       = req.Remark ?? $"WO '{wo.WONumber}' completed.",
            CreatedAt    = DateTime.UtcNow
        };
        _db.ProductionLogs.Add(log);
        await _db.SaveChangesAsync();

        var dto = await BuildWoDto(wo.WorkOrderId);
        return ApiResponse<WorkOrderDto>.Ok(dto!, $"WorkOrder '{wo.WONumber}' completed.");
    }

    // ── Helper ────────────────────────────────────────────────────────────────
    private async Task<WorkOrderDto?> BuildWoDto(int id)
    {
        return await _db.WorkOrders
            .Include(w => w.Product)
            .Include(w => w.Line)
            .Include(w => w.Shift)
            .Where(w => w.WorkOrderId == id)
            .Select(w => new WorkOrderDto(
                w.WorkOrderId,
                w.WONumber,
                w.Product.ProductCode,
                w.Product.ProductName,
                w.Line.LineCode,
                w.Line.LineName,
                w.Shift != null ? w.Shift.ShiftName : null,
                w.PlannedQty,
                w.ActualQty,
                w.ScrapQty,
                w.Status,
                w.PlannedStartAt,
                w.PlannedEndAt,
                w.ActualStartAt,
                w.ActualEndAt,
                w.Remark,
                w.CreatedAt
            ))
            .FirstOrDefaultAsync();
    }
}
