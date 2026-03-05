using Microsoft.AspNetCore.Mvc;
using MesApi.DTOs;
using MesApi.Services;

namespace MesApi.Controllers;

[ApiController]
[Route("workorders")]
[Produces("application/json")]
public class WorkOrderController : ControllerBase
{
    private readonly IWorkOrderService _svc;

    public WorkOrderController(IWorkOrderService svc) => _svc = svc;

    /// <summary>Tạo lệnh sản xuất mới (Status mặc định: New)</summary>
    [HttpPost]
    [ProducesResponseType(typeof(ApiResponse<WorkOrderDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse<WorkOrderDto>), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Create([FromBody] CreateWorkOrderRequest request)
    {
        var result = await _svc.CreateAsync(request);
        return result.Success
            ? StatusCode(StatusCodes.Status201Created, result)
            : BadRequest(result);
    }

    /// <summary>Bắt đầu WO → Status = InProgress, ghi ProductionLog[Start]</summary>
    [HttpPost("start")]
    [ProducesResponseType(typeof(ApiResponse<WorkOrderDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<WorkOrderDto>), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Start([FromBody] StartWorkOrderRequest request)
    {
        var result = await _svc.StartAsync(request);
        return result.Success ? Ok(result) : BadRequest(result);
    }

    /// <summary>Hoàn thành WO → Status = Completed, ghi ProductionLog[Stop]</summary>
    [HttpPost("complete")]
    [ProducesResponseType(typeof(ApiResponse<WorkOrderDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<WorkOrderDto>), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Complete([FromBody] CompleteWorkOrderRequest request)
    {
        var result = await _svc.CompleteAsync(request);
        return result.Success ? Ok(result) : BadRequest(result);
    }

    /// <summary>Lấy danh sách Work Orders. Tùy chọn lọc theo EventType (trong ProductionLogs)</summary>
    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<List<WorkOrderDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<List<WorkOrderDto>>), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> List([FromQuery] string? eventType)
    {
        var result = await _svc.GetListAsync(eventType);
        return result.Success ? Ok(result) : BadRequest(result);
    }
}
