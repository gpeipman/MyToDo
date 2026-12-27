using SimpleCQRS;
using MyToDo.Application.Dtos;

namespace MyToDo.Application.Subtasks;

public sealed record GetSubtasksQuery(DateTime? ChangedSinceUtc = null) : IRequest<IReadOnlyList<SubtaskPayload>>;
