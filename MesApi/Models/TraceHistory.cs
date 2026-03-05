namespace MesApi.Models;

public class TraceHistory
{
    public int TraceId { get; set; }
    public int WorkOrderId { get; set; }
    public int? ProductionLogId { get; set; }
    public int? MaterialInputId { get; set; }

    public string? SerialNumber { get; set; }
    public string? LotNumber { get; set; }         // output lot
    public string? MaterialCode { get; set; }
    public string? MaterialLotNumber { get; set; }

    /// <summary>Produced|Scrapped|MaterialConsumed|QCPassed|QCFailed|Reworked</summary>
    public string TraceType { get; set; } = string.Empty;

    public DateTime OccurredAt { get; set; } = DateTime.UtcNow;
    public string? OperatorId { get; set; }
    public string? StationCode { get; set; }
    public string? Remark { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Navigation
    public WorkOrder WorkOrder { get; set; } = null!;
    public ProductionLog? ProductionLog { get; set; }
    public MaterialInput? MaterialInput { get; set; }
}
