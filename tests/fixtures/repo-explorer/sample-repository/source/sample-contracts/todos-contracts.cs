#region Purpose
// Todos slice contracts: three routes.
#endregion

#region Design
// DeleteTodo has no handler on purpose; the page shows No handler for it.
#endregion

namespace Sample.Features.Todos;

using Sample.Foundation;

public static partial class GetTodo
{
  [ApiRoute("api/todos/{TodoId}", HttpVerb.Get)]
  public sealed class Query : IRequest<Response>
  {
    public int TodoId { get; set; }
  }

  public sealed record Response(int TodoId, string Title);
}

public static partial class CreateTodo
{
  [ApiRoute("api/todos", HttpVerb.Post)]
  public sealed class Command : IRequest<Response>
  {
    public string Title { get; set; } = "";
  }

  public sealed record Response(int TodoId);
}

public static partial class DeleteTodo
{
  [ApiRoute("api/todos/{TodoId}", HttpVerb.Delete)]
  public sealed class Command : IRequest<bool>
  {
    public int TodoId { get; set; }
  }
}
