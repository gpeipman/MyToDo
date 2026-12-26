using MyToDo.Application.Abstractions;
using MyToDo.Application.Common;
using SimpleCQRS;
using MyToDo.Application.Dtos;
using MyToDo.Domain.Entities;

namespace MyToDo.Application.Tasks;

public sealed record CreateTaskCommand(CreateTaskRequest Request) : IRequest<TaskPayload>;
