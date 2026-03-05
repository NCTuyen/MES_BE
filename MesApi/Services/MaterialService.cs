using Microsoft.EntityFrameworkCore;
using MesApi.Data;
using MesApi.DTOs;
using MesApi.Models;

namespace MesApi.Services;

public class MaterialService : IMaterialService
{
    private readonly MesDbContext _db;

    public MaterialService(MesDbContext db) => _db = db;

    // ── POST /material/scan ───────────────────────────────────────────────────
    public async Task<ApiResponse<MaterialInputDto>> ScanAsync(ScanMaterialRequest req)
    {
        // 1. WO must exist
        var wo = await _db.WorkOrders.FirstOrDefaultAsync(w => w.WorkOrderId == req.WorkOrderId);
        if (wo is null)
            return ApiResponse<MaterialInputDto>.Fail($"WorkOrder #{req.WorkOrderId} not found.");

        // 2. WO must be in a state that can receive materials
        if (wo.Status is "Completed" or "Cancelled")
            return ApiResponse<MaterialInputDto>.Fail(
                $"WorkOrder '{wo.WONumber}' is '{wo.Status}'. Cannot accept materials.");

        // 3. Save MaterialInput first to get its database-generated ID
        var mi = new MaterialInput
        {
            WorkOrderId  = req.WorkOrderId,
            MaterialCode = req.MaterialCode,
            MaterialName = req.MaterialName,
            LotNumber    = req.LotNumber,
            BatchNumber  = req.BatchNumber,
            Supplier     = req.Supplier,
            PlannedQty   = req.PlannedQty,
            ActualQty    = req.ActualQty,
            Unit         = req.Unit ?? "PCS",
            StationCode  = req.StationCode,
            InputBy      = req.InputBy,
            InputAt      = DateTime.UtcNow,
            CreatedAt    = DateTime.UtcNow
        };

        _db.MaterialInputs.Add(mi);
        await _db.SaveChangesAsync(); // mi.MaterialInputId is now set by the DB

        // 4. Write TraceHistory with the real FK (traceability for forward/backward lookup)
        _db.TraceHistories.Add(new TraceHistory
        {
            WorkOrderId       = req.WorkOrderId,
            MaterialInputId   = mi.MaterialInputId,  // real FK — no placeholder
            MaterialCode      = req.MaterialCode,
            MaterialLotNumber = req.LotNumber,
            TraceType         = "MaterialConsumed",
            OccurredAt        = DateTime.UtcNow,
            OperatorId        = req.InputBy,
            StationCode       = req.StationCode,
            CreatedAt         = DateTime.UtcNow
        });
        await _db.SaveChangesAsync();

        var dto = new MaterialInputDto(
            mi.MaterialInputId,
            mi.WorkOrderId,
            wo.WONumber,
            mi.MaterialCode,
            mi.MaterialName,
            mi.LotNumber,
            mi.BatchNumber,
            mi.Supplier,
            mi.ActualQty,
            mi.Unit,
            mi.InputAt,
            mi.InputBy
        );

        return ApiResponse<MaterialInputDto>.Ok(dto,
            $"Material '{req.MaterialCode}' (Lot: {req.LotNumber ?? "N/A"}) registered for WO '{wo.WONumber}'.");
    }
}
