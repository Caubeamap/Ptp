-- PTP sample data. Run this entire batch in SSMS on LocalDB after InitialCreate.
-- On an empty database: 5 countries, 5 currencies, 15 places, 10 journeys and 15 links.
-- Keep existing rows. Only newly inserted journeys receive sample place links.
USE [Ptp];

SET NOCOUNT ON;
SET XACT_ABORT ON;

DECLARE @Countries TABLE (Code char(2) PRIMARY KEY, Name nvarchar(100) NOT NULL);
DECLARE @Currencies TABLE (Code char(3) PRIMARY KEY);
DECLARE @Places TABLE (
    CountryCode char(2) NOT NULL,
    Name nvarchar(150) NOT NULL,
    PRIMARY KEY (CountryCode, Name)
);

INSERT INTO @Countries (Code, Name)
VALUES
    ('VN', N'Vietnam'),
    ('JP', N'Japan'),
    ('CH', N'Switzerland'),
    ('FR', N'France'),
    ('US', N'United States');

INSERT INTO @Currencies (Code)
VALUES ('VND'), ('JPY'), ('CHF'), ('EUR'), ('USD');

INSERT INTO @Places (CountryCode, Name)
VALUES
    ('VN', N'Hà Nội'), ('VN', N'Đà Nẵng'), ('VN', N'Hội An'),
    ('JP', N'Tokyo'), ('JP', N'Kyoto'), ('JP', N'Osaka'),
    ('CH', N'Geneva'), ('CH', N'Lausanne'), ('CH', N'Zurich'),
    ('FR', N'Paris'), ('FR', N'Lyon'), ('FR', N'Nice'),
    ('US', N'Washington DC'), ('US', N'New York City'), ('US', N'Boston');

-- StartOffset is the number of days before or after the day the sample is first inserted.
DECLARE @Today date = CAST(GETDATE() AS date);
DECLARE @Trips TABLE (
    Name nvarchar(200) PRIMARY KEY,
    Description nvarchar(2000) NOT NULL,
    CountryCode char(2) NOT NULL,
    Status varchar(20) NOT NULL,
    StartOffset int NOT NULL,
    Nights int NOT NULL,
    CurrencyCode char(3) NOT NULL,
    Amount decimal(18, 2) NULL,
    FirstPlace nvarchar(150) NOT NULL,
    SecondPlace nvarchar(150) NULL
);

INSERT INTO @Trips (Name, Description, CountryCode, Status, StartOffset, Nights,
                    CurrencyCode, Amount, FirstPlace, SecondPlace)
VALUES
    (N'Hanoi food tour', N'Try egg coffee and explore the Old Quarter on foot.',
     'VN', 'Finished', -90, 2, 'VND', 3500000, N'Hà Nội', NULL),
    (N'Kansai by train', N'Visit the temples of Kyoto and the night markets of Osaka.',
     'JP', 'Finished', -60, 5, 'JPY', 115000, N'Kyoto', N'Osaka'),
    (N'French Riviera', N'Spend a long weekend on the coast in Nice.',
     'FR', 'Finished', -30, 3, 'EUR', 520.50, N'Nice', NULL),
    (N'Boston history walk', N'Follow the Freedom Trail and visit the harbor.',
     'US', 'Finished', -12, 2, 'USD', 460, N'Boston', NULL),
    (N'Lake Geneva by rail', N'Take the lakeside train from Geneva to Lausanne and visit the old town.',
     'CH', 'InProgress', -2, 6, 'CHF', 1240.75, N'Geneva', N'Lausanne'),
    (N'Central Vietnam', N'Explore the beaches of Da Nang and see the lanterns in Hoi An.',
     'VN', 'Planning', 7, 4, 'VND', 6800000, N'Đà Nẵng', N'Hội An'),
    (N'Tokyo city break', N'Visit the museums in Ueno and the gardens in Shinjuku.',
     'JP', 'Planning', 14, 3, 'JPY', 84000, N'Tokyo', NULL),
    (N'Paris and Lyon', N'Visit the Louvre, take the train to Lyon and try the local cuisine.',
     'FR', 'Planning', 14, 7, 'EUR', 1580.25, N'Paris', N'Lyon'),
    (N'Zurich weekend', N'Stroll through the old town and take a boat trip on Lake Zurich.',
     'CH', 'Planning', 35, 2, 'CHF', NULL, N'Zurich', NULL),
    (N'East Coast museums', N'Explore the Smithsonian museums and the art galleries of New York City.',
     'US', 'Planning', 60, 8, 'USD', 2300, N'Washington DC', N'New York City');

DECLARE @NewJourneys TABLE (Id int PRIMARY KEY, Name nvarchar(200), CountryId int);
DECLARE @CountriesAdded int;
DECLARE @CurrenciesAdded int;
DECLARE @PlacesAdded int;
DECLARE @LinksAdded int;

BEGIN TRY
    BEGIN TRANSACTION;

    INSERT INTO dbo.COUNTRY (Code, Name)
    SELECT source.Code, source.Name
    FROM @Countries AS source
    WHERE NOT EXISTS (
        SELECT 1 FROM dbo.COUNTRY AS existing WITH (UPDLOCK, HOLDLOCK)
        WHERE existing.Code = source.Code
    );

    SET @CountriesAdded = @@ROWCOUNT;

    INSERT INTO dbo.CURRENCY (Code)
    SELECT source.Code
    FROM @Currencies AS source
    WHERE NOT EXISTS (
        SELECT 1 FROM dbo.CURRENCY AS existing WITH (UPDLOCK, HOLDLOCK)
        WHERE existing.Code = source.Code
    );

    SET @CurrenciesAdded = @@ROWCOUNT;

    INSERT INTO dbo.PLACE (CountryId, Name)
    SELECT country.Id, source.Name
    FROM @Places AS source
    INNER JOIN dbo.COUNTRY AS country ON country.Code = source.CountryCode
    WHERE NOT EXISTS (
        SELECT 1 FROM dbo.PLACE AS existing WITH (UPDLOCK, HOLDLOCK)
        WHERE existing.CountryId = country.Id AND existing.Name = source.Name
    );

    SET @PlacesAdded = @@ROWCOUNT;

    -- Country and name identify a sample for reruns. This is not a business uniqueness rule.
    -- SQL Server generates the identity and RowVersion. Capture the new IDs for JOURNEY_PLACE.
    INSERT INTO dbo.JOURNEY (Name, Description, CountryId, Status, StartDate, EndDate,
                             DurationDay, DurationNight, CurrencyId, Amount)
    OUTPUT inserted.Id, inserted.Name, inserted.CountryId INTO @NewJourneys (Id, Name, CountryId)
    SELECT trip.Name, trip.Description, country.Id, trip.Status,
           DATEADD(day, trip.StartOffset, @Today),
           DATEADD(day, trip.StartOffset + trip.Nights, @Today),
           trip.Nights + 1, trip.Nights, currency.Id, trip.Amount
    FROM @Trips AS trip
    INNER JOIN dbo.COUNTRY AS country ON country.Code = trip.CountryCode
    INNER JOIN dbo.CURRENCY AS currency ON currency.Code = trip.CurrencyCode
    WHERE NOT EXISTS (
        SELECT 1 FROM dbo.JOURNEY AS existing WITH (UPDLOCK, HOLDLOCK)
        WHERE existing.CountryId = country.Id AND existing.Name = trip.Name
    );

    INSERT INTO dbo.JOURNEY_PLACE (JourneyId, PlaceId)
    SELECT journey.Id, place.Id
    FROM @NewJourneys AS journey
    INNER JOIN @Trips AS trip ON trip.Name = journey.Name
    INNER JOIN dbo.PLACE AS place ON place.CountryId = journey.CountryId
        AND place.Name IN (trip.FirstPlace, trip.SecondPlace);

    SET @LinksAdded = @@ROWCOUNT;

    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0
        ROLLBACK TRANSACTION;

    THROW;
END CATCH;

SELECT @CountriesAdded AS CountriesAdded, @CurrenciesAdded AS CurrenciesAdded,
       @PlacesAdded AS PlacesAdded, COUNT(*) AS JourneysAdded, @LinksAdded AS LinksAdded
FROM @NewJourneys;

-- Preview the newly added journeys in the default list order.
SELECT journey.Name, country.Name AS Country, journey.Status, journey.StartDate, journey.EndDate,
       currency.Code AS Currency, journey.Amount,
       STRING_AGG(place.Name, N', ') WITHIN GROUP (ORDER BY place.Name) AS Places
FROM @NewJourneys AS added
INNER JOIN dbo.JOURNEY AS journey ON journey.Id = added.Id
INNER JOIN dbo.COUNTRY AS country ON country.Id = journey.CountryId
INNER JOIN dbo.CURRENCY AS currency ON currency.Id = journey.CurrencyId
INNER JOIN dbo.JOURNEY_PLACE AS link ON link.JourneyId = journey.Id
INNER JOIN dbo.PLACE AS place ON place.Id = link.PlaceId
GROUP BY journey.Id, journey.Name, country.Name, journey.Status, journey.StartDate, journey.EndDate,
         currency.Code, journey.Amount
ORDER BY journey.StartDate, journey.Id;
