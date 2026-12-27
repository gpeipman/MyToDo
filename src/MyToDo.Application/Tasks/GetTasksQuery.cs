using SimpleCQRS;
using MyToDo.Application.Dtos;

namespace MyToDo.Application.Tasks;

public sealed record GetTasksQuery(string? ListId, string? View, string? Search, string? Sort, DateTime? ChangedSinceUtc = null)
    : IRequest<IReadOnlyList<TaskPayload>>;
