#region Purpose
// Handler for the Admin.Roles route.
#endregion

#region Design
// Internal on purpose: the explorer links internal handlers too.
#endregion

namespace Sample.Features.Admin.Roles.Application;

using Sample.Foundation;
using Sample.Features.Admin.Roles.Pages;

internal sealed class GetRoleHandler : IRequestHandler<GetRole.Query, string>
{
  public Task<string> Handle(GetRole.Query request, CancellationToken cancellationToken) =>
    Task.FromResult("Role " + request.RoleId.ToString(System.Globalization.CultureInfo.InvariantCulture));
}
