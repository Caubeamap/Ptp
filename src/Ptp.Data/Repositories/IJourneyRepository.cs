using System.Linq.Expressions;
using Ptp.Data.Entities;

namespace Ptp.Data.Repositories {
    public interface IJourneyRepository {
        Task<int> CountAsync();
        Task<List<Journey>> GetPageAsync(Expression<Func<Journey, object?>> sortKey, bool isDescending,
            int offset, int pageSize);
        Task<Journey?> FindByIdAsync(int id, bool trackChanges);
        Task<bool> ExistsAsync(int id);
        void Add(Journey journey);
        void MarkJourneyForUpdate(Journey journey);
        Task SaveChangesAsync();
    }
}
