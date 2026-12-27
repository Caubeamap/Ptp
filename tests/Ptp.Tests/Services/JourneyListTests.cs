using System.Linq.Expressions;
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
    public class JourneyListTests {
        private IJourneyRepository m_repository = null!;
        private JourneyService m_service = null!;
        private Expression<Func<Journey, bool>> m_filter = null!;
        private Func<Journey, object?> m_sortKey = null!;

        [SetUp]
        public void SetUp() {
            m_repository = Substitute.For<IJourneyRepository>();
            m_service = new JourneyService(m_repository, Substitute.For<ILookupRepository>(), TestMapper.Instance);

            // Capture the expressions built by the service so we can apply them to sample journeys.
            m_repository.CountAsync(Arg.Do<Expression<Func<Journey, bool>>>(filter => m_filter = filter))
                .Returns(12);
            m_repository.GetPageAsync(
                Arg.Any<Expression<Func<Journey, bool>>>(),
                Arg.Do<Expression<Func<Journey, object?>>>(key => m_sortKey = key.Compile()),
                Arg.Any<bool>(), Arg.Any<int>(), Arg.Any<int>())
                .Returns(new List<Journey> { new Journey { Id = 7 } });
        }

        [Test]
        public async Task GetListByDefaultIncludesAllStatusesAndSortsByStartDateAscending() {
            var page = await m_service.GetListAsync(new JourneySearchDto());

            var matches = m_filter.Compile();
            foreach (var status in Enum.GetValues<JourneyStatus>()) {
                Assert.That(matches(new Journey { Status = status }), Is.True);
            }
            var start = new DateOnly(2027, 1, 10);
            Assert.That(m_sortKey(new Journey { StartDate = start }), Is.EqualTo(start));
            await m_repository.Received(1).GetPageAsync(m_filter, Arg.Any<Expression<Func<Journey, object?>>>(),
                isDescending: false, offset: 0, pageSize: 5);
            Assert.That(page.Page, Is.EqualTo(1));
            Assert.That(page.PageSize, Is.EqualTo(5));
            Assert.That(page.TotalCount, Is.EqualTo(12));
            Assert.That(page.Items.Single().Id, Is.EqualTo(7));
        }

        [Test]
        public async Task GetListForThirdPageSkipsTwoPagesAndSortsByAmountDescending() {
            var search = new JourneySearchDto { Page = 3, PageSize = 4, SortBy = "amount", Direction = "desc" };

            var page = await m_service.GetListAsync(search);

            await m_repository.Received(1).GetPageAsync(m_filter, Arg.Any<Expression<Func<Journey, object?>>>(),
                isDescending: true, offset: 8, pageSize: 4);
            Assert.That(m_sortKey(new Journey { Amount = 250m }), Is.EqualTo(250m));
            Assert.That(page.Page, Is.EqualTo(3));
            Assert.That(page.TotalCount, Is.EqualTo(12));
        }

        [TestCase(4)]
        [TestCase(int.MaxValue)]
        public async Task GetListBeyondLastPageKeepsTotalAndSkipsPageQuery(int pageNumber) {
            var search = new JourneySearchDto { Page = pageNumber, PageSize = 4 };

            var page = await m_service.GetListAsync(search);

            Assert.That(page.TotalCount, Is.EqualTo(12));
            Assert.That(page.Items, Is.Empty);
            await m_repository.DidNotReceiveWithAnyArgs().GetPageAsync(default!, default!, default, default, default);
        }

        [Test]
        public async Task GetListWithInvalidPagingAndSortingReportsAllErrorsBeforeQuerying() {
            var search = new JourneySearchDto { Page = 0, PageSize = 101, SortBy = "id", Direction = "up" };

            var error = Assert.ThrowsAsync<JourneyValidationException>(() => m_service.GetListAsync(search));

            Assert.That(error!.Errors, Is.EqualTo(new Dictionary<string, string> {
                ["Page"] = Messages.InvalidPage,
                ["PageSize"] = string.Format(Messages.InvalidPageSize, 100),
                ["SortBy"] = Messages.InvalidSortColumn,
                ["Direction"] = Messages.InvalidSortDirection
            }));
            await m_repository.DidNotReceive().CountAsync(Arg.Any<Expression<Func<Journey, bool>>>());
        }

        [TestCase("name", "Trip")]
        [TestCase("description", "Old town")]
        [TestCase("country", "Japan")]
        [TestCase("currency", "JPY")]
        [TestCase("status", JourneyStatus.Finished)]
        public async Task GetListWithSelectedSortColumnUsesMatchingProperty(string column, object expected) {
            var journey = new Journey {
                Name = "Trip",
                Description = "Old town",
                Status = JourneyStatus.Finished,
                Country = new Country { Name = "Japan" },
                Currency = new Currency { Code = "JPY" }
            };

            await m_service.GetListAsync(new JourneySearchDto { SortBy = column });

            Assert.That(m_sortKey(journey), Is.EqualTo(expected));
        }

        [Test]
        public async Task GetListWithKeywordMatchesNameOrDescription() {
            var search = new JourneySearchDto { Search = " Kyoto " };

            var ids = await GetMatchingIdsAsync(search,
                new Journey { Id = 1, Name = "Visit Kyoto" },
                new Journey { Id = 2, Description = "Visit Kyoto" },
                new Journey { Id = 3, Name = "Tokyo" });

            Assert.That(ids, Is.EquivalentTo(new[] { 1, 2 }));
        }

        [Test]
        public async Task GetListWithKeywordAndFiltersRequiresAllCriteriaToMatch() {
            var search = new JourneySearchDto {
                Search = "Kyoto",
                CountryId = 1,
                CurrencyId = 3,
                Status = " planning "
            };

            var ids = await GetMatchingIdsAsync(search,
                new Journey { Id = 1, Name = "Kyoto", CountryId = 1, CurrencyId = 3 },
                new Journey { Id = 2, Name = "Kyoto", CountryId = 2, CurrencyId = 3 },
                new Journey { Id = 3, Name = "Kyoto", CountryId = 1 },
                new Journey { Id = 4, Name = "Kyoto", CountryId = 1, CurrencyId = 3, Status = JourneyStatus.Finished },
                new Journey { Id = 5, Name = "Tokyo", CountryId = 1, CurrencyId = 3 });

            Assert.That(ids, Is.EqualTo(new[] { 1 }));
        }

        [Test]
        public async Task GetListWithAmountRangeIncludesBothBoundsAndExcludesMissingAmounts() {
            var search = new JourneySearchDto { AmountFrom = 10m, AmountTo = 20m };

            var ids = await GetMatchingIdsAsync(search,
                new Journey { Id = 1, Amount = 9m },
                new Journey { Id = 2, Amount = 10m },
                new Journey { Id = 3, Amount = 20m },
                new Journey { Id = 4, Amount = 21m },
                new Journey { Id = 5, Amount = null });

            Assert.That(ids, Is.EquivalentTo(new[] { 2, 3 }));
        }

        [Test]
        public async Task GetListWithStartDateFromAndEndDateToIncludesBothBounds() {
            var start = new DateOnly(2027, 1, 10);
            var end = start.AddDays(2);
            var search = new JourneySearchDto { StartDateFrom = start, EndDateTo = end, SortBy = "endDate" };

            var ids = await GetMatchingIdsAsync(search,
                new Journey { Id = 1, StartDate = start.AddDays(-1), EndDate = end },
                new Journey { Id = 2, StartDate = start, EndDate = end },
                new Journey { Id = 3, StartDate = start, EndDate = end.AddDays(1) });

            Assert.That(ids, Is.EqualTo(new[] { 2 }));
            Assert.That(m_sortKey(new Journey { EndDate = end }), Is.EqualTo(end));
        }

        [Test]
        public async Task GetListWithStartDateToAndEndDateFromIncludesBothBounds() {
            var start = new DateOnly(2027, 1, 10);
            var end = start.AddDays(2);
            var search = new JourneySearchDto { StartDateTo = start, EndDateFrom = end };

            var ids = await GetMatchingIdsAsync(search,
                new Journey { Id = 1, StartDate = start.AddDays(1), EndDate = end },
                new Journey { Id = 2, StartDate = start, EndDate = end },
                new Journey { Id = 3, StartDate = start, EndDate = end.AddDays(-1) });

            Assert.That(ids, Is.EqualTo(new[] { 2 }));
        }

        private async Task<int[]> GetMatchingIdsAsync(JourneySearchDto search, params Journey[] journeys) {
            await m_service.GetListAsync(search);
            return journeys.Where(m_filter.Compile()).Select(journey => journey.Id).ToArray();
        }
    }
}
