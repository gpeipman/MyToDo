using Microsoft.EntityFrameworkCore;
using MyToDo.Application.Abstractions;
using MyToDo.Application.Common;
using SimpleCQRS;
using MyToDo.Application.Dtos;

namespace MyToDo.Application.Subtasks;

public sealed record UpdateSubtaskCommand(Guid TaskId, Guid StepId, UpdateSubtaskRequest Request) : IRequest<SubtaskPayload>;
