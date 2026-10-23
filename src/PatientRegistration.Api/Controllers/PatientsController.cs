using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PatientRegistration.Application;

namespace PatientRegistration.Api.Controllers;

/// <summary>
/// [Authorize] is applied at the class level, which covers all three actions — a request
/// without a valid bearer token is rejected with 401 by the JWT middleware before any
/// action body runs.
/// </summary>
[ApiController]
[Route("api/patients")]
[Authorize]
public sealed class PatientsController(
    RegisterPatientHandler registerHandler,
    GetPatientHandler getHandler,
    ListPatientsHandler listHandler) : ControllerBase
{
    [HttpPost]
    [ProducesResponseType(typeof(PatientResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<PatientResponse>> Register(
        RegisterPatientRequest request,
        CancellationToken ct)
    {
        var response = await registerHandler.HandleAsync(request, ct);

        return CreatedAtAction(nameof(GetById), new { id = response.Id }, response);
    }

    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<PatientResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<IReadOnlyList<PatientResponse>>> List(CancellationToken ct) =>
        Ok(await listHandler.HandleAsync(ct));

    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(PatientResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PatientResponse>> GetById(Guid id, CancellationToken ct)
    {
        var response = await getHandler.HandleAsync(id, ct);

        return response is null ? NotFound() : Ok(response);
    }
}
