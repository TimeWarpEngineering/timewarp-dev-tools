#region Purpose
// Reads one untrusted ingest body and applies the shared status codes and schema rule.
#endregion

#region Design
// Both ingest routes use this so the limits cannot drift. A non-JSON content type is 415. A declared
// Content-Length over the cap, a chunked body over the cap, and Kestrel's body-size rejection are
// 413. Malformed JSON, a non-object, and a SchemaVersion outside the accepted set are 400.
// The returned bytes are deserialized with the Export package's JsonSerializerContext, which ignores
// fields it does not declare.
#endregion

namespace TimeWarp.DevTools.State;

internal static class IngestRequest
{
  public static async Task<(IResult? Failure, byte[]? Json)> ReadAsync
  (
    HttpRequest httpRequest,
    int maxBodyBytes,
    CancellationToken cancellationToken
  )
  {
    ArgumentNullException.ThrowIfNull(httpRequest);
    if (!httpRequest.HasJsonContentType())
    {
      return (Results.StatusCode(StatusCodes.Status415UnsupportedMediaType), null);
    }

    if (httpRequest.ContentLength is > 0 && httpRequest.ContentLength > maxBodyBytes)
    {
      return (Results.StatusCode(StatusCodes.Status413PayloadTooLarge), null);
    }

    IHttpMaxRequestBodySizeFeature? httpMaxRequestBodySizeFeature =
      httpRequest.HttpContext.Features.Get<IHttpMaxRequestBodySizeFeature>();
    if (httpMaxRequestBodySizeFeature is { IsReadOnly: false })
    {
      httpMaxRequestBodySizeFeature.MaxRequestBodySize = maxBodyBytes;
    }

    try
    {
      using MemoryStream memoryStream = new();
      byte[] buffer = new byte[8192];
      int total = 0;
      while (true)
      {
        int read = await httpRequest.Body.ReadAsync(buffer, cancellationToken);
        if (read == 0)
        {
          break;
        }

        total += read;
        if (total > maxBodyBytes)
        {
          return (Results.StatusCode(StatusCodes.Status413PayloadTooLarge), null);
        }

        memoryStream.Write(buffer.AsSpan(0, read));
      }

      byte[] json = memoryStream.ToArray();
      try
      {
        using JsonDocument jsonDocument = JsonDocument.Parse(json);
        if (!IngestSchemaAcceptance.TryAccept(jsonDocument.RootElement))
        {
          return (Results.BadRequest(), null);
        }
      }
      catch (JsonException)
      {
        return (Results.BadRequest(), null);
      }

      return (null, json);
    }
    catch (BadHttpRequestException badHttpRequestException) when (badHttpRequestException.StatusCode == StatusCodes.Status413PayloadTooLarge)
    {
      return (Results.StatusCode(StatusCodes.Status413PayloadTooLarge), null);
    }
  }
}
