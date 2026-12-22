using Ptp.Business.Dtos;

namespace Ptp.Business.Services {
    public interface IJourneyService {
        Task<JourneyDetails> GetByIdAsync(int id);
        Task<JourneyDetails> CreateAsync(JourneyRequest request);
        Task<JourneyDetails> UpdateAsync(int id, UpdateJourneyRequest request);
    }
}
