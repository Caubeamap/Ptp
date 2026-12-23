using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Ptp.Data.Entities;

namespace Ptp.Data.Repositories {
    public class JourneyRepository : IJourneyRepository {
        private readonly PtpDbContext m_dbContext;

        public JourneyRepository(PtpDbContext dbContext) {
            m_dbContext = dbContext;
        }

        public Task<int> CountAsync() {
            return m_dbContext.Journeys.CountAsync();
        }

        public Task<List<Journey>> GetPageAsync(Expression<Func<Journey, object?>> sortKey, bool descending,
            int offset, int pageSize) {
            var query = m_dbContext.Journeys
                .AsNoTracking()
                .Include(journey => journey.Country)
                .Include(journey => journey.Currency);

            var sorted = descending ? query.OrderByDescending(sortKey) : query.OrderBy(sortKey);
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

        public Task<bool> ExistsAsync(int id) {
            return m_dbContext.Journeys.AnyAsync(journey => journey.Id == id);
        }

        public void Add(Journey journey) {
            m_dbContext.Journeys.Add(journey);
        }

        public bool PrepareUpdate(Journey journey, byte[] rowVersion, bool placesChanged) {
            // A stale request must still fail even when there is nothing to save.
            if (!journey.RowVersion.SequenceEqual(rowVersion)) {
                throw new DbUpdateConcurrencyException($"Journey {journey.Id} was modified by another user.");
            }

            var entry = m_dbContext.Entry(journey);
            if (entry.State == EntityState.Unchanged && !placesChanged) {
                return false;
            }

            // Force a version check on JOURNEY even when only its places change.
            if (entry.State == EntityState.Unchanged) {
                entry.Property(item => item.Name).IsModified = true;
            }

            entry.Property(item => item.RowVersion).OriginalValue = rowVersion;
            return true;
        }

        public Task<IDbContextTransaction> BeginTransactionAsync() {
            return m_dbContext.Database.BeginTransactionAsync();
        }

        public Task SaveChangesAsync() {
            return m_dbContext.SaveChangesAsync();
        }
    }
}
