using Microsoft.AspNetCore.Mvc;
using MesApi.DTOs;
using MesApi.Services;

namespace MesApi.Controllers;

[ApiController]
[Route("trace")]
[Produces("application/json")]
public class TraceController : ControllerBase
{
    private readonly ITraceService _svc;

    public TraceController(ITraceService svc) => _svc = svc;

    /// <summary>
    /// Toàn bộ 'lịch sử cuộc đời' của sản phẩm theo ProductCode.
    /// Trả về: thông tin Product → danh sách WorkOrder → Line → Shift
    ///         → danh sách NVL đầu vào (MaterialInput)
    ///         → danh sách sự kiện sản xuất (ProductionLog).
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<ProductTraceDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<ProductTraceDto>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetTrace([FromQuery(Name = "product_code")] string productCode)
    {
        if (string.IsNullOrWhiteSpace(productCode))
            return BadRequest(ApiResponse<ProductTraceDto>.Fail("product_code is required."));

        var result = await _svc.GetByProductCodeAsync(productCode);
        return result.Success ? Ok(result) : NotFound(result);
    }
}
