using Microsoft.EntityFrameworkCore;
using MyToDo.Application.Abstractions;
using MyToDo.Application.Common;
using SimpleCQRS;
using MyToDo.Application.Dtos;
using MyToDo.Domain.Entities;

namespace MyToDo.Application.Auth;

public sealed record RegisterCommand(RegisterRequest Request) : IRequest<AuthResponse>;
