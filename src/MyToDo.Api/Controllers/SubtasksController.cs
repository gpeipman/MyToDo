using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MyToDo.Application.Dtos;
using MyToDo.Application.Subtasks;
using SimpleCQRS;

namespace MyToDo.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/subtasks")]
public sealed class SubtasksController(IDispatcher dispatcher) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<SubtaskPayload>>> Get([FromQuery] DateTime? changedSinceUtc, CancellationToken cancellationToken) =>
        Ok(await dispatcher.Dispatch(new GetSubtasksQuery(changedSinceUtc), cancellationToken));
}
