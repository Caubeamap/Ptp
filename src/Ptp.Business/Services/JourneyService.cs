using System.Linq.Expressions;
using AutoMapper;
using Microsoft.EntityFrameworkCore;
using Ptp.Business.Dtos;
using Ptp.Business.Exceptions;
using Ptp.Business.Validation;
using Ptp.Data.Entities;
using Ptp.Data.Enums;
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
        private readonly IMapper m_mapper;

        public JourneyService(IJourneyRepository journeyRepository, ILookupRepository lookupRepository,
            IMapper mapper) {
            m_journeyRepository = journeyRepository;
            m_lookupRepository = lookupRepository;
            m_mapper = mapper;
        }

        public async Task<JourneyPageDto> GetListAsync(JourneySearchDto search) {
            JourneyValidator.ValidateSearch(search, s_sortKeys.Keys);
            var filter = BuildFilter(search);
            var page = new JourneyPageDto {
                Page = search.Page,
                PageSize = search.PageSize,
                TotalCount = await m_journeyRepository.CountAsync(filter)
            };

            var offset = (long)(search.Page - 1) * search.PageSize;
            if (offset >= page.TotalCount) {
                return page;
            }

            var sortKey = s_sortKeys[search.SortBy];
            var isDescending = search.Direction == "desc";
            var journeys = await m_journeyRepository.GetPageAsync(
                filter, sortKey, isDescending, (int)offset, search.PageSize);
            page.Items = m_mapper.Map<List<JourneyListItemDto>>(journeys);
            return page;
        }

        public async Task<JourneyDetailsDto> GetByIdAsync(int id) {
            var journey = await GetJourneyAsync(id, trackChanges: false);
            return m_mapper.Map<JourneyDetailsDto>(journey);
        }

        public async Task<JourneyDetailsDto> CreateAsync(JourneyRequestDto request) {
            await JourneyValidator.ValidateForSaveAsync(request, m_lookupRepository, isUpdate: false);

            var journey = new Journey();
            ApplyFields(journey, request);
            UpdateJourneyPlaces(journey, request.PlaceIds!);

            m_journeyRepository.Add(journey);
            await m_journeyRepository.SaveChangesAsync();
            return m_mapper.Map<JourneyDetailsDto>(journey);
        }

        public async Task<JourneyDetailsDto> UpdateAsync(int id, JourneyRequestDto request, byte[]? rowVersion) {
            await JourneyValidator.ValidateForSaveAsync(request, m_lookupRepository, isUpdate: true, rowVersion);
            var journey = await GetJourneyAsync(id, trackChanges: true);
            CheckRowVersion(journey, rowVersion!);

            ApplyFields(journey, request);
            var journeyPlacesChanged = UpdateJourneyPlaces(journey, request.PlaceIds!);
            if (journeyPlacesChanged) {
                m_journeyRepository.MarkJourneyForUpdate(journey);
            }

            await SaveExistingJourneysAsync(id);
            return m_mapper.Map<JourneyDetailsDto>(journey);
        }

        public async Task DeleteAsync(DeleteJourneyItemDto[] items) {
            JourneyValidator.ValidateForDelete(items);
            var ids = items.Select(item => item.Id).ToArray();
            var journeys = await m_journeyRepository.FindForDeleteAsync(ids);

            foreach (var item in items) {
                if (!journeys.TryGetValue(item.Id, out var journey)) {
                    throw new JourneyNotFoundException(item.Id);
                }

                CheckRowVersion(journey, item.RowVersion!);
                if (journey.Status != JourneyStatus.Planning) {
                    throw new JourneyDeletionNotAllowedException(item.Id);
                }
            }

            // Delete the entire selection in one transaction after every journey passes validation.
            m_journeyRepository.RemoveRange(journeys.Values);
            await SaveExistingJourneysAsync(ids);
        }

        private static void CheckRowVersion(Journey journey, byte[] rowVersion) {
            if (!journey.RowVersion.SequenceEqual(rowVersion)) {
                throw new JourneyConcurrentUpdateException(journey.Id);
            }
        }

        private async Task SaveExistingJourneysAsync(params int[] ids) {
            // EF checks the tracked RowVersion again if the row changed after we read it.
            try {
                await m_journeyRepository.SaveChangesAsync();
            } catch (DbUpdateConcurrencyException exception) {
                // A delete can fail on any selected journey. Place edits belong to the single journey being updated.
                var id = exception.Entries.FirstOrDefault()?.Entity is Journey journey ? journey.Id : ids[0];
                if (!await m_journeyRepository.ExistsAsync(id)) {
                    throw new JourneyNotFoundException(id, exception);
                }

                throw new JourneyConcurrentUpdateException(id, exception);
            }
        }

        private static Expression<Func<Journey, bool>> BuildFilter(JourneySearchDto search) {
            var keyword = search.Search?.Trim();
            JourneyStatus? status = string.IsNullOrEmpty(search.Status)
                ? null
                : Enum.Parse<JourneyStatus>(search.Status, true);

            return journey =>
                (string.IsNullOrEmpty(keyword) ||
                    journey.Name.Contains(keyword) ||
                    journey.Description.Contains(keyword)) &&
                (status == null || journey.Status == status) &&
                (search.CountryId == null || journey.CountryId == search.CountryId) &&
                (search.CurrencyId == null || journey.CurrencyId == search.CurrencyId) &&
                (search.AmountFrom == null || journey.Amount >= search.AmountFrom) &&
                (search.AmountTo == null || journey.Amount <= search.AmountTo) &&
                (search.StartDateFrom == null || journey.StartDate >= search.StartDateFrom) &&
                (search.StartDateTo == null || journey.StartDate <= search.StartDateTo) &&
                (search.EndDateFrom == null || journey.EndDate >= search.EndDateFrom) &&
                (search.EndDateTo == null || journey.EndDate <= search.EndDateTo);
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

        private static bool UpdateJourneyPlaces(Journey journey, int[] placeIds) {
            var changed = false;
            foreach (var link in journey.JourneyPlaces.ToList()) {
                if (!placeIds.Contains(link.PlaceId)) {
                    journey.JourneyPlaces.Remove(link);
                    changed = true;
                }
            }

            var existingPlaceIds = journey.JourneyPlaces.Select(link => link.PlaceId);
            foreach (var placeId in placeIds.Except(existingPlaceIds)) {
                journey.JourneyPlaces.Add(new JourneyPlace { PlaceId = placeId });
                changed = true;
            }

            return changed;
        }
    }
}
