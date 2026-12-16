using System;
using System.Collections.Generic;
using System.IO;
using System.Numerics;
using System.Reflection;
using System.Text.Json;
using ForgeCore;

namespace ForgeVisual;

public sealed class GunGrips
{
	private readonly Dictionary<string, GunGripEntry> _models = new Dictionary<string, GunGripEntry>(StringComparer.Ordinal);

	public IReadOnlyDictionary<string, GunGripEntry> Models => _models;

	public static GunGrips Parse(string json)
	{
		using JsonDocument jsonDocument = JsonDocument.Parse(json);
		JsonElement rootElement = jsonDocument.RootElement;
		if (rootElement.GetProperty("format").GetString() != "forge-gun-grips" || !FormatVersion.Matches(rootElement))
		{
			throw new FormatException("Not a forge-gun-grips file of schema 2.");
		}
		GunGrips gunGrips = new GunGrips();
		JsonElement value = rootElement.GetProperty("models");
		foreach (JsonProperty item in value.EnumerateObject())
		{
			JsonProperty model = item;
			JsonElement v = model.Value;
			string[] array = new string[2] { "rightHand", "leftHand" };
			foreach (string text in array)
			{
				if (v.TryGetProperty(text, out value))
				{
					throw new FormatException("gun-grips model " + model.Name + " gives " + text + ": hands come from the model's RightHand and LeftHand sockets and the preset's vanilla hold, and adjust is the per-gun fine-tune.");
				}
			}
			JsonElement value2;
			string text2 = (v.TryGetProperty("preset", out value2) ? value2.GetString() : null);
			if (string.IsNullOrEmpty(text2))
			{
				throw new FormatException("gun-grips model " + model.Name + " names no preset.");
			}
			gunGrips._models[model.Name] = new GunGripEntry(text2, Point("muzzle"), Point("sight"), Adjust("right"), Adjust("left"))
			{
				ShellEject = Point("shellEject"),
				Flashlight = Point("flashlight")
			};
			GunHandAdjust Adjust(string side)
			{
				if (!v.TryGetProperty("adjust", out var value3) || !value3.TryGetProperty(side, out var value4))
				{
					return default(GunHandAdjust);
				}
				JsonElement value5;
				Vector3 offset = (value4.TryGetProperty("offset", out value5) ? GunHoldRules.Vector(value5) : Vector3.Zero);
				JsonElement value6;
				float num = (value4.TryGetProperty("angle", out value6) ? value6.GetSingle() : 0f);
				if (!float.IsFinite(num))
				{
					throw new FormatException("gun-grips model " + model.Name + " " + side + " angle must be finite.");
				}
				return new GunHandAdjust(offset, num);
			}
			Vector3? Point(string name)
			{
				if (!v.TryGetProperty(name, out var value7))
				{
					return null;
				}
				return GunHoldRules.Vector(value7);
			}
		}
		return gunGrips;
	}

	public static GunGrips Read(Assembly assembly, string resource)
	{
		using Stream stream = assembly.GetManifestResourceStream(resource) ?? throw new InvalidDataException(assembly.GetName().Name + " is built without " + resource + ".");
		using StreamReader streamReader = new StreamReader(stream);
		return Parse(streamReader.ReadToEnd());
	}

	public bool TryGet(string model, out GunGripEntry entry)
	{
		return _models.TryGetValue(model, out entry);
	}
}
