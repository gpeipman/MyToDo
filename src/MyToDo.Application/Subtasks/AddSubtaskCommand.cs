using MyToDo.Application.Abstractions;
using MyToDo.Application.Common;
using SimpleCQRS;
using MyToDo.Application.Dtos;
using MyToDo.Domain.Entities;

namespace MyToDo.Application.Subtasks;

public sealed record AddSubtaskCommand(Guid TaskId, CreateSubtaskRequest Request) : IRequest<SubtaskPayload>;
