namespace MesApi.Models;

public class Line
{
    public int LineId { get; set; }
    public string LineCode { get; set; } = string.Empty;
    public string LineName { get; set; } = string.Empty;
    public string? Location { get; set; }
    public string Status { get; set; } = "Active"; // Active | Inactive | Maintenance
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    // Navigation
    public ICollection<WorkOrder> WorkOrders { get; set; } = new List<WorkOrder>();
    public ICollection<ProductionLog> ProductionLogs { get; set; } = new List<ProductionLog>();
}
