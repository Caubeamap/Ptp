using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore.Storage;
using Ptp.Data.Entities;

namespace Ptp.Data.Repositories {
    public interface IJourneyRepository {
        Task<int> CountAsync();
        Task<List<Journey>> GetPageAsync(Expression<Func<Journey, object?>> sortKey, bool descending,
            int offset, int pageSize);
        Task<Journey?> FindByIdAsync(int id, bool trackChanges);
        Task<bool> ExistsAsync(int id);
        void Add(Journey journey);
        bool PrepareUpdate(Journey journey, byte[] rowVersion, bool placesChanged);
        Task<IDbContextTransaction> BeginTransactionAsync();
        Task SaveChangesAsync();
    }
}
