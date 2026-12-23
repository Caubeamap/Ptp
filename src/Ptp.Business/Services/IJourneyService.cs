using Ptp.Business.Dtos;
using Ptp.Data.Models;

namespace Ptp.Business.Services {
    public interface IJourneyService {
        Task<JourneyPage> GetListAsync(JourneySearch search);
        Task<JourneyDetails> GetByIdAsync(int id);
        Task<JourneyDetails> CreateAsync(JourneyRequest request);
        Task<JourneyDetails> UpdateAsync(int id, UpdateJourneyRequest request);
    }
}
