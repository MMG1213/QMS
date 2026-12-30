using Qms.Api.DTOs;

namespace Qms.Api.Services;

public interface IMyDCRService
{
    Task<List<MyDCRRequestDto>> GetMyDCRsAsync();
}