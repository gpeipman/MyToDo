using SimpleCQRS;
using MyToDo.Application.Dtos;

namespace MyToDo.Application.Lists;

public sealed record GetListsQuery(DateTime? ChangedSinceUtc = null) : IRequest<IReadOnlyList<ListPayload>>;
