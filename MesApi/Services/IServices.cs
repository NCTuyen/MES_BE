using MesApi.DTOs;

namespace MesApi.Services;

public interface IWorkOrderService
{
    Task<ApiResponse<WorkOrderDto>> CreateAsync(CreateWorkOrderRequest request);
    Task<ApiResponse<WorkOrderDto>> StartAsync(StartWorkOrderRequest request);
    Task<ApiResponse<WorkOrderDto>> CompleteAsync(CompleteWorkOrderRequest request);
    Task<ApiResponse<List<WorkOrderDto>>> GetListAsync(string? eventType);
}

public interface IMaterialService
{
    Task<ApiResponse<MaterialInputDto>> ScanAsync(ScanMaterialRequest request);
}

public interface IProductionService
{
    Task<ApiResponse<List<HourlyProductionDto>>> GetHourlyAsync(int? workOrderId, DateTime? from, DateTime? to);
    Task<ApiResponse<ProductionRecordResponseDto>> RecordAsync(ProductionRecordRequest req);
}

public interface ITraceService
{
    Task<ApiResponse<ProductTraceDto>> GetByProductCodeAsync(string productCode);
}
