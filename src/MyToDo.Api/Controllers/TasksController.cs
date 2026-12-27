using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MyToDo.Application.Dtos;
using MyToDo.Application.Subtasks;
using SimpleCQRS;
using AppTasks = MyToDo.Application.Tasks;

namespace MyToDo.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/tasks")]
public sealed class TasksController(IDispatcher dispatcher) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<TaskPayload>>> Get(
        [FromQuery] string? listId, [FromQuery] string? view, [FromQuery] string? search,
        [FromQuery] string? sort, [FromQuery] DateTime? changedSinceUtc, CancellationToken cancellationToken) =>
        Ok(await dispatcher.Dispatch(new AppTasks.GetTasksQuery(listId, view, search, sort, changedSinceUtc), cancellationToken));

    [HttpPost]
    public async Task<ActionResult<TaskPayload>> Create([FromBody] CreateTaskRequest request, CancellationToken cancellationToken) =>
        Ok(await dispatcher.Dispatch(new AppTasks.CreateTaskCommand(request), cancellationToken));

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<TaskPayload>> Update(Guid id, [FromBody] UpdateTaskRequest request, CancellationToken cancellationToken) =>
        Ok(await dispatcher.Dispatch(new AppTasks.UpdateTaskCommand(id, request), cancellationToken));

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        await dispatcher.Dispatch(new AppTasks.DeleteTaskCommand(id), cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/complete")]
    public async Task<ActionResult<TaskPayload>> Complete(Guid id, CancellationToken cancellationToken) =>
        Ok(await dispatcher.Dispatch(new AppTasks.CompleteTaskCommand(id), cancellationToken));

    [HttpPost("{id:guid}/reopen")]
    public async Task<ActionResult<TaskPayload>> Reopen(Guid id, CancellationToken cancellationToken) =>
        Ok(await dispatcher.Dispatch(new AppTasks.ReopenTaskCommand(id), cancellationToken));

    [HttpPost("{id:guid}/move")]
    public async Task<ActionResult<TaskPayload>> Move(Guid id, [FromBody] MoveTaskRequest request, CancellationToken cancellationToken) =>
        Ok(await dispatcher.Dispatch(new AppTasks.MoveTaskCommand(id, request), cancellationToken));

    [HttpPost("{id:guid}/steps")]
    public async Task<ActionResult<SubtaskPayload>> AddStep(Guid id, [FromBody] CreateSubtaskRequest request, CancellationToken cancellationToken) =>
        Ok(await dispatcher.Dispatch(new AddSubtaskCommand(id, request), cancellationToken));

    [HttpPut("{id:guid}/steps/{stepId:guid}")]
    public async Task<ActionResult<SubtaskPayload>> UpdateStep(
        Guid id, Guid stepId, [FromBody] UpdateSubtaskRequest request, CancellationToken cancellationToken) =>
        Ok(await dispatcher.Dispatch(new UpdateSubtaskCommand(id, stepId, request), cancellationToken));

    [HttpDelete("{id:guid}/steps/{stepId:guid}")]
    public async Task<IActionResult> DeleteStep(Guid id, Guid stepId, CancellationToken cancellationToken)
    {
        await dispatcher.Dispatch(new DeleteSubtaskCommand(id, stepId), cancellationToken);
        return NoContent();
    }
}
