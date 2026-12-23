using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Ptp.Data.Entities;
using Ptp.Data.Models;

namespace Ptp.Data.Repositories {
    public class JourneyRepository : IJourneyRepository {
        private readonly PtpDbContext m_dbContext;

        public JourneyRepository(PtpDbContext dbContext) {
            m_dbContext = dbContext;
        }

        public async Task<JourneyPage> GetListAsync(JourneySearch search) {
            var query = m_dbContext.Journeys
                .AsNoTracking()
                .Select(journey => new JourneyListItem {
                    Id = journey.Id,
                    Name = journey.Name,
                    Description = journey.Description,
                    CountryName = journey.Country!.Name,
                    CountryCode = journey.Country!.Code,
                    StartDate = journey.StartDate,
                    EndDate = journey.EndDate,
                    CurrencyCode = journey.Currency == null ? null : journey.Currency.Code,
                    Amount = journey.Amount,
                    Status = journey.Status,
                    RowVersion = journey.RowVersion
                });

            var page = new JourneyPage {
                Page = search.Page,
                PageSize = search.PageSize,
                TotalCount = await query.CountAsync()
            };

            var offset = (long)(search.Page - 1) * search.PageSize;
            if (offset >= page.TotalCount) {
                return page;
            }

            page.Items = await ApplySorting(query, search)
                .Skip((int)offset)
                .Take(search.PageSize)
                .ToListAsync();
            return page;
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

        private static IOrderedQueryable<JourneyListItem> ApplySorting(
            IQueryable<JourneyListItem> query, JourneySearch search) {
            Expression<Func<JourneyListItem, object?>> sortKey = search.SortBy switch {
                "name" => item => item.Name,
                "description" => item => item.Description,
                "country" => item => item.CountryName,
                "startDate" => item => item.StartDate,
                "endDate" => item => item.EndDate,
                "currency" => item => item.CurrencyCode,
                "amount" => item => item.Amount,
                "status" => item => item.Status,
                _ => throw new ArgumentOutOfRangeException(nameof(search.SortBy))
            };

            var sorted = search.Direction == "desc" ? query.OrderByDescending(sortKey) : query.OrderBy(sortKey);
            // Keep page boundaries stable when several journeys have the same sort value.
            return sorted.ThenBy(item => item.Id);
        }
    }
}
