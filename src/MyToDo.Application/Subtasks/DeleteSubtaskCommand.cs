using Microsoft.EntityFrameworkCore;
using MyToDo.Application.Abstractions;
using MyToDo.Application.Common;
using SimpleCQRS;
using MyToDo.Application.Dtos;

namespace MyToDo.Application.Subtasks;

public sealed record DeleteSubtaskCommand(Guid TaskId, Guid StepId) : IRequest<SubtaskPayload>;
