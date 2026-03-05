using Microsoft.AspNetCore.Mvc;
using MesApi.DTOs;
using MesApi.Services;

namespace MesApi.Controllers;

[ApiController]
[Route("material")]
[Produces("application/json")]
public class MaterialController : ControllerBase
{
    private readonly IMaterialService _svc;

    public MaterialController(IMaterialService svc) => _svc = svc;

    /// <summary>
    /// Quét / tiếp nhận nguyên vật liệu vào WorkOrder.
    /// Kiểm tra WO tồn tại, lưu MaterialInput + TraceHistory.
    /// </summary>
    [HttpPost("scan")]
    [ProducesResponseType(typeof(ApiResponse<MaterialInputDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse<MaterialInputDto>), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Scan([FromBody] ScanMaterialRequest request)
    {
        var result = await _svc.ScanAsync(request);
        return result.Success
            ? StatusCode(StatusCodes.Status201Created, result)
            : BadRequest(result);
    }
}
