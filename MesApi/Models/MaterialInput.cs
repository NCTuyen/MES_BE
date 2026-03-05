namespace MesApi.Models;

public class MaterialInput
{
    public int MaterialInputId { get; set; }
    public int WorkOrderId { get; set; }

    public string MaterialCode { get; set; } = string.Empty;
    public string MaterialName { get; set; } = string.Empty;
    public string? LotNumber { get; set; }
    public string? BatchNumber { get; set; }
    public string? Supplier { get; set; }

    public decimal PlannedQty { get; set; } = 0;
    public decimal ActualQty { get; set; } = 0;
    public string Unit { get; set; } = "PCS";

    public DateTime InputAt { get; set; } = DateTime.UtcNow;
    public string? InputBy { get; set; }
    public string? StationCode { get; set; }
    public string? Remark { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Navigation
    public WorkOrder WorkOrder { get; set; } = null!;
    public ICollection<TraceHistory> TraceHistories { get; set; } = new List<TraceHistory>();
}
