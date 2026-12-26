using Microsoft.EntityFrameworkCore;
using MyToDo.Application.Abstractions;
using MyToDo.Application.Common;
using SimpleCQRS;
using MyToDo.Application.Dtos;

namespace MyToDo.Application.Auth;

public sealed record LoginCommand(LoginRequest Request) : IRequest<AuthResponse>;
