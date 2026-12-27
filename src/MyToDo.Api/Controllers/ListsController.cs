using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MyToDo.Application.Dtos;
using MyToDo.Application.Lists;
using SimpleCQRS;

namespace MyToDo.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/lists")]
public sealed class ListsController(IDispatcher dispatcher) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<ListPayload>>> Get([FromQuery] DateTime? changedSinceUtc, CancellationToken cancellationToken) =>
        Ok(await dispatcher.Dispatch(new GetListsQuery(changedSinceUtc), cancellationToken));

    [HttpPost]
    public async Task<ActionResult<ListPayload>> Create([FromBody] CreateListRequest request, CancellationToken cancellationToken) =>
        Ok(await dispatcher.Dispatch(new CreateListCommand(request), cancellationToken));

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<ListPayload>> Update(Guid id, [FromBody] UpdateListRequest request, CancellationToken cancellationToken) =>
        Ok(await dispatcher.Dispatch(new UpdateListCommand(id, request), cancellationToken));

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        await dispatcher.Dispatch(new DeleteListCommand(id), cancellationToken);
        return NoContent();
    }
}
