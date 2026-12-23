using Microsoft.EntityFrameworkCore;
using Ptp.Business.Dtos;
using Ptp.Business.Exceptions;
using Ptp.Business.Validation;
using Ptp.Data.Entities;
using Ptp.Data.Models;
using Ptp.Data.Repositories;

namespace Ptp.Business.Services {
    public class JourneyService : IJourneyService {
        private readonly IJourneyRepository m_journeyRepository;
        private readonly ILookupRepository m_lookupRepository;

        public JourneyService(IJourneyRepository journeyRepository, ILookupRepository lookupRepository) {
            m_journeyRepository = journeyRepository;
            m_lookupRepository = lookupRepository;
        }

        public async Task<JourneyPageDto> GetListAsync(JourneySearchDto search) {
            JourneyValidator.ValidateSearch(search);
            var page = await m_journeyRepository.GetListAsync(new JourneySearch {
                Page = search.Page,
                PageSize = search.PageSize,
                SortBy = search.SortBy,
                Direction = search.Direction
            });

            return new JourneyPageDto {
                Items = page.Items.Select(ToListItemDto).ToList(),
                TotalCount = page.TotalCount,
                Page = page.Page,
                PageSize = page.PageSize
            };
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

        private static JourneyListItemDto ToListItemDto(JourneyListItem item) {
            return new JourneyListItemDto {
                Id = item.Id,
                Name = item.Name,
                Description = item.Description,
                CountryName = item.CountryName,
                CountryCode = item.CountryCode,
                StartDate = item.StartDate,
                EndDate = item.EndDate,
                CurrencyCode = item.CurrencyCode,
                Amount = item.Amount,
                Status = item.Status.ToString(),
                RowVersion = item.RowVersion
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
