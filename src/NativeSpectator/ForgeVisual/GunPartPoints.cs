using System;
using System.Collections.Generic;
using System.Numerics;
using System.Text.Json;
using ForgeCore;

namespace ForgeVisual;

public sealed class GunPartPoints
{
	private readonly Dictionary<string, GunPartPoint> _models = new Dictionary<string, GunPartPoint>(StringComparer.Ordinal);

	public IReadOnlyDictionary<string, GunPartPoint> Models => _models;

	public static GunPartPoints Parse(string json)
	{
		using JsonDocument jsonDocument = JsonDocument.Parse(json);
		JsonElement rootElement = jsonDocument.RootElement;
		if (rootElement.GetProperty("format").GetString() != "forge-gun-part-points" || !FormatVersion.Matches(rootElement))
		{
			throw new FormatException("Not a forge-gun-part-points file of schema 1.");
		}
		GunPartPoints gunPartPoints = new GunPartPoints();
		foreach (JsonProperty item in rootElement.GetProperty("models").EnumerateObject())
		{
			JsonElement v = item.Value;
			GunPartPoint gunPartPoint = new GunPartPoint(Point("muzzle"), Point("leftHand"), Point("sight"));
			if (!gunPartPoint.Muzzle.HasValue && !gunPartPoint.LeftHand.HasValue && !gunPartPoint.Sight.HasValue)
			{
				throw new FormatException("gun-part-points model " + item.Name + " gives no point.");
			}
			gunPartPoints._models[item.Name] = gunPartPoint;
			Vector3? Point(string name)
			{
				if (!v.TryGetProperty(name, out var value))
				{
					return null;
				}
				return GunHoldRules.Vector(value);
			}
		}
		return gunPartPoints;
	}

	public bool TryGet(string model, out GunPartPoint row)
	{
		return _models.TryGetValue(model, out row);
	}
}
