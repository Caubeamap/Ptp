using Microsoft.AspNetCore.Localization;
using Microsoft.EntityFrameworkCore;
using Ptp.Api.ExceptionHandlers;
using Ptp.Business.Mappings;
using Ptp.Business.Services;
using Ptp.Data;
using Ptp.Data.Repositories;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("Ptp");
var isConnectionStringMissing = string.IsNullOrWhiteSpace(connectionString);
if (isConnectionStringMissing) {
    throw new InvalidOperationException("The 'Ptp' connection string is missing.");
}

builder.Services.AddDbContext<PtpDbContext>(options => options.UseSqlServer(connectionString));
builder.Services.AddAutoMapper(config => { }, typeof(PtpMappingProfile));
builder.Services.AddScoped<ILookupRepository, LookupRepository>();
builder.Services.AddScoped<ILookupService, LookupService>();
builder.Services.AddScoped<IJourneyRepository, JourneyRepository>();
builder.Services.AddScoped<IJourneyService, JourneyService>();

builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddProblemDetails();
builder.Services.AddControllers()
    .ConfigureApiBehaviorOptions(options => {
        options.InvalidModelStateResponseFactory = InvalidRequestHandler.CreateResponse;
    });
builder.Services.AddOpenApi();

var app = builder.Build();

app.UseRequestLocalization(options => {
    string[] supportedCultures = ["en", "fr"];
    options.SetDefaultCulture("en")
        .AddSupportedCultures(supportedCultures)
        .AddSupportedUICultures(supportedCultures);
    options.RequestCultureProviders = [new AcceptLanguageHeaderRequestCultureProvider()];
});

app.UseExceptionHandler();

var isDevelopment = app.Environment.IsDevelopment();
if (isDevelopment) {
    app.MapOpenApi();
}

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();
