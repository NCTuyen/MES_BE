namespace MesApi.Models;

public class ProductionLog
{
    public int ProductionLogId { get; set; }
    public int WorkOrderId { get; set; }
    public int LineId { get; set; }
    public int? ShiftId { get; set; }

    public DateTime LogTime { get; set; } = DateTime.UtcNow;

    /// <summary>Start|Stop|Pause|Resume|Output|Scrap|QCPass|QCFail|Alarm|Note</summary>
    public string EventType { get; set; } = string.Empty;

    public decimal GoodQty { get; set; } = 0;
    public decimal ScrapQty { get; set; } = 0;

    public string? SerialNumber { get; set; }
    public string? OperatorId { get; set; }
    public string? OperatorName { get; set; }
    public string? StationCode { get; set; }
    public string? MachineCode { get; set; }
    public string? FailureCode { get; set; }
    public string? FailureDesc { get; set; }
    public string? Remark { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Navigation
    public WorkOrder WorkOrder { get; set; } = null!;
    public Line Line { get; set; } = null!;
    public Shift? Shift { get; set; }
    public ICollection<TraceHistory> TraceHistories { get; set; } = new List<TraceHistory>();
}
