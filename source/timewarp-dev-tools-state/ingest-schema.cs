#region Purpose
// Decides which ingest SchemaVersion values the State plugin accepts.
#endregion

#region Design
// The JSON name is SchemaVersion, PascalCase, beside Spans and Manifests. A missing property, and 0,
// mean version 1, the shape shipped before the field existed. The accepted set is the Export
// package's current version and, once that version is greater than 1, the previous integer.
// The pinned Export package (12.0.0-beta.22) declares no schema version, so CurrentVersion is a
// const 1. When a pin adds one, replace this const with the Export constant so a mismatch breaks
// the build. The span-ingest-endpoint runfile fails while the pinned Export assembly declares a
// SchemaVersion and this const still stands. No reflection lookup: a renamed Export member would
// fall back to 1 silently. Unknown JSON fields are ignored by the Export document serializer; this
// type only answers the version question.
#endregion

namespace TimeWarp.DevTools.State;

public static class IngestSchemaAcceptance
{
  public const string PropertyName = "SchemaVersion";

  public const int CurrentVersion = 1;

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
}
