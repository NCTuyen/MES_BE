namespace MesApi.Models;

public class WorkOrder
{
    public int WorkOrderId { get; set; }
    public string WONumber { get; set; } = string.Empty;
    public int ProductId { get; set; }
    public int LineId { get; set; }
    public int? ShiftId { get; set; }

    public decimal PlannedQty { get; set; }
    public decimal ActualQty { get; set; } = 0;
    public decimal ScrapQty { get; set; } = 0;

    /// <summary>New | Released | InProgress | Completed | Cancelled | OnHold</summary>
    public string Status { get; set; } = "New";

    public DateTime? PlannedStartAt { get; set; }
    public DateTime? PlannedEndAt { get; set; }
    public DateTime? ActualStartAt { get; set; }
    public DateTime? ActualEndAt { get; set; }

    public string? Remark { get; set; }
    public string? CreatedBy { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    // Navigation
    public Product Product { get; set; } = null!;
    public Line Line { get; set; } = null!;
    public Shift? Shift { get; set; }
    public ICollection<MaterialInput> MaterialInputs { get; set; } = new List<MaterialInput>();
    public ICollection<ProductionLog> ProductionLogs { get; set; } = new List<ProductionLog>();
    public ICollection<TraceHistory> TraceHistories { get; set; } = new List<TraceHistory>();
}
