using Microsoft.EntityFrameworkCore;
using Ptp.Business.Dtos;
using Ptp.Data;

namespace Ptp.Tests {
    internal static class JourneyTestData {
        // Tests use EF metadata and change tracking only, with no database connection.
        public static PtpDbContext CreateTrackingContext() {
            var options = new DbContextOptionsBuilder<PtpDbContext>().UseSqlServer().Options;
            return new PtpDbContext(options);
        }

        public static T CreateRequest<T>() where T : JourneyRequestDto, new() {
            return new T {
                Name = "Kyoto trip",
                Description = "Visit the old town",
                CountryId = 1,
                StartDate = new DateOnly(2027, 1, 10),
                Status = "Planning"
            };
        }
    }
}
