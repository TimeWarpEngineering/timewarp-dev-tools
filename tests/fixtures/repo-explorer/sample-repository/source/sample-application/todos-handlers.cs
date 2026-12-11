#region Purpose
// Handlers for the Todos routes, in a different project from their contracts.
#endregion

#region Design
// CreateTodo uses a nested Handler class, like timewarp-architecture.
#endregion

namespace Sample.Features.Todos.Application;

using Sample.Foundation;
using Sample.Features.Todos;

public sealed class GetTodoHandler : IRequestHandler<GetTodo.Query, GetTodo.Response>
{
  public Task<GetTodo.Response> Handle(GetTodo.Query request, CancellationToken cancellationToken) =>
    Task.FromResult(new GetTodo.Response(request.TodoId, "Sample"));
}

public static class CreateTodoApplication
{
  public sealed class Handler : IRequestHandler<CreateTodo.Command, CreateTodo.Response>
  {
    public Task<CreateTodo.Response> Handle(CreateTodo.Command request, CancellationToken cancellationToken) =>
      Task.FromResult(new CreateTodo.Response(1));
  }
}
