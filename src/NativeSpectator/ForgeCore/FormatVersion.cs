using System.Text.Json;

namespace ForgeCore;

public static class FormatVersion
{
	public const string Current = "1.0.0";

	public static bool Matches(JsonElement root, string field = "schemaVersion")
	{
		if (root.ValueKind == JsonValueKind.Object && root.TryGetProperty(field, out var value) && value.ValueKind == JsonValueKind.String)
		{
			return value.GetString() == "1.0.0";
		}
		return false;
	}
}
