using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text.Json;
using ForgeCore;

namespace ForgeVisual;

public sealed class GunSights
{
	private readonly Dictionary<string, GunSightFit> _models = new Dictionary<string, GunSightFit>(StringComparer.Ordinal);

	private static IReadOnlyDictionary<string, SightKind>? _kinds;

	public static IReadOnlyDictionary<string, SightKind> Kinds => _kinds ?? (_kinds = ParseKinds(Text(typeof(GunSights).Assembly, "ForgeVisual.Data.sights.json")));

	public static IReadOnlyDictionary<string, SightKind> ParseKinds(string json)
	{
		using JsonDocument jsonDocument = JsonDocument.Parse(json);
		JsonElement rootElement = jsonDocument.RootElement;
		if (rootElement.GetProperty("format").GetString() != "forge-sights" || !FormatVersion.Matches(rootElement))
		{
			throw new FormatException("Not a forge-sights file of schema 1.");
		}
		Dictionary<string, SightKind> dictionary = new Dictionary<string, SightKind>(StringComparer.Ordinal);
		foreach (JsonProperty item in rootElement.GetProperty("sights").EnumerateObject())
		{
			float single = item.Value.GetProperty("magnification").GetSingle();
			if (!(single >= 1f) || !float.IsFinite(single))
			{
				throw new FormatException("sight " + item.Name + " magnifies under 1.");
			}
			dictionary[item.Name] = new SightKind(item.Name, GunHoldRules.Vector(item.Value.GetProperty("look")), single);
		}
		return dictionary;
	}

	public static GunSights Parse(string json, IReadOnlyDictionary<string, SightKind> kinds)
	{
		using JsonDocument jsonDocument = JsonDocument.Parse(json);
		JsonElement rootElement = jsonDocument.RootElement;
		if (rootElement.GetProperty("format").GetString() != "forge-gun-sights" || !FormatVersion.Matches(rootElement))
		{
			throw new FormatException("Not a forge-gun-sights file of schema 1.");
		}
		GunSights gunSights = new GunSights();
		foreach (JsonProperty item in rootElement.GetProperty("models").EnumerateObject())
		{
			string text = item.Value.GetProperty("sight").GetString() ?? "";
			if (!kinds.ContainsKey(text))
			{
				throw new FormatException("gun-sights model " + item.Name + " names the sight " + text + ", which ForgeVisual does not ship.");
			}
			List<string> list = new List<string>();
			if (item.Value.TryGetProperty("replace", out var value))
			{
				foreach (JsonElement item2 in value.EnumerateArray())
				{
					list.Add(item2.GetString() ?? throw new FormatException("gun-sights model " + item.Name + " replaces a part with no name."));
				}
			}
			gunSights._models[item.Name] = new GunSightFit(text, GunHoldRules.Vector(item.Value.GetProperty("at")), list);
		}
		return gunSights;
	}

	public static GunSights Read(Assembly assembly, string resource)
	{
		return Parse(Text(assembly, resource), Kinds);
	}

	internal static string Text(Assembly assembly, string resource)
	{
		using Stream stream = assembly.GetManifestResourceStream(resource) ?? throw new InvalidDataException(assembly.GetName().Name + " is built without " + resource + ".");
		using StreamReader streamReader = new StreamReader(stream);
		return streamReader.ReadToEnd();
	}

	public bool TryGet(string model, out GunSightFit fit)
	{
		return _models.TryGetValue(model, out fit);
	}
}
