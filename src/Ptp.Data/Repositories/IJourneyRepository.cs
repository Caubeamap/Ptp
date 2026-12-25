using System.Linq.Expressions;
using Ptp.Data.Entities;

namespace Ptp.Data.Repositories {
    public interface IJourneyRepository {
        Task<int> CountAsync(Expression<Func<Journey, bool>> filter);
        Task<List<Journey>> GetPageAsync(Expression<Func<Journey, bool>> filter,
            Expression<Func<Journey, object?>> sortKey, bool isDescending, int offset, int pageSize);
        Task<Journey?> FindByIdAsync(int id, bool trackChanges);
        Task<Dictionary<int, Journey>> FindForDeleteAsync(int[] ids);
        Task<bool> ExistsAsync(int id);
        void Add(Journey journey);
        void RemoveRange(IEnumerable<Journey> journeys);
        void MarkJourneyForUpdate(Journey journey);
        Task SaveChangesAsync();
    }
}
