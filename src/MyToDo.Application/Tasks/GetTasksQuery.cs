using Microsoft.EntityFrameworkCore;
using MyToDo.Application.Abstractions;
using MyToDo.Application.Common;
using SimpleCQRS;
using MyToDo.Application.Dtos;

namespace MyToDo.Application.Tasks;

public sealed record GetTasksQuery(string? ListId, string? View, string? Search, string? Sort)
    : IRequest<IReadOnlyList<TaskPayload>>;
