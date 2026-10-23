using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Json;

namespace PatientRegistration.Api.Tests;

public sealed class AuthControllerTests : IClassFixture<PatientRegistrationApiFactory>
{
    private readonly PatientRegistrationApiFactory _factory;

    public AuthControllerTests(PatientRegistrationApiFactory factory) => _factory = factory;

    private sealed record LoginBody(string? username, string? password);

    private sealed record TokenBody(string Token);

    [Fact]
    public async Task Valid_credentials_return_a_token()
    {
        var client = _factory.CreateClient();

        var response = await client.PostAsJsonAsync(
            "/api/auth/login",
            new LoginBody(PatientRegistrationApiFactory.ValidUsername, PatientRegistrationApiFactory.ValidPassword));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<TokenBody>();
        Assert.NotNull(body);
        Assert.False(string.IsNullOrWhiteSpace(body.Token));
    }

    [Fact]
    public async Task Issued_token_carries_the_expected_issuer_audience_subject_and_five_minute_expiry()
    {
        var client = _factory.CreateClient();
        var issuedAt = DateTime.UtcNow;

        var response = await client.PostAsJsonAsync(
            "/api/auth/login",
            new LoginBody(PatientRegistrationApiFactory.ValidUsername, PatientRegistrationApiFactory.ValidPassword));
        var body = await response.Content.ReadFromJsonAsync<TokenBody>();

        var token = new JwtSecurityTokenHandler().ReadJwtToken(body!.Token);
        Assert.Equal(PatientRegistrationApiFactory.JwtIssuer, token.Issuer);
        Assert.Contains(PatientRegistrationApiFactory.JwtAudience, token.Audiences);
        Assert.Equal(
            PatientRegistrationApiFactory.ValidUsername,
            token.Claims.Single(c => c.Type == JwtRegisteredClaimNames.Sub).Value);

        var expectedExpiry = issuedAt.AddMinutes(5);
        Assert.InRange(token.ValidTo, expectedExpiry.AddSeconds(-30), expectedExpiry.AddSeconds(30));
    }

    [Fact]
    public async Task Wrong_username_returns_401_with_a_generic_message()
    {
        var client = _factory.CreateClient();

        var response = await client.PostAsJsonAsync(
            "/api/auth/login",
            new LoginBody("wrong-user", PatientRegistrationApiFactory.ValidPassword));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        var problem = await response.Content.ReadAsStringAsync();
        Assert.Contains("Invalid username or password", problem);
    }

    [Fact]
    public async Task Wrong_password_returns_401_with_a_generic_message()
    {
        var client = _factory.CreateClient();

        var response = await client.PostAsJsonAsync(
            "/api/auth/login",
            new LoginBody(PatientRegistrationApiFactory.ValidUsername, "wrong-password"));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        var problem = await response.Content.ReadAsStringAsync();
        Assert.Contains("Invalid username or password", problem);
    }

    [Fact]
    public async Task Failure_message_does_not_reveal_which_field_was_wrong()
    {
        var client = _factory.CreateClient();

        var wrongUser = await client.PostAsJsonAsync(
            "/api/auth/login",
            new LoginBody("wrong-user", PatientRegistrationApiFactory.ValidPassword));
        var wrongPassword = await client.PostAsJsonAsync(
            "/api/auth/login",
            new LoginBody(PatientRegistrationApiFactory.ValidUsername, "wrong-password"));

        Assert.Equal(
            await wrongUser.Content.ReadAsStringAsync(),
            await wrongPassword.Content.ReadAsStringAsync());
    }

    [Theory]
    [InlineData(null, "register")]
    [InlineData("", "register")]
    [InlineData("   ", "register")]
    [InlineData("tonyl", null)]
    [InlineData("tonyl", "")]
    public async Task Missing_or_blank_credentials_return_400(string? username, string? password)
    {
        var client = _factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/auth/login", new LoginBody(username, password));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}
