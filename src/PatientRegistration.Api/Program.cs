using System.Text;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using PatientRegistration.Api;
using PatientRegistration.Application;
using PatientRegistration.Domain;
using PatientRegistration.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

const string CorsPolicyName = "FrontendDevServer";

builder.Services.Configure<JwtOptions>(builder.Configuration.GetSection(JwtOptions.SectionName));
builder.Services.Configure<AuthCredentialsOptions>(
    builder.Configuration.GetSection(AuthCredentialsOptions.SectionName));

// Persistence
builder.Services.AddDbContext<PatientDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("PatientDatabase")));
builder.Services.AddScoped<IPatientRepository, PatientRepository>();

// Application use cases
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<RegisterPatientHandler>();
builder.Services.AddScoped<GetPatientHandler>();
builder.Services.AddScoped<ListPatientsHandler>();

// Auth
builder.Services.AddSingleton<IJwtTokenService, JwtTokenService>();

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        // Deferred until the authentication handler first resolves its options (not at
        // registration time), so this reads builder.Configuration only after the host has
        // finished assembling it — including any configuration WebApplicationFactory injects
        // for integration tests, which is merged in during builder.Build(), after this
        // delegate is registered but before it is ever invoked. The fail-fast validation of
        // Jwt:Key lives separately, immediately after builder.Build(), so by the time this
        // callback runs (lazily, on the first request) a valid key is already guaranteed.
        var jwtOptions = builder.Configuration.GetSection(JwtOptions.SectionName).Get<JwtOptions>()
            ?? throw new InvalidOperationException(
                "Missing Jwt configuration section. Copy appsettings.Development.json.example to "
                + "appsettings.Development.json and set Jwt:Key.");

        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwtOptions.Issuer,
            ValidateAudience = true,
            ValidAudience = jwtOptions.Audience,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtOptions.Key)),
            ValidateLifetime = true,
            // The default is a 5-minute grace period, which would keep a 5-minute token
            // valid for ~10 minutes and make every expiry test meaningless.
            ClockSkew = TimeSpan.Zero,
        };
    });
builder.Services.AddAuthorization();

// CORS for the Vite dev server
var allowedOrigin = builder.Configuration["Cors:AllowedOrigin"] ?? "http://localhost:5173";
builder.Services.AddCors(options =>
    options.AddPolicy(CorsPolicyName, policy => policy
        .WithOrigins(allowedOrigin)
        .AllowAnyHeader()
        .AllowAnyMethod()));

// Sex (and any future enum DTO field) is serialized/deserialized as its string name (e.g.
// "Female") rather than its numeric ordinal, matching what the frontend and these tests send.
builder.Services.AddControllers()
    .AddJsonOptions(options => options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<DomainExceptionHandler>();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo { Title = "Patient Registration API", Version = "v1" });

    // Adds the Authorize button to Swagger UI so protected endpoints can be exercised by
    // hand after calling /api/auth/login.
    options.AddSecurityDefinition(JwtBearerDefaults.AuthenticationScheme, new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Paste only the token returned by /api/auth/login.",
    });
    options.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        [new OpenApiSecurityScheme
        {
            Reference = new OpenApiReference
            {
                Type = ReferenceType.SecurityScheme,
                Id = JwtBearerDefaults.AuthenticationScheme,
            },
        }] = Array.Empty<string>(),
    });
});

var app = builder.Build();

// Registered first so it wraps every downstream middleware/endpoint below (UseCors,
// UseAuthentication, UseAuthorization, MapControllers) and can catch exceptions from any
// of them. This is ordering among middleware; the fail-fast check just below is a plain
// synchronous guard clause (not middleware), so its position relative to this line doesn't
// affect request-handling semantics either way.
app.UseExceptionHandler();

// Fail fast, synchronously, right after the host is built — app.Configuration has every
// source merged by now (including WebApplicationFactory's test overrides), so this check
// sees the real value in both production and tests. Checking here (rather than only inside
// the lazy AddJwtBearer options callback below) means a missing/misconfigured key stops
// startup immediately instead of surfacing as an undiagnosed 500 on the first request.
var jwtKey = app.Configuration[$"{JwtOptions.SectionName}:Key"];
if (string.IsNullOrWhiteSpace(jwtKey) || jwtKey.Length < 32)
{
    throw new InvalidOperationException(
        "Jwt:Key is not configured. Copy appsettings.Development.json.example to "
        + "appsettings.Development.json and generate a key of at least 32 characters.");
}

// Tests boot the app with an in-memory SQLite database they create themselves, so the
// startup migration is skipped under the Testing environment.
if (!app.Environment.IsEnvironment("Testing"))
{
    using var scope = app.Services.CreateScope();
    scope.ServiceProvider.GetRequiredService<PatientDbContext>().Database.Migrate();
}

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseCors(CorsPolicyName);
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

app.Run();

// Exposed so WebApplicationFactory<Program> in PatientRegistration.Api.Tests can boot
// this app in-process.
public partial class Program;
