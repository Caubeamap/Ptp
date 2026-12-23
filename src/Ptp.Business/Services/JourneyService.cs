using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using Ptp.Business.Dtos;
using Ptp.Business.Exceptions;
using Ptp.Business.Validation;
using Ptp.Data.Entities;
using Ptp.Data.Repositories;

namespace Ptp.Business.Services {
    public class JourneyService : IJourneyService {
        private static readonly Dictionary<string, Expression<Func<Journey, object?>>> s_sortKeys = new() {
            ["name"] = journey => journey.Name,
            ["description"] = journey => journey.Description,
            ["country"] = journey => journey.Country!.Name,
            ["startDate"] = journey => journey.StartDate,
            ["endDate"] = journey => journey.EndDate,
            ["currency"] = journey => journey.Currency == null ? null : journey.Currency.Code,
            ["amount"] = journey => journey.Amount,
            ["status"] = journey => journey.Status
        };

        private readonly IJourneyRepository m_journeyRepository;
        private readonly ILookupRepository m_lookupRepository;

        public JourneyService(IJourneyRepository journeyRepository, ILookupRepository lookupRepository) {
            m_journeyRepository = journeyRepository;
            m_lookupRepository = lookupRepository;
        }

        public async Task<JourneyPageDto> GetListAsync(JourneySearchDto search) {
            JourneyValidator.ValidateSearch(search, s_sortKeys.Keys);
            var page = new JourneyPageDto {
                Page = search.Page,
                PageSize = search.PageSize,
                TotalCount = await m_journeyRepository.CountAsync()
            };

            var offset = (long)(search.Page - 1) * search.PageSize;
            if (offset >= page.TotalCount) {
                return page;
            }

            var sortKey = s_sortKeys[search.SortBy];
            var descending = search.Direction == "desc";
            var journeys = await m_journeyRepository.GetPageAsync(sortKey, descending, (int)offset, search.PageSize);
            page.Items = journeys.Select(ToListItemDto).ToList();
            return page;
        }

        public async Task<JourneyDetailsDto> GetByIdAsync(int id) {
            var journey = await GetJourneyAsync(id, trackChanges: false);
            return ToDetailsDto(journey);
        }

        public async Task<JourneyDetailsDto> CreateAsync(JourneyRequestDto request) {
            await JourneyValidator.ValidateForSaveAsync(request, m_lookupRepository);

            var journey = new Journey();
            ApplyFields(journey, request);
            UpdatePlaces(journey, request.PlaceIds!);

            m_journeyRepository.Add(journey);
            await m_journeyRepository.SaveChangesAsync();
            return ToDetailsDto(journey);
        }

        public async Task<JourneyDetailsDto> UpdateAsync(int id, UpdateJourneyRequestDto request) {
            await JourneyValidator.ValidateForSaveAsync(request, m_lookupRepository);
            var journey = await GetJourneyAsync(id, trackChanges: true);
            ApplyFields(journey, request);

            var placeIds = request.PlaceIds!;
            var existingPlaceIds = journey.JourneyPlaces.Select(link => link.PlaceId).ToHashSet();
            var placesChanged = !existingPlaceIds.SetEquals(placeIds);

            try {
                var hasChanges = m_journeyRepository.PrepareUpdate(journey, request.RowVersion!, placesChanged);
                if (!hasChanges) {
                    return ToDetailsDto(journey);
                }

                // Check the version before changing links. Both saves commit together.
                await using var transaction = await m_journeyRepository.BeginTransactionAsync();
                await m_journeyRepository.SaveChangesAsync();

                if (placesChanged) {
                    UpdatePlaces(journey, placeIds);
                    await m_journeyRepository.SaveChangesAsync();
                }

                await transaction.CommitAsync();
            } catch (DbUpdateConcurrencyException exception) {
                if (!await m_journeyRepository.ExistsAsync(id)) {
                    throw new JourneyNotFoundException(id, exception);
                }

                throw new JourneyConcurrentUpdateException(id, exception);
            }

            return ToDetailsDto(journey);
        }

        private async Task<Journey> GetJourneyAsync(int id, bool trackChanges) {
            var journey = await m_journeyRepository.FindByIdAsync(id, trackChanges);
            if (journey == null) {
                throw new JourneyNotFoundException(id);
            }

            return journey;
        }

        private static void ApplyFields(Journey journey, JourneyRequestDto request) {
            journey.Name = request.Name!;
            journey.Description = request.Description!;
            journey.CountryId = request.CountryId!.Value;
            journey.StartDate = request.StartDate!.Value;
            journey.EndDate = request.EndDate;
            journey.DurationDay = request.DurationDay;
            journey.DurationNight = request.DurationNight;
            journey.CurrencyId = request.CurrencyId;
            journey.Amount = request.Amount;
            journey.Status = Enum.Parse<JourneyStatus>(request.Status!, ignoreCase: true);
        }

        private static void UpdatePlaces(Journey journey, int[] placeIds) {
            foreach (var link in journey.JourneyPlaces.ToList()) {
                if (!placeIds.Contains(link.PlaceId)) {
                    journey.JourneyPlaces.Remove(link);
                }
            }

            var existingIds = journey.JourneyPlaces.Select(link => link.PlaceId);
            foreach (var placeId in placeIds.Except(existingIds)) {
                journey.JourneyPlaces.Add(new JourneyPlace { PlaceId = placeId });
            }
        }

        private static JourneyListItemDto ToListItemDto(Journey journey) {
            return new JourneyListItemDto {
                Id = journey.Id,
                Name = journey.Name,
                Description = journey.Description,
                CountryName = journey.Country!.Name,
                CountryCode = journey.Country.Code,
                StartDate = journey.StartDate,
                EndDate = journey.EndDate,
                CurrencyCode = journey.Currency?.Code,
                Amount = journey.Amount,
                Status = journey.Status.ToString(),
                RowVersion = journey.RowVersion
            };
        }

        private static JourneyDetailsDto ToDetailsDto(Journey journey) {
            return new JourneyDetailsDto {
                Id = journey.Id,
                Name = journey.Name,
                Description = journey.Description,
                CountryId = journey.CountryId,
                PlaceIds = journey.JourneyPlaces.Select(link => link.PlaceId).ToArray(),
                StartDate = journey.StartDate,
                EndDate = journey.EndDate,
                DurationDay = journey.DurationDay,
                DurationNight = journey.DurationNight,
                CurrencyId = journey.CurrencyId,
                Amount = journey.Amount,
                Status = journey.Status.ToString(),
                RowVersion = journey.RowVersion
            };
        }
    }
}
