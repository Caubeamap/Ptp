using Microsoft.EntityFrameworkCore;
using NSubstitute;
using Ptp.Business.Dtos;
using Ptp.Business.Exceptions;
using Ptp.Business.Services;
using Ptp.Data.Entities;
using Ptp.Data.Enums;
using Ptp.Data.Repositories;
using Ptp.Tests.Mappings;

namespace Ptp.Tests.Services {
    public class JourneyDeletionTests {
        private IJourneyRepository m_repository = null!;
        private JourneyService m_service = null!;
        private DeleteJourneyItemDto[] m_selection = null!;
        private Dictionary<int, Journey> m_journeys = null!;

        [SetUp]
        public void SetUp() {
            m_repository = Substitute.For<IJourneyRepository>();
            m_service = new JourneyService(m_repository, Substitute.For<ILookupRepository>(), TestMapper.Instance);
            m_selection = [
                new DeleteJourneyItemDto { Id = 4, RowVersion = BitConverter.GetBytes(11L) },
                new DeleteJourneyItemDto { Id = 7, RowVersion = BitConverter.GetBytes(12L) }
            ];
            m_journeys = new Dictionary<int, Journey> {
                [4] = new Journey { Id = 4, RowVersion = BitConverter.GetBytes(11L) },
                [7] = new Journey { Id = 7, RowVersion = BitConverter.GetBytes(12L) }
            };
            m_repository.FindForDeleteAsync(Arg.Any<int[]>()).Returns(m_journeys);
        }

        [Test]
        public async Task SinglePlanningJourneyIsDeleted() {
            m_journeys.Remove(7);

            await m_service.DeleteAsync([m_selection[0]]);

            await m_repository.Received(1).FindForDeleteAsync(Arg.Is<int[]>(ids => ids.SequenceEqual(new[] { 4 })));
            m_repository.Received(1).RemoveRange(Arg.Is<IEnumerable<Journey>>(rows => rows.Single().Id == 4));
            await m_repository.Received(1).SaveChangesAsync();
        }

        [Test]
        public async Task AllPlanningJourneysAreDeletedInOneSaveRegardlessOfSelectionOrder() {
            await m_service.DeleteAsync([m_selection[1], m_selection[0]]);

            m_repository.Received(1).RemoveRange(Arg.Is<IEnumerable<Journey>>(rows =>
                rows.Select(row => row.Id).Order().SequenceEqual(new[] { 4, 7 })));
            await m_repository.Received(1).SaveChangesAsync();
        }

        [TestCase(JourneyStatus.InProgress)]
        [TestCase(JourneyStatus.Finished)]
        public async Task NonPlanningJourneyBlocksTheWholeSelection(JourneyStatus status) {
            m_journeys[7].Status = status;

            Assert.ThrowsAsync<JourneyDeletionNotAllowedException>(() => m_service.DeleteAsync(m_selection));

            await AssertNothingDeletedAsync();
        }

        [Test]
        public async Task MissingJourneyBlocksTheWholeSelection() {
            m_journeys.Remove(7);

            Assert.ThrowsAsync<JourneyNotFoundException>(() => m_service.DeleteAsync(m_selection));

            await AssertNothingDeletedAsync();
        }

        [Test]
        public async Task StaleVersionOnTheSecondJourneyBlocksTheWholeSelection() {
            m_journeys[7].RowVersion = BitConverter.GetBytes(13L);

            Assert.ThrowsAsync<JourneyConcurrentUpdateException>(() => m_service.DeleteAsync(m_selection));

            await AssertNothingDeletedAsync();
        }

        [Test]
        public async Task ConflictAtSaveChecksTheFailedJourneyInsteadOfTheFirstSelection() {
            using var context = JourneyTestData.CreateTrackingContext();
            var conflict = Substitute.For<DbUpdateConcurrencyException>();
            conflict.Entries.Returns([context.Entry(m_journeys[7])]);
            m_repository.SaveChangesAsync().Returns(Task.FromException(conflict));
            m_repository.ExistsAsync(4).Returns(true);
            m_repository.ExistsAsync(7).Returns(false);

            var error = Assert.ThrowsAsync<JourneyNotFoundException>(() => m_service.DeleteAsync(m_selection));

            Assert.That(error!.InnerException, Is.SameAs(conflict));
            await m_repository.Received(1).ExistsAsync(7);
        }

        private async Task AssertNothingDeletedAsync() {
            m_repository.DidNotReceive().RemoveRange(Arg.Any<IEnumerable<Journey>>());
            await m_repository.DidNotReceive().SaveChangesAsync();
        }
    }
}
