using Microsoft.EntityFrameworkCore;
using MyToDo.Application.Abstractions;
using MyToDo.Application.Common;
using SimpleCQRS;
using MyToDo.Application.Dtos;

namespace MyToDo.Application.Lists;

public sealed record UpdateListCommand(Guid Id, UpdateListRequest Request) : IRequest<ListPayload>;
