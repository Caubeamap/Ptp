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

        public Task<JourneyPage> GetListAsync(JourneySearch search) {
            JourneyValidator.ValidateSearch(search);
            return m_journeyRepository.GetListAsync(search);
        }

        public async Task<JourneyDetails> GetByIdAsync(int id) {
            var journey = await GetJourneyAsync(id, trackChanges: false);
            return ToDetails(journey);
        }

        public async Task<JourneyDetails> CreateAsync(JourneyRequest request) {
            await JourneyValidator.ValidateForSaveAsync(request, m_lookupRepository);

            var journey = new Journey();
            ApplyFields(journey, request);
            UpdatePlaces(journey, request.PlaceIds!);

            m_journeyRepository.Add(journey);
            await m_journeyRepository.SaveChangesAsync();
            return ToDetails(journey);
        }

        public async Task<JourneyDetails> UpdateAsync(int id, UpdateJourneyRequest request) {
            await JourneyValidator.ValidateForSaveAsync(request, m_lookupRepository);
            var journey = await GetJourneyAsync(id, trackChanges: true);
            ApplyFields(journey, request);

            var placeIds = request.PlaceIds!;
            var existingPlaceIds = journey.JourneyPlaces.Select(link => link.PlaceId).ToHashSet();
            var placesChanged = !existingPlaceIds.SetEquals(placeIds);

            try {
                var hasChanges = m_journeyRepository.PrepareUpdate(journey, request.RowVersion!, placesChanged);
                if (!hasChanges) {
                    return ToDetails(journey);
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

                throw new JourneyConflictException(id, exception);
            }

            return ToDetails(journey);
        }

        private async Task<Journey> GetJourneyAsync(int id, bool trackChanges) {
            var journey = await m_journeyRepository.FindByIdAsync(id, trackChanges);
            if (journey == null) {
                throw new JourneyNotFoundException(id);
            }

            return journey;
        }

        private static void ApplyFields(Journey journey, JourneyRequest request) {
            journey.Name = request.Name!;
            journey.Description = request.Description!;
            journey.CountryId = request.CountryId!.Value;
            journey.StartDate = request.StartDate!.Value;
            journey.EndDate = request.EndDate;
            journey.DurationDay = request.DurationDay;
            journey.DurationNight = request.DurationNight;
            journey.CurrencyId = request.CurrencyId;
            journey.Amount = request.Amount;
            journey.Status = request.Status!.Value;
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

        private static JourneyDetails ToDetails(Journey journey) {
            return new JourneyDetails {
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
                Status = journey.Status,
                RowVersion = journey.RowVersion
            };
        }
    }
}
