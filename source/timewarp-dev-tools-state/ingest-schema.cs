#region Purpose
// Decides which ingest SchemaVersion values the State plugin accepts.
#endregion

#region Design
// The JSON name is SchemaVersion, PascalCase, beside Spans and Manifests. A missing property, and 0,
// mean version 1, the shape shipped before the field existed. The accepted set is the Export
// package's current version and, once that version is greater than 1, the previous integer.
// TimeWarp.State.DevTools.Export owns that number as IngestSchema.CurrentVersion. Until the pinned
// package declares that type, the current version is 1. Unknown JSON fields are ignored by the
// Export document serializer; this type only answers the version question.
#endregion

namespace TimeWarp.DevTools.State;

public static class IngestSchemaAcceptance
{
  public const string PropertyName = "SchemaVersion";

  public static int CurrentVersion { get; } = ReadCurrentVersion();

  public static bool Accepts(int version)
  {
    if (version == CurrentVersion)
    {
      return true;
    }

    return CurrentVersion > 1 && version == CurrentVersion - 1;
  }

  internal static bool TryAccept(JsonElement root)
  {
    if (root.ValueKind != JsonValueKind.Object)
    {
      return false;
    }

    if (!root.TryGetProperty(PropertyName, out JsonElement property))
    {
      return Accepts(1);
    }

    if (property.ValueKind != JsonValueKind.Number || !property.TryGetInt32(out int raw))
    {
      return false;
    }

    int version = raw == 0 ? 1 : raw;
    return Accepts(version);
  }

  private static int ReadCurrentVersion()
  {
    const int Fallback = 1;
    Type? type = typeof(SpanIngestDocument).Assembly.GetType("TimeWarp.State.DevTools.Export.IngestSchema");
    if (type is null)
    {
      return Fallback;
    }

    FieldInfo? fieldInfo = type.GetField("CurrentVersion", BindingFlags.Public | BindingFlags.Static);
    if (fieldInfo?.FieldType == typeof(int))
    {
      object? raw = fieldInfo.IsLiteral ? fieldInfo.GetRawConstantValue() : fieldInfo.GetValue(null);
      if (raw is int version && version > 0)
      {
        return version;
      }
    }

    PropertyInfo? propertyInfo = type.GetProperty("CurrentVersion", BindingFlags.Public | BindingFlags.Static);
    if (propertyInfo?.PropertyType == typeof(int) && propertyInfo.GetValue(null) is int propertyVersion && propertyVersion > 0)
    {
      return propertyVersion;
    }

    return Fallback;
  }
}
