using Microsoft.EntityFrameworkCore;
using MyToDo.Application.Abstractions;
using MyToDo.Application.Common;
using SimpleCQRS;
using MyToDo.Application.Dtos;

namespace MyToDo.Application.Tasks;

public sealed record UpdateTaskCommand(Guid Id, UpdateTaskRequest Request) : IRequest<TaskPayload>;
