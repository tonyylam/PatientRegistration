using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace PatientRegistration.Api.Controllers;

[ApiController]
[Route("api/auth")]
public sealed class AuthController(
    IOptions<AuthCredentialsOptions> credentials,
    IJwtTokenService tokenService) : ControllerBase
{
    [HttpPost("login")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(LoginResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public ActionResult<LoginResponse> Login(LoginRequest request)
    {
        var expected = credentials.Value;

        var usernameMatches = string.Equals(request.Username, expected.Username, StringComparison.Ordinal);
        var passwordMatches = string.Equals(request.Password, expected.Password, StringComparison.Ordinal);

        if (!usernameMatches || !passwordMatches)
        {
            // Deliberately generic and identical for both failure modes: the response must
            // not reveal which field was wrong. Built as a plain ProblemDetails via
            // StatusCode(...) rather than the Problem(...) helper, because the default
            // ProblemDetailsFactory stamps every Problem() response with a per-request
            // traceId extension, which would make two otherwise-identical failure
            // responses differ byte-for-byte.
            return StatusCode(StatusCodes.Status401Unauthorized, new ProblemDetails
            {
                Title = "Unauthorized",
                Status = StatusCodes.Status401Unauthorized,
                Detail = "Invalid username or password",
            });
        }

        return Ok(new LoginResponse(tokenService.CreateToken(request.Username)));
    }
}
