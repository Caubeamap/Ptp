using Microsoft.EntityFrameworkCore.Storage;
using Ptp.Data.Entities;
using Ptp.Data.Models;

namespace Ptp.Data.Repositories {
    public interface IJourneyRepository {
        Task<JourneyPage> GetListAsync(JourneySearch search);
        Task<Journey?> FindByIdAsync(int id, bool trackChanges);
        Task<bool> ExistsAsync(int id);
        void Add(Journey journey);
        bool PrepareUpdate(Journey journey, byte[] rowVersion, bool placesChanged);
        Task<IDbContextTransaction> BeginTransactionAsync();
        Task SaveChangesAsync();
    }
}
