#region Purpose
// Accepts POST /ingest/manifest and stores each valid State manifest in InspectorManifest.
#endregion

#region Design
// Mirrors SpanIngestEndpoint. The body is untrusted: JSON content type only, status 415, 1 MiB cap including chunked
// bodies, status 413, malformed JSON or a missing list is status 400. Each entry is manifest JSON text parsed with
// StateManifest.Parse; an entry that is null, too long, or not a manifest is skipped, not an error, so one bad
// assembly does not hide the others. The response body is the number of manifests stored. CORS uses the same
// policy as the span route.

// Route that accepts manifests. CORS is required on this route only when the policy is enabled.
// Maximum length in characters of one manifest document. Longer entries are skipped.
// SchemaVersion is checked with IngestSchema.IsAccepted, as on the span route. One store call per request, so
// the inspector raises Changed once rather than once per manifest.
#endregion

namespace TimeWarp.DevTools.State;

public static class ManifestIngestEndpoint
{
  public const string Route = "/ingest/manifest";

  public const int MaxManifestsPerRequest = 32;

  public const int MaxBodyBytes = 1_048_576;

  public const int MaxManifestLength = 524_288;

  public static void Map(IEndpointRouteBuilder endpointRouteBuilder, bool requireCors = false)
  {
    ArgumentNullException.ThrowIfNull(endpointRouteBuilder);
    RouteHandlerBuilder routeHandlerBuilder = endpointRouteBuilder.MapPost(Route, IngestAsync).DisableAntiforgery();
    if (requireCors)
    {
      routeHandlerBuilder.RequireCors(DevToolsIngestCors.PolicyName);
    }
  }

  internal static async Task<IResult> IngestAsync
  (
    HttpRequest httpRequest,
    InspectorManifest inspectorManifest,
    CancellationToken cancellationToken
  )
  {
    (IResult? failureResult, byte[]? json) = await IngestRequest.ReadAsync(httpRequest, MaxBodyBytes, cancellationToken);
    if (failureResult is not null || json is null)
    {
      return failureResult ?? Results.BadRequest();
    }

    ManifestIngestDocument? manifestIngestDocument;
    try
    {
      manifestIngestDocument = JsonSerializer.Deserialize(json, ManifestIngestJsonContext.Default.ManifestIngestDocument);
    }
    catch (JsonException)
    {
      return Results.BadRequest();
    }

    if (manifestIngestDocument is null || !IngestSchema.IsAccepted(manifestIngestDocument.SchemaVersion))
    {
      return Results.BadRequest();
    }

    IReadOnlyList<string?>? manifests = manifestIngestDocument.Manifests;
    if (manifests is null)
    {
      return Results.BadRequest();
    }

    List<StateManifest> parsed = [];
    int limit = Math.Min(manifests.Count, MaxManifestsPerRequest);
    for (int index = 0; index < limit; index++)
    {
      if (TryParse(manifests[index], out StateManifest? stateManifest))
      {
        parsed.Add(stateManifest);
      }
    }

    return Results.Ok(inspectorManifest.SetAll(parsed));
  }

  internal static bool TryParse(string? json, [NotNullWhen(true)] out StateManifest? stateManifest)
  {
    stateManifest = null;
    if (string.IsNullOrWhiteSpace(json) || json.Length > MaxManifestLength)
    {
      return false;
    }

    try
    {
      stateManifest = StateManifest.Parse(json);
      return true;
    }
    catch (Exception exception) when (exception is JsonException or FormatException or InvalidOperationException)
    {
      return false;
    }
  }
}
