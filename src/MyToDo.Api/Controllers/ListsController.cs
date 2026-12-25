using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MyToDo.Application.Cqrs;
using MyToDo.Application.Dtos;
using MyToDo.Application.Lists;

namespace MyToDo.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/lists")]
public sealed class ListsController(ISender sender) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<ListPayload>>> Get(CancellationToken cancellationToken) =>
        Ok(await sender.Send(new GetListsQuery(), cancellationToken));

    [HttpPost]
    public async Task<ActionResult<ListPayload>> Create([FromBody] CreateListRequest request, CancellationToken cancellationToken) =>
        Ok(await sender.Send(new CreateListCommand(request), cancellationToken));

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<ListPayload>> Update(Guid id, [FromBody] UpdateListRequest request, CancellationToken cancellationToken) =>
        Ok(await sender.Send(new UpdateListCommand(id, request), cancellationToken));

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new DeleteListCommand(id), cancellationToken);
        return NoContent();
    }
}
