using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using Ptp.Data.Entities;

namespace Ptp.Data.Repositories {
    public class JourneyRepository : IJourneyRepository {
        private readonly PtpDbContext m_dbContext;

        public JourneyRepository(PtpDbContext dbContext) {
            m_dbContext = dbContext;
        }

        public Task<int> CountAsync(Expression<Func<Journey, bool>> filter) {
            return m_dbContext.Journeys.CountAsync(filter);
        }

        public Task<List<Journey>> GetPageAsync(Expression<Func<Journey, bool>> filter,
            Expression<Func<Journey, object?>> sortKey, bool isDescending, int offset, int pageSize) {
            var query = m_dbContext.Journeys
                .AsNoTracking()
                .Where(filter)
                .Include(journey => journey.Country)
                .Include(journey => journey.Currency);

            var sorted = isDescending ? query.OrderByDescending(sortKey) : query.OrderBy(sortKey);
            return sorted
                .ThenBy(journey => journey.Id)
                .Skip(offset)
                .Take(pageSize)
                .ToListAsync();
        }

        public Task<Journey?> FindByIdAsync(int id, bool trackChanges) {
            var query = m_dbContext.Journeys.AsQueryable();
            if (!trackChanges) {
                query = query.AsNoTracking();
            }

            return query.Include(journey => journey.JourneyPlaces)
                .SingleOrDefaultAsync(journey => journey.Id == id);
        }

        public Task<Dictionary<int, Journey>> FindForDeleteAsync(int[] ids) {
            // SQL Server deletes the related JOURNEY_PLACE rows by cascade.
            return m_dbContext.Journeys
                .Where(journey => ids.Contains(journey.Id))
                .ToDictionaryAsync(journey => journey.Id);
        }

        public Task<bool> ExistsAsync(int id) {
            return m_dbContext.Journeys.AnyAsync(journey => journey.Id == id);
        }

        public void Add(Journey journey) {
            m_dbContext.Journeys.Add(journey);
        }

        public void RemoveRange(IEnumerable<Journey> journeys) {
            m_dbContext.Journeys.RemoveRange(journeys);
        }

        public void MarkJourneyForUpdate(Journey journey) {
            // Changes to JOURNEY_PLACE alone do not check or refresh JOURNEY.RowVersion.
            var entry = m_dbContext.Entry(journey);
            if (entry.State == EntityState.Unchanged) {
                entry.Property(item => item.Name).IsModified = true;
            }
        }

        public Task SaveChangesAsync() {
            return m_dbContext.SaveChangesAsync();
        }
    }
}
