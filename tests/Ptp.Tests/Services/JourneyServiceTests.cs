using Microsoft.EntityFrameworkCore;
using NSubstitute;
using Ptp.Business.Dtos;
using Ptp.Business.Exceptions;
using Ptp.Business.Localization;
using Ptp.Business.Services;
using Ptp.Data.Entities;
using Ptp.Data.Enums;
using Ptp.Data.Repositories;
using Ptp.Tests.Mappings;

namespace Ptp.Tests.Services {
    public class JourneyServiceTests {
        private IJourneyRepository m_repository = null!;
        private ILookupRepository m_lookup = null!;
        private JourneyService m_service = null!;

        [SetUp]
        public void SetUp() {
            m_repository = Substitute.For<IJourneyRepository>();
            m_lookup = Substitute.For<ILookupRepository>();
            m_lookup.CountryExistsAsync(1).Returns(true);
            m_service = new JourneyService(m_repository, m_lookup, TestMapper.Instance);
        }

        [Test]
        public async Task CreateWithDuplicatePlaceIdsSavesUniquePlacesAndCalculatesDuration() {
            var request = JourneyTestData.CreateRequest<JourneyRequestDto>();
            request.PlaceIds = [7, 9, 7];
            request.EndDate = new DateOnly(2027, 1, 12);
            request.CurrencyId = 3;
            request.Amount = 120.50m;
            m_lookup.CurrencyExistsAsync(3).Returns(true);
            m_lookup.PlacesBelongToCountryAsync(1, Arg.Is<int[]>(ids => ids.SequenceEqual(new[] { 7, 9 })))
                .Returns(true);

            var result = await m_service.CreateAsync(request);

            m_repository.Received(1).Add(Arg.Is<Journey>(journey =>
                journey.Name == request.Name && journey.CountryId == 1 && journey.Status == JourneyStatus.Planning));
            await m_repository.Received(1).SaveChangesAsync();
            Assert.That(result.PlaceIds, Is.EquivalentTo(new[] { 7, 9 }));
            Assert.That(result.DurationDay, Is.EqualTo(3));
            Assert.That(result.DurationNight, Is.EqualTo(2));
            Assert.That(result.CurrencyId, Is.EqualTo(3));
            Assert.That(result.Amount, Is.EqualTo(120.50m));
        }

        [Test]
        public async Task CreateWithPlaceOutsideCountryRejectsRequestWithoutSaving() {
            var request = JourneyTestData.CreateRequest<JourneyRequestDto>();
            request.PlaceIds = [21];
            m_lookup.PlacesBelongToCountryAsync(1, Arg.Any<int[]>()).Returns(false);

            var error = Assert.ThrowsAsync<JourneyValidationException>(() => m_service.CreateAsync(request));

            Assert.That(error!.Errors["PlaceIds"], Is.EqualTo(Messages.InvalidPlaces));
            m_repository.DidNotReceive().Add(Arg.Any<Journey>());
            await m_repository.DidNotReceive().SaveChangesAsync();
        }

        [Test]
        public async Task GetByIdForExistingJourneyReturnsSelectedPlaceIdsAndRowVersion() {
            var journey = new Journey {
                Id = 5,
                RowVersion = BitConverter.GetBytes(2L),
                JourneyPlaces = [new JourneyPlace { PlaceId = 7 }, new JourneyPlace { PlaceId = 9 }]
            };
            m_repository.FindByIdAsync(5, trackChanges: false).Returns(journey);

            var details = await m_service.GetByIdAsync(5);

            Assert.That(details.Id, Is.EqualTo(5));
            Assert.That(details.PlaceIds, Is.EquivalentTo(new[] { 7, 9 }));
            Assert.That(details.RowVersion, Is.EqualTo(journey.RowVersion));
        }

        [Test]
        public void GetByIdForMissingJourneyThrowsJourneyNotFoundException() {
            m_repository.FindByIdAsync(5, trackChanges: false).Returns((Journey?)null);

            Assert.ThrowsAsync<JourneyNotFoundException>(() => m_service.GetByIdAsync(5));
        }

        [Test]
        public async Task UpdateWithOnlyPlaceChangesMarksJourneyForVersionCheck() {
            var (journey, request) = PrepareJourneyForUpdate();
            journey.JourneyPlaces = [new JourneyPlace { PlaceId = 7 }, new JourneyPlace { PlaceId = 8 }];
            request.PlaceIds = [8, 9];
            m_lookup.PlacesBelongToCountryAsync(1, Arg.Any<int[]>()).Returns(true);

            var result = await m_service.UpdateAsync(journey.Id, request);

            m_repository.Received(1).MarkJourneyForUpdate(journey);
            await m_repository.Received(1).SaveChangesAsync();
            Assert.That(result.PlaceIds, Is.EquivalentTo(new[] { 8, 9 }));
        }

        [Test]
        public async Task UpdateWithReorderedPlacesChangesNameAndStatusWithoutChangingPlaces() {
            var (journey, request) = PrepareJourneyForUpdate();
            journey.JourneyPlaces = [new JourneyPlace { PlaceId = 7 }, new JourneyPlace { PlaceId = 8 }];
            request.PlaceIds = [8, 7];
            request.Name = "New trip";
            request.Status = " inprogress ";
            m_lookup.PlacesBelongToCountryAsync(1, Arg.Any<int[]>()).Returns(true);

            var result = await m_service.UpdateAsync(journey.Id, request);

            Assert.That(journey.Name, Is.EqualTo("New trip"));
            Assert.That(journey.Status, Is.EqualTo(JourneyStatus.InProgress));
            Assert.That(result.Status, Is.EqualTo("InProgress"));
            m_repository.DidNotReceive().MarkJourneyForUpdate(journey);
            await m_repository.Received(1).SaveChangesAsync();
        }

        [Test]
        public async Task UpdateWithOmittedOptionalFieldsClearsTheirValues() {
            var (journey, request) = PrepareJourneyForUpdate();
            journey.JourneyPlaces.Add(new JourneyPlace { PlaceId = 7 });
            journey.EndDate = new DateOnly(2027, 1, 12);
            journey.DurationDay = 3;
            journey.DurationNight = 2;
            journey.CurrencyId = 3;
            journey.Amount = 100m;

            var result = await m_service.UpdateAsync(journey.Id, request);

            Assert.That(result.PlaceIds, Is.Empty);
            Assert.That(result.EndDate, Is.Null);
            Assert.That(result.DurationDay, Is.Null);
            Assert.That(result.DurationNight, Is.Null);
            Assert.That(result.CurrencyId, Is.Null);
            Assert.That(result.Amount, Is.Null);
        }

        [Test]
        public async Task UpdateWithUnchangedFieldsRejectsStaleRowVersion() {
            var (journey, request) = PrepareJourneyForUpdate();
            request.RowVersion = BitConverter.GetBytes(1L);

            Assert.ThrowsAsync<JourneyConcurrentUpdateException>(() => m_service.UpdateAsync(journey.Id, request));

            await m_repository.DidNotReceive().SaveChangesAsync();
        }

        [TestCase(true, typeof(JourneyConcurrentUpdateException))]
        [TestCase(false, typeof(JourneyNotFoundException))]
        public void UpdateWithSaveConflictDistinguishesEditsFromDeletions(bool stillExists, Type expectedException) {
            var (journey, request) = PrepareJourneyForUpdate();
            request.Name = "New trip";
            var conflict = new DbUpdateConcurrencyException();
            m_repository.SaveChangesAsync().Returns(Task.FromException(conflict));
            m_repository.ExistsAsync(journey.Id).Returns(stillExists);

            var error = Assert.ThrowsAsync(expectedException, () => m_service.UpdateAsync(journey.Id, request));

            Assert.That(error!.InnerException, Is.SameAs(conflict));
        }

        private (Journey Journey, UpdateJourneyRequestDto Request) PrepareJourneyForUpdate() {
            var request = JourneyTestData.CreateRequest<UpdateJourneyRequestDto>();
            var journey = new Journey {
                Id = 5,
                Name = request.Name!,
                Description = request.Description!,
                CountryId = request.CountryId!.Value,
                StartDate = request.StartDate!.Value,
                RowVersion = BitConverter.GetBytes(2L)
            };
            request.RowVersion = journey.RowVersion.ToArray();
            m_repository.FindByIdAsync(journey.Id, trackChanges: true).Returns(journey);
            return (journey, request);
        }
    }
}
