using System;
using System.Collections.Generic;
using System.Numerics;
using System.Text.Json;
using ForgeCore;

namespace ForgeVisual;

public sealed class GunHoldRules
{
	public float ShownScale { get; private init; }

	public float LengthMin { get; private init; }

	public float LengthMax { get; private init; }

	public Vector3 RightPalm { get; private init; }

	public Vector3 LeftPalm { get; private init; }

	public Vector3 Hold { get; private init; }

	public int HipItemFov { get; private init; }

	public float HipItemFovWeight { get; private init; }

	public float MaxReach { get; private init; }

	public float NearReach { get; private init; }

	public int OpenSightLookFov { get; private init; }

	public IReadOnlyDictionary<string, GunHoldPreset> Presets { get; private init; } = new Dictionary<string, GunHoldPreset>();

	public GunHoldPreset? PresetForHand(string leftAnim)
	{
		foreach (GunHoldPreset value in Presets.Values)
		{
			if (value.LeftAnim == leftAnim)
			{
				return value;
			}
		}
		return null;
	}

	public static GunHoldRules Parse(string json)
	{
		using JsonDocument jsonDocument = JsonDocument.Parse(json);
		JsonElement rootElement = jsonDocument.RootElement;
		if (rootElement.GetProperty("format").GetString() != "forge-gun-hold" || !FormatVersion.Matches(rootElement))
		{
			throw new FormatException("Not a forge-gun-hold file of schema 1.");
		}
		GunHoldRules gunHoldRules = new GunHoldRules
		{
			ShownScale = rootElement.GetProperty("length").GetProperty("shownScale").GetSingle(),
			LengthMin = rootElement.GetProperty("length").GetProperty("min").GetSingle(),
			LengthMax = rootElement.GetProperty("length").GetProperty("max").GetSingle(),
			RightPalm = Vector(rootElement.GetProperty("palm").GetProperty("right")),
			LeftPalm = Vector(rootElement.GetProperty("palm").GetProperty("left")),
			Hold = Vector(rootElement.GetProperty("hold").GetProperty("offset")),
			HipItemFov = rootElement.GetProperty("hold").GetProperty("hipItemFov").GetInt32(),
			HipItemFovWeight = rootElement.GetProperty("hold").GetProperty("hipItemFovWeight").GetSingle(),
			MaxReach = rootElement.GetProperty("reach").GetProperty("max").GetSingle(),
			NearReach = rootElement.GetProperty("reach").GetProperty("near").GetSingle(),
			OpenSightLookFov = rootElement.GetProperty("sight").GetProperty("openLookFov").GetInt32(),
			Presets = ParsePresets(rootElement.GetProperty("presets"))
		};
		int openSightLookFov = gunHoldRules.OpenSightLookFov;
		if ((openSightLookFov < 10 || openSightLookFov > 120) ? true : false)
		{
			throw new FormatException("gun-hold sight openLookFov must be 10-120 degrees.");
		}
		if (!(gunHoldRules.LengthMin > 0f) || !(gunHoldRules.LengthMax >= gunHoldRules.LengthMin))
		{
			throw new FormatException("gun-hold length needs 0 < min <= max.");
		}
		if (!(gunHoldRules.ShownScale > 0f) || !float.IsFinite(gunHoldRules.ShownScale))
		{
			throw new FormatException("gun-hold shownScale must be positive.");
		}
		openSightLookFov = gunHoldRules.HipItemFov;
		if ((openSightLookFov < 10 || openSightLookFov > 120) ? true : false)
		{
			throw new FormatException("gun-hold hipItemFov must be 10-120 degrees.");
		}
		if (!(gunHoldRules.HipItemFovWeight >= 0f) || !(gunHoldRules.HipItemFovWeight <= 1f))
		{
			throw new FormatException("gun-hold hipItemFovWeight must be 0-1.");
		}
		if (!(gunHoldRules.NearReach > 0f) || !(gunHoldRules.MaxReach >= gunHoldRules.NearReach))
		{
			throw new FormatException("gun-hold reach needs 0 < near <= max.");
		}
		return gunHoldRules;
	}

	private static Dictionary<string, GunHoldPreset> ParsePresets(JsonElement presets)
	{
		Dictionary<string, GunHoldPreset> dictionary = new Dictionary<string, GunHoldPreset>(StringComparer.Ordinal);
		foreach (JsonProperty item in presets.EnumerateObject())
		{
			JsonProperty p = item;
			JsonElement v;
			if (!(p.Name == "about"))
			{
				v = p.Value;
				dictionary[p.Name] = new GunHoldPreset(p.Name, v.GetProperty("gear").GetUInt32(), v.GetProperty("leftAnim").GetString(), v.GetProperty("rightAnim").GetString(), Node("right"), Node("left"), Vector(v.GetProperty("muzzle")), v.TryGetProperty("sight", out var value) ? new Vector3?(Vector(value)) : null);
			}
			GunFrame Node(string side)
			{
				JsonElement property = v.GetProperty(side);
				JsonElement property2 = property.GetProperty("rotation");
				if (property2.GetArrayLength() != 4)
				{
					throw new FormatException("gun-hold preset " + p.Name + " " + side + " rotation has four numbers.");
				}
				Quaternion value2 = new Quaternion(property2[0].GetSingle(), property2[1].GetSingle(), property2[2].GetSingle(), property2[3].GetSingle());
				if (!(MathF.Abs(value2.Length() - 1f) <= 0.001f))
				{
					throw new FormatException("gun-hold preset " + p.Name + " " + side + " rotation must be a unit quaternion.");
				}
				return new GunFrame(Vector(property.GetProperty("at")), Quaternion.Normalize(value2));
			}
		}
		if (dictionary.Count == 0)
		{
			throw new FormatException("gun-hold has no presets.");
		}
		return dictionary;
	}

	internal static Vector3 Vector(JsonElement value)
	{
		if (value.GetArrayLength() != 3)
		{
			throw new FormatException("gun-hold vectors have three numbers.");
		}
		Vector3 result = new Vector3(value[0].GetSingle(), value[1].GetSingle(), value[2].GetSingle());
		if (!float.IsFinite(result.X) || !float.IsFinite(result.Y) || !float.IsFinite(result.Z))
		{
			throw new FormatException("gun-hold vectors must be finite.");
		}
		return result;
	}
}
