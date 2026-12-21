#region Purpose
// Adds the ingest CORS policy when the host is allowed to accept browser posts.
#endregion

#region Design
// Runs when CORS options are built. IsEnabled is the same check MapEndpoints uses for RequireCors,
// so a host that does not qualify gets no policy and the routes do not require one.
#endregion

namespace TimeWarp.DevTools.State;

internal sealed class DevToolsIngestCorsSetup(IHostEnvironment hostEnvironment, IConfiguration configuration) : IConfigureOptions<CorsOptions>
{
  public void Configure(CorsOptions options)
  {
    ArgumentNullException.ThrowIfNull(options);
    if (!DevToolsIngestCors.IsEnabled(hostEnvironment, configuration))
    {
      return;
    }

    if (options.GetPolicy(DevToolsIngestCors.PolicyName) is not null)
    {
      return;
    }

    string[] origins = DevToolsIngestCors.ReadOrigins(configuration);
    options.AddPolicy(DevToolsIngestCors.PolicyName, corsPolicyBuilder =>
    {
      corsPolicyBuilder.WithOrigins(origins)
        .WithMethods(HttpMethods.Post)
        .WithHeaders(HeaderNames.ContentType)
        .SetPreflightMaxAge(TimeSpan.FromMinutes(10));
    });
  }
}
