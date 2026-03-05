namespace MesApi.DTOs;

// ── Generic API Response ──────────────────────────────────────────────────────
public class ApiResponse<T>
{
    public bool Success { get; set; }
    public T? Data { get; set; }
    public string Message { get; set; } = string.Empty;

    public static ApiResponse<T> Ok(T data, string message = "") =>
        new() { Success = true, Data = data, Message = message };

    public static ApiResponse<T> Fail(string message) =>
        new() { Success = false, Data = default, Message = message };
}

// ── WorkOrder DTOs ────────────────────────────────────────────────────────────
public record CreateWorkOrderRequest(
    string WONumber,
    int ProductId,
    int LineId,
    int? ShiftId,
    decimal PlannedQty,
    DateTime? PlannedStartAt,
    DateTime? PlannedEndAt,
    string? Remark,
    string? CreatedBy
);

public record StartWorkOrderRequest(
    int WorkOrderId,
    string? OperatorId,
    string? OperatorName,
    string? StationCode,
    string? MachineCode
);

public record CompleteWorkOrderRequest(
    int WorkOrderId,
    string? Remark
);

public record WorkOrderDto(
    int WorkOrderId,
    string WONumber,
    string ProductCode,
    string ProductName,
    string LineCode,
    string LineName,
    string? ShiftName,
    decimal PlannedQty,
    decimal ActualQty,
    decimal ScrapQty,
    string Status,
    DateTime? PlannedStartAt,
    DateTime? PlannedEndAt,
    DateTime? ActualStartAt,
    DateTime? ActualEndAt,
    string? Remark,
    DateTime CreatedAt
);

// ── Material Scan DTO ─────────────────────────────────────────────────────────
public record ScanMaterialRequest(
    int WorkOrderId,
    string MaterialCode,
    string MaterialName,
    string? LotNumber,
    string? BatchNumber,
    string? Supplier,
    decimal ActualQty,
    decimal PlannedQty,
    string? Unit,
    string? StationCode,
    string? InputBy
);

public record MaterialInputDto(
    int MaterialInputId,
    int WorkOrderId,
    string WONumber,
    string MaterialCode,
    string MaterialName,
    string? LotNumber,
    string? BatchNumber,
    string? Supplier,
    decimal ActualQty,
    string Unit,
    DateTime InputAt,
    string? InputBy
);

// ── Hourly Production ─────────────────────────────────────────────────────────
public record HourlyProductionDto(
    string Hour,         // "2026-03-02 06:00"
    decimal GoodQty,
    decimal ScrapQty,
    int EventCount
);

// ── Production record (write) ───────────────────────────────────────────────
public record ProductionRecordRequest(
    int WorkOrderId,
    decimal GoodQty,
    decimal ScrapQty,
    string? Operator
);

public record ProductionRecordResponseDto(
    string Message,
    decimal ActualQty,
    decimal ScrapQty,
    string Status
);

// ── Trace ─────────────────────────────────────────────────────────────────────
public record ProductTraceDto(
    string ProductCode,
    string ProductName,
    List<WorkOrderTraceDto> WorkOrders
);

public record WorkOrderTraceDto(
    int WorkOrderId,
    string WONumber,
    string Status,
    string LineCode,
    string LineName,
    string? ShiftName,
    DateTime? ActualStartAt,
    DateTime? ActualEndAt,
    decimal ActualQty,
    decimal ScrapQty,
    List<MaterialSummaryDto> Materials,
    List<ProductionEventDto> Events
);

public record MaterialSummaryDto(
    int MaterialInputId,
    string MaterialCode,
    string MaterialName,
    string? LotNumber,
    string? Supplier,
    decimal ActualQty,
    string Unit,
    DateTime InputAt
);

public record ProductionEventDto(
    int ProductionLogId,
    DateTime LogTime,
    string EventType,
    decimal GoodQty,
    decimal ScrapQty,
    string? SerialNumber,
    string? OperatorName,
    string? StationCode,
    string? FailureCode,
    string? Remark
);
