#region Purpose
// Accepts POST /ingest/spans and appends captured spans to InspectorLog.
#endregion

#region Design
// Does not dispatch. The circuit hears InspectorLog.Changed and dispatches NoteDataChanged on its
// own store. Ingest filters inspector spans to prevent feedback loops. The body is
// untrusted: JSON content type only, status 415, 1 MiB cap including chunked bodies, status 413, null-safe
// mapping, and snapshots capped at MaxSnapshotLength. InspectorLog records each 413 refusal.

// Route that accepts span batches. CORS is required on this route only when the policy is enabled.
// SchemaVersion is read from the Export document and checked with IngestSchema.IsAccepted before any
// span is stored. A missing property deserializes as 0, which IngestSchema treats as version 1.
#endregion

namespace TimeWarp.DevTools.State;

public static class SpanIngestEndpoint
{
  public const string Route = "/ingest/spans";

  public const int MaxSpansPerRequest = 512;

  public const int MaxBodyBytes = 1_048_576;

  public const int MaxSnapshotLength = 65_536;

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
    InspectorLog inspectorLog,
    CancellationToken cancellationToken
  )
  {
    (IResult? failureResult, byte[]? json) = await IngestRequest.ReadAsync(httpRequest, MaxBodyBytes, cancellationToken);
    if (failureResult is not null || json is null)
    {
      if (failureResult is IStatusCodeHttpResult { StatusCode: StatusCodes.Status413PayloadTooLarge })
      {
        inspectorLog.RecordOversizedBatch();
      }

      return failureResult ?? Results.BadRequest();
    }

    SpanIngestDocument? spanIngestDocument;
    try
    {
      spanIngestDocument = JsonSerializer.Deserialize(json, SpanIngestJsonContext.Default.SpanIngestDocument);
    }
    catch (JsonException)
    {
      return Results.BadRequest();
    }

    if (spanIngestDocument is null || !IngestSchema.IsAccepted(spanIngestDocument.SchemaVersion))
    {
      return Results.BadRequest();
    }

    IReadOnlyList<SpanIngestItem?>? spans = spanIngestDocument.Spans;
    if (spans is null)
    {
      return Results.BadRequest();
    }

    int limit = Math.Min(spans.Count, MaxSpansPerRequest);
    List<ActionLogEntry> entries = new(limit);
    for (int index = 0; index < limit; index++)
    {
      SpanIngestItem? spanIngestItem = spans[index];
      if (spanIngestItem is null || !TryMap(spanIngestItem, out ActionLogEntry? actionLogEntry))
      {
        continue;
      }

      entries.Add(actionLogEntry);
    }

    inspectorLog.AddRange(entries);
    return Results.Ok(entries.Count);
  }

  internal static bool TryMap(SpanIngestItem spanIngestItem, out ActionLogEntry actionLogEntry)
  {
    ArgumentNullException.ThrowIfNull(spanIngestItem);
    string stateTypeName = Attribute(spanIngestItem, InspectorCapture.StateTypeTagName);
    string inspectorTag = Attribute(spanIngestItem, "timewarp.state.inspector");
    if (string.Equals(inspectorTag, "true", StringComparison.OrdinalIgnoreCase)
        || string.Equals(stateTypeName, nameof(InspectorState), StringComparison.Ordinal))
    {
      actionLogEntry = null!;
      return false;
    }

    string actionName = Attribute(spanIngestItem, InspectorCapture.ActionTagName);
    if (actionName.Length == 0)
    {
      actionName = spanIngestItem.Name ?? "";
    }

    IReadOnlyDictionary<string, string> attributes = CopyAttributes(spanIngestItem);
    string kind = Attribute(spanIngestItem, InspectorCapture.KindTagName);
    if (kind.Length == 0 && string.Equals(actionName, InspectorCapture.InitKind, StringComparison.Ordinal))
    {
      kind = InspectorCapture.InitKind;
    }

    (string? snapshotJson, bool snapshotTruncated) = LatestSnapshot(spanIngestItem);
    long milliseconds = spanIngestItem.StartTimeUnixMilliseconds;
    DateTime startTimeUtc = milliseconds <= 0 || milliseconds > DateTimeOffset.MaxValue.ToUnixTimeMilliseconds()
      ? DateTime.UnixEpoch
      : DateTimeOffset.FromUnixTimeMilliseconds(milliseconds).UtcDateTime;

    actionLogEntry = new ActionLogEntry
    {
      Sequence = 0,
      Name = spanIngestItem.Name ?? "",
      ActionName = actionName,
      StateTypeName = stateTypeName,
      Status = spanIngestItem.Status ?? "",
      DurationMilliseconds = spanIngestItem.DurationMilliseconds,
      StartTimeUtc = startTimeUtc,
      SpanId = spanIngestItem.SpanId ?? "",
      SnapshotJson = snapshotJson,
      SnapshotTruncated = snapshotTruncated,
      Kind = kind,
      StoreId = Attribute(spanIngestItem, InspectorCapture.StoreTagName),
      RenderKind = ParseRender(Attribute(spanIngestItem, InspectorCapture.RenderTagName)),
      Runtime = Attribute(spanIngestItem, InspectorCapture.RuntimeTagName),
      Attributes = attributes
    };
    return true;
  }

  private static RenderKind ParseRender(string render)
  {
    if (string.Equals(render, InspectorCapture.PrerenderRender, StringComparison.OrdinalIgnoreCase))
    {
      return RenderKind.Prerender;
    }

    if (string.Equals(render, InspectorCapture.InteractiveRender, StringComparison.OrdinalIgnoreCase))
    {
      return RenderKind.Interactive;
    }

    return RenderKind.Unknown;
  }

  private static IReadOnlyDictionary<string, string> CopyAttributes(SpanIngestItem spanIngestItem)
  {
    if (spanIngestItem.Attributes is null || spanIngestItem.Attributes.Count == 0)
    {
      return ImmutableDictionary<string, string>.Empty;
    }

    ImmutableDictionary<string, string>.Builder builder =
      ImmutableDictionary.CreateBuilder<string, string>(StringComparer.Ordinal);
    foreach (KeyValuePair<string, string> keyValuePair in spanIngestItem.Attributes)
    {
      if (keyValuePair.Value is null)
      {
        continue;
      }

      builder[keyValuePair.Key] = keyValuePair.Value;
    }

    return builder.ToImmutable();
  }

  private static string Attribute(SpanIngestItem spanIngestItem, string name)
  {
    if (spanIngestItem.Attributes is not null && spanIngestItem.Attributes.TryGetValue(name, out string? value) && value is not null)
    {
      return value;
    }

    return "";
  }

  private static (string? Json, bool Truncated) LatestSnapshot(SpanIngestItem spanIngestItem)
  {
    string? json = null;
    bool truncated = false;
    foreach (SpanIngestEvent? spanIngestEvent in spanIngestItem.Events ?? [])
    {
      if (spanIngestEvent is null || spanIngestEvent.Attributes is null)
      {
        continue;
      }

      if
      (
        !string.Equals(spanIngestEvent.Name, InspectorCapture.SnapshotEventName, StringComparison.Ordinal)
        && !string.Equals(spanIngestEvent.Name, InspectorCapture.DiffEventName, StringComparison.Ordinal)
      )
      {
        continue;
      }

      if (!spanIngestEvent.Attributes.TryGetValue(InspectorCapture.SnapshotJsonTagName, out string? eventJson))
      {
        continue;
      }

      json = eventJson ?? "";
      truncated = spanIngestEvent.Attributes.TryGetValue(InspectorCapture.SnapshotTruncatedTagName, out string? truncatedText)
        && string.Equals(truncatedText, "true", StringComparison.OrdinalIgnoreCase);
      if (json.Length > MaxSnapshotLength)
      {
        json = json[..MaxSnapshotLength];
        truncated = true;
      }
    }

    return (json, truncated);
  }
}
