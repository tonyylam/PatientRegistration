using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.Tokens;

namespace PatientRegistration.Api.Tests;

public sealed class PatientsControllerTests : IClassFixture<PatientRegistrationApiFactory>
{
    private readonly PatientRegistrationApiFactory _factory;

    public PatientsControllerTests(PatientRegistrationApiFactory factory) => _factory = factory;

    private sealed record LoginBody(string username, string password);

    private sealed record TokenBody(string Token);

    private sealed record NewPatient(
        string firstName,
        string lastName,
        string dateOfBirth,
        string sex,
        string? phoneNumber,
        string? email,
        string street,
        string city,
        string state,
        string postalCode);

    private sealed record PatientBody(
        Guid Id,
        string FirstName,
        string LastName,
        string DateOfBirth,
        string Sex,
        string? PhoneNumber,
        string? Email,
        string Street,
        string City,
        string State,
        string PostalCode);

    private static NewPatient ValidPatient(string lastName = "Lovelace") => new(
        firstName: "Ada",
        lastName: lastName,
        dateOfBirth: "1815-12-10",
        sex: "Female",
        phoneNumber: "555-0100",
        email: "ada@example.com",
        street: "1 Main St",
        city: "Springfield",
        state: "IL",
        postalCode: "62701");

    private async Task<HttpClient> CreateAuthenticatedClientAsync()
    {
        var client = _factory.CreateClient();
        var response = await client.PostAsJsonAsync(
            "/api/auth/login",
            new LoginBody(PatientRegistrationApiFactory.ValidUsername, PatientRegistrationApiFactory.ValidPassword));
        response.EnsureSuccessStatusCode();

        var body = await response.Content.ReadFromJsonAsync<TokenBody>();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", body!.Token);
        return client;
    }

    /// <summary>
    /// Builds a correctly signed token that expired ten minutes ago, to prove lifetime
    /// validation is actually on. Ten minutes is well outside even the ASP.NET Core
    /// *default* 5-minute clock skew, so this alone does not prove ClockSkew is zero —
    /// see <see cref="CreateTokenExpiredWithinDefaultClockSkew"/> for that.
    /// </summary>
    private static string CreateExpiredToken() => CreateTokenThatExpired(TimeSpan.FromMinutes(10));

    /// <summary>
    /// Builds a correctly signed token that expired only 30 seconds ago — well inside the
    /// ASP.NET Core *default* 5-minute clock skew window. This only returns 401 because
    /// Program.cs sets ClockSkew = TimeSpan.Zero; with the default skew in place, this
    /// token would still validate as current and the request would succeed.
    /// </summary>
    private static string CreateTokenExpiredWithinDefaultClockSkew() => CreateTokenThatExpired(TimeSpan.FromSeconds(30));

    private static string CreateTokenThatExpired(TimeSpan howLongAgo)
    {
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(PatientRegistrationApiFactory.JwtKey));
        var token = new JwtSecurityToken(
            issuer: PatientRegistrationApiFactory.JwtIssuer,
            audience: PatientRegistrationApiFactory.JwtAudience,
            claims: [new Claim(JwtRegisteredClaimNames.Sub, PatientRegistrationApiFactory.ValidUsername)],
            notBefore: DateTime.UtcNow.Add(-howLongAgo).AddMinutes(-10),
            expires: DateTime.UtcNow.Add(-howLongAgo),
            signingCredentials: new SigningCredentials(key, SecurityAlgorithms.HmacSha256));

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    [Fact]
    public async Task List_without_a_token_returns_401()
    {
        var client = _factory.CreateClient();

        var response = await client.GetAsync("/api/patients");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Register_without_a_token_returns_401()
    {
        var client = _factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/patients", ValidPatient());

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Get_by_id_without_a_token_returns_401()
    {
        var client = _factory.CreateClient();

        var response = await client.GetAsync($"/api/patients/{Guid.NewGuid()}");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task An_expired_token_returns_401()
    {
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", CreateExpiredToken());

        var response = await client.GetAsync("/api/patients");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task A_token_expired_within_the_default_clock_skew_window_still_returns_401()
    {
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", CreateTokenExpiredWithinDefaultClockSkew());

        var response = await client.GetAsync("/api/patients");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task A_malformed_token_returns_401()
    {
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", "not-a-real-jwt");

        var response = await client.GetAsync("/api/patients");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Register_with_a_token_returns_201_with_a_location_header()
    {
        var client = await CreateAuthenticatedClientAsync();

        var response = await client.PostAsJsonAsync("/api/patients", ValidPatient("Created"));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.NotNull(response.Headers.Location);

        var body = await response.Content.ReadFromJsonAsync<PatientBody>();
        Assert.NotNull(body);
        Assert.NotEqual(Guid.Empty, body.Id);
        Assert.Equal("Ada", body.FirstName);
        Assert.Equal("Created", body.LastName);
        Assert.Equal("1815-12-10", body.DateOfBirth);
        Assert.Equal("Female", body.Sex);
    }

    [Fact]
    public async Task A_registered_patient_can_be_fetched_by_id()
    {
        var client = await CreateAuthenticatedClientAsync();
        var created = await client.PostAsJsonAsync("/api/patients", ValidPatient("Fetchable"));
        var createdBody = await created.Content.ReadFromJsonAsync<PatientBody>();

        var response = await client.GetAsync($"/api/patients/{createdBody!.Id}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var fetched = await response.Content.ReadFromJsonAsync<PatientBody>();
        Assert.Equal(createdBody.Id, fetched!.Id);
        Assert.Equal("Fetchable", fetched.LastName);
    }

    [Fact]
    public async Task A_registered_patient_appears_in_the_list()
    {
        var client = await CreateAuthenticatedClientAsync();
        await client.PostAsJsonAsync("/api/patients", ValidPatient("Listed"));

        var response = await client.GetAsync("/api/patients");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var patients = await response.Content.ReadFromJsonAsync<List<PatientBody>>();
        Assert.NotNull(patients);
        Assert.Contains(patients, p => p.LastName == "Listed");
    }

    [Fact]
    public async Task Get_by_an_unknown_id_returns_404()
    {
        var client = await CreateAuthenticatedClientAsync();

        var response = await client.GetAsync($"/api/patients/{Guid.NewGuid()}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Register_with_a_future_date_of_birth_returns_400_problem_details()
    {
        var client = await CreateAuthenticatedClientAsync();
        var tomorrow = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(1).ToString("yyyy-MM-dd");

        var response = await client.PostAsJsonAsync(
            "/api/patients",
            ValidPatient() with { dateOfBirth = tomorrow });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var problem = await response.Content.ReadAsStringAsync();
        Assert.Contains("Date of birth cannot be in the future.", problem);
    }

    [Fact]
    public async Task Register_with_no_contact_method_returns_400_problem_details()
    {
        var client = await CreateAuthenticatedClientAsync();

        var response = await client.PostAsJsonAsync(
            "/api/patients",
            ValidPatient() with { phoneNumber = null, email = null });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadAsStringAsync();
        Assert.Contains("At least one contact method", problem);
    }

    [Fact]
    public async Task Register_with_a_malformed_email_returns_400_problem_details()
    {
        var client = await CreateAuthenticatedClientAsync();

        var response = await client.PostAsJsonAsync(
            "/api/patients",
            ValidPatient() with { email = "not-an-email" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadAsStringAsync();
        Assert.Contains("Email is not a valid email address.", problem);
    }
}
