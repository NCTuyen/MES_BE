using Microsoft.AspNetCore.Mvc;
using MesApi.DTOs;
using MesApi.Services;

namespace MesApi.Controllers;

[ApiController]
[Route("production")]
[Produces("application/json")]
public class ProductionController : ControllerBase
{
    private readonly IProductionService _svc;

    public ProductionController(IProductionService svc) => _svc = svc;

    /// <summary>
    /// Sản lượng theo giờ của một WO — dữ liệu dùng cho Recharts BarChart.
    /// Trả về mảng { hour, goodQty, scrapQty, eventCount }.
    /// </summary>
    [HttpGet("hourly")]
    [ProducesResponseType(typeof(ApiResponse<List<HourlyProductionDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<List<HourlyProductionDto>>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetHourly(
        [FromQuery(Name = "woid")] int? workOrderId,
        [FromQuery(Name = "from")] DateTime? from,
        [FromQuery(Name = "to")] DateTime? to)
    {
        var result = await _svc.GetHourlyAsync(workOrderId, from, to);
        return result.Success ? Ok(result) : NotFound(result);
    }

    /// <summary>
    /// Ghi nhận sản lượng cho một WorkOrder — tạo ProductionLog[Output] và cập nhật tổng trên WorkOrder.
    /// </summary>
    [HttpPost("record")]
    [ProducesResponseType(typeof(ApiResponse<ProductionRecordResponseDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<ProductionRecordResponseDto>), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Record([FromBody] ProductionRecordRequest request)
    {
        var result = await _svc.RecordAsync(request);
        return result.Success ? Ok(result) : BadRequest(result);
    }
}
