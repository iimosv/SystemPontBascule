// WB.Infrastructure/Interfaces/IDualContainerWeighingService.cs

using System;
using System.Threading.Tasks;
using WB.Infrastructure.Services;

namespace WB.Infrastructure.Interfaces
{
    public interface IDualContainerWeighingService
    {
        Task<DualWeighingResult> StartDualWeighingAsync(StartDualWeighingRequest request);
        Task<DualWeighingResult> RecordWeighing2Async(Guid operationId);
        Task<DualWeighingResult> RecordWeighing3AndCompleteAsync(Guid operationId);
        Task<bool> CancelAsync(Guid operationId, string reason);
    }
}