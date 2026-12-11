#region Purpose
// Stand-ins for the contracts attribute and the Mediator interfaces, so the fixture needs no package.
#endregion

#region Design
// Same names the repo explorer matches: ApiRouteAttribute and IRequestHandler<TRequest, TResponse>.
#endregion

namespace Sample.Foundation;

public enum HttpVerb
{
  Get,
  Post,
  Put,
  Delete,
}

[AttributeUsage(AttributeTargets.Class)]
public sealed class ApiRouteAttribute(string template, HttpVerb httpVerb) : Attribute
{
  public string Template { get; } = template;

  public HttpVerb HttpVerb { get; } = httpVerb;
}

public interface IRequest<TResponse>;

public interface IRequestHandler<in TRequest, TResponse>
  where TRequest : IRequest<TResponse>
{
  Task<TResponse> Handle(TRequest request, CancellationToken cancellationToken);
}
