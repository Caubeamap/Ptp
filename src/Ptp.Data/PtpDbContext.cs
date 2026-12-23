using Microsoft.EntityFrameworkCore;
using Ptp.Data.Entities;

namespace Ptp.Data {
    public class PtpDbContext : DbContext {
        public PtpDbContext(DbContextOptions<PtpDbContext> options)
            : base(options) {
        }

        public DbSet<Country> Countries { get; set; }
        public DbSet<Place> Places { get; set; }
        public DbSet<Currency> Currencies { get; set; }
        public DbSet<Journey> Journeys { get; set; }
        public DbSet<JourneyPlace> JourneyPlaces { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder) {
            base.OnModelCreating(modelBuilder);

            ConfigureCountry(modelBuilder);
            ConfigurePlace(modelBuilder);
            ConfigureCurrency(modelBuilder);
            ConfigureJourney(modelBuilder);
            ConfigureJourneyPlace(modelBuilder);
        }

        private static void ConfigureCountry(ModelBuilder modelBuilder) {
            var builder = modelBuilder.Entity<Country>();

            builder.ToTable("COUNTRY");

            builder.HasKey(country => country.Id);

            builder.Property(country => country.Code)
                .HasColumnType("char(2)")
                .IsRequired();

            builder.HasIndex(country => country.Code)
                .IsUnique();

            builder.Property(country => country.Name)
                .HasMaxLength(100)
                .IsRequired();
        }

        private static void ConfigurePlace(ModelBuilder modelBuilder) {
            var builder = modelBuilder.Entity<Place>();

            builder.ToTable("PLACE");

            builder.HasKey(place => place.Id);

            builder.Property(place => place.Name)
                .HasMaxLength(150)
                .IsRequired();

            builder.HasOne(place => place.Country)
                .WithMany(country => country.Places)
                .HasForeignKey(place => place.CountryId)
                .OnDelete(DeleteBehavior.NoAction);
        }

        private static void ConfigureCurrency(ModelBuilder modelBuilder) {
            var builder = modelBuilder.Entity<Currency>();

            builder.ToTable("CURRENCY");

            builder.HasKey(currency => currency.Id);

            builder.Property(currency => currency.Code)
                .HasColumnType("char(3)")
                .IsRequired();

            builder.HasIndex(currency => currency.Code)
                .IsUnique();
        }

        private static void ConfigureJourney(ModelBuilder modelBuilder) {
            var builder = modelBuilder.Entity<Journey>();

            builder.ToTable("JOURNEY", table => {
                table.HasCheckConstraint("CK_JOURNEY_Status", "[Status] IN ('Planning', 'InProgress', 'Finished')");
            });

            builder.HasKey(journey => journey.Id);

            builder.Property(journey => journey.Name)
                .HasMaxLength(200)
                .IsRequired();

            builder.Property(journey => journey.Description)
                .HasMaxLength(2000)
                .IsRequired();

            builder.Property(journey => journey.Status)
                .HasConversion<string>()
                .HasColumnType("varchar(20)")
                .IsRequired();

            builder.Property(journey => journey.StartDate)
                .HasColumnType("date")
                .IsRequired();

            builder.Property(journey => journey.EndDate)
                .HasColumnType("date");

            builder.Property(journey => journey.Amount)
                .HasPrecision(18, 2);

            builder.Property(journey => journey.RowVersion)
                .IsRowVersion();

            builder.HasIndex(journey => new { journey.StartDate, journey.Id });

            builder.HasOne(journey => journey.Country)
                .WithMany(country => country.Journeys)
                .HasForeignKey(journey => journey.CountryId)
                .OnDelete(DeleteBehavior.ClientNoAction);

            // Keep the optional CurrencyId intact so SQL Server can reject deletion of a currency in use.
            builder.HasOne(journey => journey.Currency)
                .WithMany(currency => currency.Journeys)
                .HasForeignKey(journey => journey.CurrencyId)
                .OnDelete(DeleteBehavior.ClientNoAction);
        }

        private static void ConfigureJourneyPlace(ModelBuilder modelBuilder) {
            var builder = modelBuilder.Entity<JourneyPlace>();

            builder.ToTable("JOURNEY_PLACE");

            builder.HasKey(link => new { link.JourneyId, link.PlaceId });

            builder.HasOne(link => link.Journey)
                .WithMany(journey => journey.JourneyPlaces)
                .HasForeignKey(link => link.JourneyId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.HasOne(link => link.Place)
                .WithMany(place => place.JourneyPlaces)
                .HasForeignKey(link => link.PlaceId)
                .OnDelete(DeleteBehavior.NoAction);
        }
    }
}
