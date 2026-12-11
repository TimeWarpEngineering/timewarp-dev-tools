#region Purpose
// Admin.Roles slice contract whose route template is a constant.
#endregion

#region Design
// The Pages suffix is structural, so the slice id stays Admin.Roles.
#endregion

namespace Sample.Features.Admin.Roles.Pages;

using Sample.Foundation;

public static class GetRole
{
  public const string Route = "api/admin/roles/{RoleId}";

  [ApiRoute(Route, HttpVerb.Get)]
  public sealed class Query : IRequest<string>
  {
    public int RoleId { get; set; }
  }
}
