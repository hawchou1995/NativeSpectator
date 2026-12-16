using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using ForgeCore;

namespace ForgeAudio;

internal static class CueCatalog
{
	internal const string SettingsFile = "cues.forge";

	internal const int MaxSettingsBytes = 1048576;

	private static readonly string[] OtherAudio = new string[9] { ".wav", ".mp3", ".flac", ".m4a", ".aac", ".opus", ".wma", ".aif", ".aiff" };

	private static readonly string[] CueFields = CueSchema.Names(CueSchema.Cue.All);

	private static readonly string[] LayerFields = CueSchema.Names(CueSchema.Layer.All);

	private static readonly string[] SpaceFields = CueSchema.Names(CueSchema.Space.All);

	private static readonly string[] BusFields = CueSchema.Names(CueSchema.Bus.All);

	internal static string CueName(string relativeFile)
	{
		string text = PosixPath.ToPosix(relativeFile);
		return text.Substring(0, text.Length - Path.GetExtension(text).Length);
	}

	internal static bool IsOgg(string file)
	{
		return string.Equals(Path.GetExtension(file), ".ogg", StringComparison.OrdinalIgnoreCase);
	}

	internal static Catalog Build(IEnumerable<string> files, string? settings)
	{
		Catalog catalog = new Catalog();
		Dictionary<string, string> dictionary = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
		List<string> list = new List<string>();
		foreach (string file in files)
		{
			string text = PosixPath.ToPosix(file);
			if (IsOgg(text))
			{
				dictionary[text] = text;
			}
			else if (Array.IndexOf(OtherAudio, Path.GetExtension(text).ToLowerInvariant()) >= 0)
			{
				list.Add(text);
			}
		}
		List<(string, JsonElement)> list2 = new List<(string, JsonElement)>();
		JsonDocument jsonDocument = null;
		try
		{
			if (settings == null)
			{
				throw new FormatException("the folder has no cues.forge: every cue plays on a bus and every bus names its category (" + AudioCategories.Known + "), so the cues must be listed there.");
			}
			if (settings.Length > 1048576)
			{
				throw new FormatException("cues.forge exceeds 1 MiB.");
			}
			jsonDocument = JsonDocument.Parse(settings, new JsonDocumentOptions
			{
				MaxDepth = 12,
				CommentHandling = JsonCommentHandling.Skip,
				AllowTrailingCommas = true
			});
			if (jsonDocument.RootElement.ValueKind != JsonValueKind.Object)
			{
				throw new FormatException("cues.forge must be an object with \"buses\" and \"cues\".");
			}
			foreach (JsonProperty item in jsonDocument.RootElement.EnumerateObject())
			{
				string name = item.Name;
				if ((!(name == "buses") && !(name == "cues")) || 1 == 0)
				{
					throw new FormatException("cues.forge has unknown section '" + item.Name + "' (known: buses, cues).");
				}
				if (item.Value.ValueKind != JsonValueKind.Object)
				{
					throw new FormatException("cues.forge section '" + item.Name + "' must be an object.");
				}
				HashSet<string> hashSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
				foreach (JsonProperty item2 in item.Value.EnumerateObject())
				{
					if (string.IsNullOrWhiteSpace(item2.Name))
					{
						throw new FormatException("cues.forge has an empty " + item.Name + " name.");
					}
					if (!hashSet.Add(item2.Name))
					{
						throw new FormatException("cues.forge names '" + item2.Name + "' twice in " + item.Name + ".");
					}
					if (item.Name == "buses")
					{
						catalog.Buses[item2.Name] = ParseBus(item2.Name, item2.Value);
					}
					else
					{
						list2.Add((item2.Name, item2.Value));
					}
				}
			}
			HashSet<string> hashSet2 = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
			foreach (var (text2, value) in list2)
			{
				try
				{
					CueDefinition cueDefinition = ParseCue(text2, value, dictionary, catalog.Buses);
					foreach (string clip in cueDefinition.Clips)
					{
						if (!string.Equals(CueName(clip), text2, StringComparison.OrdinalIgnoreCase))
						{
							hashSet2.Add(clip);
						}
					}
					catalog.Cues[text2] = cueDefinition;
					catalog.Failures.Remove(text2);
				}
				catch (Exception ex) when (((ex is FormatException || ex is InvalidOperationException || ex is KeyNotFoundException) ? 1 : 0) != 0)
				{
					catalog.Failures[text2] = new AudioFailure(AudioError.InvalidSettings, "cues.forge cue '" + text2 + "': " + ex.Message);
				}
			}
			foreach (string key2 in dictionary.Keys)
			{
				string text3 = CueName(key2);
				if (!hashSet2.Contains(key2) && !catalog.Cues.ContainsKey(text3) && !catalog.Failures.ContainsKey(text3))
				{
					catalog.Failures[text3] = new AudioFailure(AudioError.InvalidSettings, key2 + " is not a cue in cues.forge and no cue's layer uses it; name it there with its bus (\"" + text3 + "\": {\"bus\": \"...\"}).");
				}
			}
			foreach (string item3 in list)
			{
				string key = CueName(item3);
				if (!catalog.Cues.ContainsKey(key) && !catalog.Failures.ContainsKey(key))
				{
					catalog.Failures[key] = new AudioFailure(AudioError.UnsupportedCodec, item3 + " is not Ogg Vorbis. Convert the folder: python convert_audio.py convert <source folder> <audio folder>");
				}
			}
		}
		catch (Exception ex2) when (((ex2 is JsonException || ex2 is FormatException) ? 1 : 0) != 0)
		{
			catalog.Cues.Clear();
			catalog.Error = new AudioFailure(AudioError.InvalidSettings, "cues.forge: " + ex2.Message);
		}
		finally
		{
			jsonDocument?.Dispose();
		}
		return catalog;
	}

	private static void CheckFields(JsonElement value, string[] known, string what)
	{
		if (value.ValueKind != JsonValueKind.Object)
		{
			throw new FormatException(what + " must be an object.");
		}
		HashSet<string> hashSet = new HashSet<string>(StringComparer.Ordinal);
		foreach (JsonProperty item in value.EnumerateObject())
		{
			if (Array.IndexOf(known, item.Name) < 0)
			{
				throw new FormatException("unknown " + what + " setting '" + item.Name + "' (known: " + string.Join(", ", known) + ").");
			}
			if (!hashSet.Add(item.Name))
			{
				throw new FormatException(what + " setting '" + item.Name + "' appears twice.");
			}
		}
	}

	private static BusDefinition ParseBus(string name, JsonElement value)
	{
		try
		{
			CheckFields(value, BusFields, "bus");
			BusDefinition busDefinition = new BusDefinition
			{
				Name = name,
				Category = CategoryOf(value, CueSchema.Bus.Category.Name, "category"),
				Gain = GainOf(value, CueSchema.Bus.Gain, CueSchema.Bus.GainDb, 1f),
				Seats = Integer(value, CueSchema.Bus.Seats, 0)
			};
			if (value.TryGetProperty(CueSchema.Bus.Duck.Name, out var value2))
			{
				CheckFields(value2, new string[2] { "categories", "db" }, "duck");
				Field duckCategories = CueSchema.Bus.DuckCategories;
				if (!value2.TryGetProperty("categories", out var value3) || value3.ValueKind != JsonValueKind.Array || value3.GetArrayLength() < duckCategories.MinI || value3.GetArrayLength() > duckCategories.MaxI)
				{
					throw new FormatException("duck.categories must list " + duckCategories.MinI + " to " + duckCategories.MaxI + " categories (" + AudioCategories.Known + ").");
				}
				busDefinition.Duck = (from t in value3.EnumerateArray()
					select CategoryOf(t, "duck.categories")).Distinct().ToArray();
				AudioCategory[] duck = busDefinition.Duck;
				foreach (AudioCategory category in duck)
				{
					busDefinition.DuckMask |= AudioCategories.Bit(category);
				}
				busDefinition.DuckDb = Number(value2, CueSchema.Bus.DuckDb, busDefinition.DuckDb);
			}
			return busDefinition;
		}
		catch (FormatException ex)
		{
			throw new FormatException("bus '" + name + "': " + ex.Message);
		}
	}

	private static CueDefinition ParseCue(string name, JsonElement value, Dictionary<string, string> oggs, Dictionary<string, BusDefinition> buses)
	{
		Dictionary<string, string> oggs2 = oggs;
		string name2 = name;
		CheckFields(value, CueFields, "cue");
		CueDefinition cueDefinition = new CueDefinition
		{
			Name = name2
		};
		if (value.TryGetProperty("layers", out var value2))
		{
			Field layers = CueSchema.Cue.Layers;
			if (value2.ValueKind != JsonValueKind.Array || value2.GetArrayLength() < layers.MinI || value2.GetArrayLength() > layers.MaxI)
			{
				throw new FormatException("layers must list " + layers.MinI + " to " + layers.MaxI + " layers.");
			}
			cueDefinition.Layers = (from layer in value2.EnumerateArray()
				select ParseLayer(layer, oggs2)).ToArray();
		}
		else
		{
			string text = oggs2.Keys.FirstOrDefault((string file) => string.Equals(CueName(file), name2, StringComparison.OrdinalIgnoreCase)) ?? throw new FormatException("there is no file " + name2 + ".ogg and no layers list.");
			cueDefinition.Layers = new LayerDefinition[1]
			{
				new LayerDefinition
				{
					Clips = new string[1] { text }
				}
			};
		}
		(cueDefinition.GainMin, cueDefinition.Gain) = GainRange(value);
		if (value.TryGetProperty("pitch", out var value3))
		{
			(cueDefinition.PitchMin, cueDefinition.PitchMax) = PitchRange(value3);
		}
		cueDefinition.Loop = Flag(value, CueSchema.Cue.Loop.Key, cueDefinition.Loop);
		cueDefinition.Priority = Integer(value, CueSchema.Cue.Priority, cueDefinition.Priority);
		cueDefinition.MaxVoices = Integer(value, CueSchema.Cue.MaxVoices, cueDefinition.MaxVoices);
		cueDefinition.MaxPerEmitter = Integer(value, CueSchema.Cue.MaxPerEmitter, cueDefinition.MaxVoices, cueDefinition.MaxVoices);
		cueDefinition.MinInterval = Number(value, CueSchema.Cue.MinInterval, cueDefinition.MinInterval);
		cueDefinition.Environment = Flag(value, CueSchema.Cue.Environment.Key, cueDefinition.Environment);
		cueDefinition.MaxSeconds = Number(value, CueSchema.Cue.MaxSeconds, 0f);
		if (!value.TryGetProperty(CueSchema.Cue.BusName.Key, out var value4))
		{
			throw new FormatException("a cue needs a bus (the bus names its category: " + AudioCategories.Known + ").");
		}
		string text2 = ((value4.ValueKind == JsonValueKind.String) ? value4.GetString().Trim() : "");
		if (!buses.ContainsKey(text2))
		{
			throw new FormatException("bus '" + text2 + "' is not defined in \"buses\".");
		}
		cueDefinition.Bus = buses[text2].Name;
		if (value.TryGetProperty("place", out var value5))
		{
			if (value5.ValueKind == JsonValueKind.String)
			{
				cueDefinition.SelfPlace = (cueDefinition.OtherPlace = PlaceOf(value5));
			}
			else
			{
				CheckFields(value5, new string[2] { "self", "other" }, "place");
				if (value5.TryGetProperty("self", out var value6))
				{
					cueDefinition.SelfPlace = PlaceOf(value6);
				}
				if (value5.TryGetProperty("other", out var value7))
				{
					cueDefinition.OtherPlace = PlaceOf(value7);
				}
			}
		}
		if (value.TryGetProperty("space", out var value8))
		{
			cueDefinition.Space = ParseSpace(value8);
		}
		if (cueDefinition.Loop)
		{
			if (cueDefinition.Layers.Length != 1 || cueDefinition.Layers[0].OffsetMs != 0f || cueDefinition.Layers[0].RangeStart != 0f || cueDefinition.Layers[0].RangeEnd >= 0f || cueDefinition.Layers[0].FadeInMs != 0f || cueDefinition.Layers[0].FadeOutMs != 0f || cueDefinition.Layers[0].PitchMin != 1f || cueDefinition.Layers[0].PitchMax != 1f || cueDefinition.Layers[0].DistanceMin != 0f || !float.IsPositiveInfinity(cueDefinition.Layers[0].DistanceMax) || cueDefinition.Layers[0].LowpassHz != 0f)
			{
				throw new FormatException("a loop has exactly one layer with only clips and gain; its sample-exact loop point cannot be shaped.");
			}
			if (cueDefinition.MaxSeconds != 0f)
			{
				throw new FormatException("a loop has no maxSeconds.");
			}
		}
		return cueDefinition;
	}

	private static LayerDefinition ParseLayer(JsonElement value, Dictionary<string, string> oggs)
	{
		CheckFields(value, LayerFields, "layer");
		LayerDefinition layerDefinition = new LayerDefinition();
		Field clips = CueSchema.Layer.Clips;
		if (!value.TryGetProperty(clips.Key, out var value2) || value2.ValueKind != JsonValueKind.Array || value2.GetArrayLength() < clips.MinI || value2.GetArrayLength() > clips.MaxI)
		{
			throw new FormatException("a layer's clips must list " + clips.MinI + " to " + clips.MaxI + " .ogg files.");
		}
		List<string> list = new List<string>();
		foreach (JsonElement item in value2.EnumerateArray())
		{
			string text = ((item.ValueKind == JsonValueKind.String) ? item.GetString() : null);
			if (text == null)
			{
				throw new FormatException("clips entries must be file names.");
			}
			string text2 = PosixPath.ToPosix(text);
			if (!IsOgg(text2) || !PosixPath.IsRelativeFile(text2))
			{
				throw new FormatException("clip '" + text2 + "' must be a .ogg file inside the audio folder.");
			}
			if (!oggs.TryGetValue(text2, out string value3))
			{
				throw new FormatException("clip file '" + text2 + "' was not found.");
			}
			if (list.Contains<string>(value3, StringComparer.OrdinalIgnoreCase))
			{
				throw new FormatException("clip '" + text2 + "' is listed twice.");
			}
			list.Add(value3);
		}
		layerDefinition.Clips = list.ToArray();
		layerDefinition.OffsetMs = Number(value, CueSchema.Layer.OffsetMs, 0f);
		layerDefinition.Gain = GainOf(value, CueSchema.Layer.Gain, CueSchema.Layer.GainDb, 1f);
		if (value.TryGetProperty(CueSchema.Layer.Range.Key, out var value4))
		{
			Field range = CueSchema.Layer.Range;
			if (value4.ValueKind != JsonValueKind.Array || value4.GetArrayLength() != 2 || value4[0].ValueKind != JsonValueKind.Number || value4[1].ValueKind != JsonValueKind.Number)
			{
				throw new FormatException("range must be [startSeconds, endSeconds].");
			}
			layerDefinition.RangeStart = Range(value4[0].GetSingle(), range.MinF, range.MaxF, "range start");
			layerDefinition.RangeEnd = Range(value4[1].GetSingle(), layerDefinition.RangeStart + 0.001f, range.MaxF, "range end");
		}
		layerDefinition.FadeInMs = Number(value, CueSchema.Layer.FadeInMs, 0f);
		layerDefinition.FadeOutMs = Number(value, CueSchema.Layer.FadeOutMs, 0f);
		if (value.TryGetProperty(CueSchema.Layer.Pitch.Key, out var value5))
		{
			(layerDefinition.PitchMin, layerDefinition.PitchMax) = PitchRange(value5);
		}
		if (value.TryGetProperty(CueSchema.Layer.Distance.Key, out var value6))
		{
			CheckFields(value6, new string[2] { "min", "max" }, "distance");
			layerDefinition.DistanceMin = Number(value6, CueSchema.Layer.DistanceMin, 0f);
			layerDefinition.DistanceMax = Number(value6, "max", layerDefinition.DistanceMin + 0.01f, CueSchema.Layer.DistanceMax.MaxF, float.PositiveInfinity);
		}
		layerDefinition.LowpassHz = Number(value, CueSchema.Layer.LowpassHz, 0f);
		return layerDefinition;
	}

	private static SpaceDefinition ParseSpace(JsonElement value)
	{
		CheckFields(value, SpaceFields, "space");
		SpaceDefinition spaceDefinition = new SpaceDefinition
		{
			Near = Number(value, CueSchema.Space.Near, 2f),
			Far = Number(value, CueSchema.Space.Far, 30f),
			Blend = Number(value, CueSchema.Space.Blend, 1f),
			Spread = Number(value, CueSchema.Space.Spread, 0f),
			Doppler = Number(value, CueSchema.Space.Doppler, 0f),
			Cull = Flag(value, CueSchema.Space.Cull.Key, fallback: true)
		};
		if (spaceDefinition.Far <= spaceDefinition.Near)
		{
			throw new FormatException("far must be greater than near.");
		}
		if (value.TryGetProperty(CueSchema.Space.Curve.Key, out var value2))
		{
			if (value2.ValueKind != JsonValueKind.String)
			{
				if (value2.ValueKind == JsonValueKind.Array)
				{
					int arrayLength = value2.GetArrayLength();
					if (arrayLength >= 2 && arrayLength <= 32)
					{
						List<float> list = new List<float>();
						List<float> list2 = new List<float>();
						foreach (JsonElement item in value2.EnumerateArray())
						{
							if (item.ValueKind != JsonValueKind.Array || item.GetArrayLength() != 2 || item[0].ValueKind != JsonValueKind.Number || item[1].ValueKind != JsonValueKind.Number)
							{
								throw new FormatException("curve points must be [metres, gain] pairs.");
							}
							float num = Range(item[0].GetSingle(), 0f, 10000f, "curve metres");
							if (list.Count > 0)
							{
								if (num <= list[list.Count - 1])
								{
									throw new FormatException("curve metres must increase.");
								}
							}
							list.Add(num);
							list2.Add(Range(item[1].GetSingle(), 0f, 4f, "curve gain"));
						}
						spaceDefinition.Curve = new DistanceCurve
						{
							Shape = DistanceCurve.Kind.Points,
							Distances = list.ToArray(),
							Gains = list2.ToArray()
						};
						goto IL_0298;
					}
				}
				throw new FormatException("curve must be \"linear\", \"log\" or 2 to 32 [metres, gain] points.");
			}
			DistanceCurve curve = spaceDefinition.Curve;
			string @string = value2.GetString();
			DistanceCurve.Kind shape;
			if (!(@string == "linear"))
			{
				if (!(@string == "log"))
				{
					throw new FormatException("curve must be \"linear\", \"log\" or a list of [metres, gain] points.");
				}
				shape = DistanceCurve.Kind.Log;
			}
			else
			{
				shape = DistanceCurve.Kind.Linear;
			}
			curve.Shape = shape;
		}
		goto IL_0298;
		IL_0298:
		return spaceDefinition;
	}

	private static (float, float) PitchRange(JsonElement pitch)
	{
		float minF = CueSchema.Cue.Pitch.MinF;
		float maxF = CueSchema.Cue.Pitch.MaxF;
		float min = minF;
		if (pitch.ValueKind == JsonValueKind.Number)
		{
			float num = Range(pitch.GetSingle(), min, maxF, "pitch");
			return (num, num);
		}
		if (pitch.ValueKind == JsonValueKind.Array && pitch.GetArrayLength() == 2)
		{
			float num2 = Range(pitch[0].GetSingle(), min, maxF, "pitch");
			return (num2, Range(pitch[1].GetSingle(), num2, maxF, "pitch"));
		}
		throw new FormatException("pitch must be a number or [min, max].");
	}

	private static AudioCategory CategoryOf(JsonElement owner, string key, string what)
	{
		if (!owner.TryGetProperty(key, out var value))
		{
			throw new FormatException("needs a " + what + " (" + AudioCategories.Known + ").");
		}
		return CategoryOf(value, what);
	}

	private static AudioCategory CategoryOf(JsonElement value, string what)
	{
		if (value.ValueKind != JsonValueKind.String || !AudioCategories.TryParse(value.GetString(), out var category))
		{
			throw new FormatException(what + " must be one of " + AudioCategories.Known + ".");
		}
		return category;
	}

	private static Place PlaceOf(JsonElement e)
	{
		if (e.ValueKind == JsonValueKind.String)
		{
			return e.GetString() switch
			{
				"auto" => Place.Auto,
				"2d" => Place.TwoD,
				"world" => Place.World,
				"follow" => Place.Follow,
				_ => throw new FormatException("place must be \"2d\", \"world\", \"follow\" or \"auto\"."),
			};
		}
		throw new FormatException("place must be \"2d\", \"world\", \"follow\" or \"auto\".");
	}

	private static float GainOf(JsonElement e, Field linear, Field decibels, float fallback)
	{
		JsonElement value;
		bool num = e.TryGetProperty(linear.Key, out value);
		bool flag = e.TryGetProperty(decibels.Key, out value);
		if (num && flag)
		{
			throw new FormatException(linear.Key + " and " + decibels.Key + " cannot both be set.");
		}
		if (!flag)
		{
			return Number(e, linear, fallback);
		}
		return MathF.Pow(10f, Number(e, decibels, 0f) / 20f);
	}

	private static (float Min, float Max) GainRange(JsonElement e)
	{
		JsonElement value;
		bool num = e.TryGetProperty("gain", out value);
		JsonElement value2;
		bool hasDb = e.TryGetProperty("gainDb", out value2);
		if (num && hasDb)
		{
			throw new FormatException("gain and gainDb cannot both be set.");
		}
		if (!num && !hasDb)
		{
			return (Min: 1f, Max: 1f);
		}
		Field obj = (hasDb ? CueSchema.Cue.GainDb : CueSchema.Cue.Gain);
		JsonElement jsonElement = (hasDb ? value2 : value);
		string key = obj.Key;
		float minF = obj.MinF;
		float maxF = obj.MaxF;
		float min = minF;
		string text = key;
		JsonElement jsonElement2 = jsonElement;
		if (jsonElement2.ValueKind == JsonValueKind.Number)
		{
			float num2 = From(Range(jsonElement2.GetSingle(), min, maxF, text));
			return (Min: num2, Max: num2);
		}
		if (jsonElement2.ValueKind == JsonValueKind.Array && jsonElement2.GetArrayLength() == 2 && jsonElement2[0].ValueKind == JsonValueKind.Number && jsonElement2[1].ValueKind == JsonValueKind.Number)
		{
			float num3 = Range(jsonElement2[0].GetSingle(), min, maxF, text);
			return (Min: From(num3), Max: From(Range(jsonElement2[1].GetSingle(), num3, maxF, text)));
		}
		throw new FormatException(text + " must be a number or [min, max].");
		float From(float v)
		{
			if (!hasDb)
			{
				return v;
			}
			return MathF.Pow(10f, v / 20f);
		}
	}

	private static bool Flag(JsonElement e, string key, bool fallback)
	{
		if (!e.TryGetProperty(key, out var value))
		{
			return fallback;
		}
		return value.ValueKind switch
		{
			JsonValueKind.True => true,
			JsonValueKind.False => false,
			_ => throw new FormatException(key + " must be true or false."),
		};
	}

	private static int Integer(JsonElement e, Field field, int fallback)
	{
		return Integer(e, field.Key, field.MinI, field.MaxI, fallback);
	}

	private static int Integer(JsonElement e, Field field, int max, int fallback)
	{
		return Integer(e, field.Key, field.MinI, max, fallback);
	}

	private static float Number(JsonElement e, Field field, float fallback)
	{
		return Number(e, field.Key, field.MinF, field.MaxF, fallback);
	}

	private static int Integer(JsonElement e, string key, int min, int max, int fallback)
	{
		if (!e.TryGetProperty(key, out var value))
		{
			return fallback;
		}
		if (value.ValueKind != JsonValueKind.Number || !value.TryGetInt32(out var value2) || value2 < min || value2 > max)
		{
			throw new FormatException(key + " must be a whole number from " + min + " to " + max + ".");
		}
		return value2;
	}

	private static float Number(JsonElement e, string key, float min, float max, float fallback)
	{
		if (!e.TryGetProperty(key, out var value))
		{
			return fallback;
		}
		if (value.ValueKind != JsonValueKind.Number)
		{
			throw new FormatException(key + " must be a number.");
		}
		return Range(value.GetSingle(), min, max, key);
	}

	private static float Range(float n, float min, float max, string key)
	{
		if (!float.IsFinite(n) || !(n >= min) || !(n <= max))
		{
			throw new FormatException(key + " must be from " + min + " to " + max + ".");
		}
		return n;
	}
}
