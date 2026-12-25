using Ptp.Business.Dtos;

namespace Ptp.Business.Services {
    public interface IJourneyService {
        Task<JourneyPageDto> GetListAsync(JourneySearchDto search);
        Task<JourneyDetailsDto> GetByIdAsync(int id);
        Task<JourneyDetailsDto> CreateAsync(JourneyRequestDto request);
        Task<JourneyDetailsDto> UpdateAsync(int id, JourneyRequestDto request, byte[]? rowVersion);
        Task DeleteAsync(DeleteJourneyItemDto[] items);
    }
}
