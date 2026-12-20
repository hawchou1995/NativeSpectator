using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text.Json;
using ForgeCore;
using UnityEngine;

namespace ForgeVisual;

public sealed class FxSlots
{
	private readonly Dictionary<string, FxHandle> _slots;

	private readonly HashSet<string> _none;

	private readonly string _modId;

	private readonly HashSet<string> _reported = new HashSet<string>(StringComparer.Ordinal);

	public static readonly FxSlots Empty = new FxSlots(new Dictionary<string, FxHandle>(), new HashSet<string>(), "");

	public IReadOnlyCollection<string> Names => _slots.Keys;

	private FxSlots(Dictionary<string, FxHandle> slots, HashSet<string> none, string modId)
	{
		_slots = slots;
		_none = none;
		_modId = modId;
	}

	public FxHandle Find(string slot)
	{
		if (slot == null)
		{
			return FxHandle.Nothing;
		}
		if (_slots.TryGetValue(slot, out FxHandle value))
		{
			return value;
		}
		if (_none.Contains(slot))
		{
			return FxHandle.Nothing;
		}
		if (_reported.Add(slot))
		{
			Log.For((_modId.Length == 0) ? "HawChow.NativeSpectator.Core" : _modId).Error("visual-slot-missing", "effect slot " + slot + " is not in the loaded slot table: the moment draws nothing.");
		}
		return FxHandle.Nothing;
	}

	public bool IsNone(string slot)
	{
		if (slot != null)
		{
			return _none.Contains(slot);
		}
		return false;
	}

	public ModelHandle? Model(string slot)
	{
		if (slot == null || !_slots.TryGetValue(slot, out FxHandle value))
		{
			return null;
		}
		return value.Prefab?.Model;
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	public static FxSlots Load(string modId, string pack, string bundlePath, string slotsPath)
	{
		ModLog modLog = Log.For(modId);
		string path = Path.GetDirectoryName(Assembly.GetCallingAssembly().Location) ?? "";
		string text = (Path.IsPathRooted(bundlePath) ? bundlePath : Path.Combine(path, bundlePath));
		string text2 = (Path.IsPathRooted(slotsPath) ? slotsPath : Path.Combine(path, slotsPath));
		if (!File.Exists(text) || !File.Exists(text2))
		{
			modLog.ErrorOnce("visual-slots-not-installed", "effect slots of " + modId + " are not installed (" + text + ", " + text2 + "): its library effects draw nothing (effect media stays out of Git and has to be put there).");
			return Empty;
		}
		Dictionary<string, FxHandle> slots;
		HashSet<string> none;
		try
		{
			using JsonDocument jsonDocument = JsonDocument.Parse(File.ReadAllText(text2));
			BundleHandle bundleHandle = Bundles.Register(modId, pack, text);
			if (bundleHandle == null)
			{
				return Empty;
			}
			(slots, none) = Read(bundleHandle, jsonDocument.RootElement, modLog);
		}
		catch (Exception ex) when (((ex is JsonException || ex is StrictJsonException || ex is IOException) ? 1 : 0) != 0)
		{
			modLog.ErrorOnce("visual-slots-refused", "ForgeVisual effect slots " + text2 + " were refused: " + ex.Message);
			return Empty;
		}
		return new FxSlots(slots, none, modId);
	}

	private static string[] Strings(JsonElement array)
	{
		string[] array2 = new string[array.GetArrayLength()];
		int num = 0;
		foreach (JsonElement item in array.EnumerateArray())
		{
			array2[num++] = item.GetString();
		}
		return array2;
	}

	private static (PointLightSpec, float) Light(JsonElement light, string prefix, bool held)
	{
		StrictJson.OnlyKnown(light, prefix, new string[6] { "Colour", "Range", "Peak", "Life", "Delay", "Flicker" });
		if (!light.TryGetProperty("Colour", out var value) || value.ValueKind != JsonValueKind.Array || value.GetArrayLength() != 3)
		{
			throw new StrictJsonException(prefix + "Colour", "is required and must be [r, g, b].");
		}
		float[] array = new float[3];
		int num = 0;
		foreach (JsonElement item in value.EnumerateArray())
		{
			if (item.ValueKind != JsonValueKind.Number || item.GetDouble() < 0.0 || item.GetDouble() > 8.0)
			{
				throw new StrictJsonException(prefix + "Colour", "channels are numbers from 0 to 8.");
			}
			array[num++] = (float)item.GetDouble();
		}
		float num2 = (float)StrictJson.Number(light, prefix, "Life", 0.0, 0.0, 10.0);
		if (!held && num2 <= 0f)
		{
			throw new StrictJsonException(prefix + "Life", "is required above 0 for the light of a slot played once.");
		}
		return (new PointLightSpec(new Color(array[0], array[1], array[2]), (float)StrictJson.Number(light, prefix, "Range", null, 0.1, 50.0), (float)StrictJson.Number(light, prefix, "Peak", null, 0.01, 100.0), num2, (float)StrictJson.Number(light, prefix, "Flicker", 0.1, 0.0, 1.0)), (float)StrictJson.Number(light, prefix, "Delay", 0.0, 0.0, 10.0));
	}

	private static Bounds Body(JsonElement box, string path)
	{
		if (box.ValueKind != JsonValueKind.Array || box.GetArrayLength() != 6)
		{
			throw new StrictJsonException(path, "must be [min x, y, z, max x, y, z].");
		}
		float[] array = new float[6];
		int num = 0;
		foreach (JsonElement item in box.EnumerateArray())
		{
			if (item.ValueKind != JsonValueKind.Number || Math.Abs(item.GetDouble()) > 1000.0)
			{
				throw new StrictJsonException(path, "holds numbers from -1000 to 1000.");
			}
			array[num++] = (float)item.GetDouble();
		}
		if (array[0] > array[3] || array[1] > array[4] || array[2] > array[5])
		{
			throw new StrictJsonException(path, "has a minimum above its maximum.");
		}
		Vector3 vector = new Vector3(array[0], array[1], array[2]);
		Vector3 vector2 = new Vector3(array[3], array[4], array[5]);
		return new Bounds((vector + vector2) * 0.5f, vector2 - vector);
	}

	private static Vector3 Centre(JsonElement point, string path)
	{
		if (point.ValueKind != JsonValueKind.Array || point.GetArrayLength() != 3)
		{
			throw new StrictJsonException(path, "must be [x, y, z].");
		}
		float[] array = new float[3];
		int num = 0;
		foreach (JsonElement item in point.EnumerateArray())
		{
			if (item.ValueKind != JsonValueKind.Number || Math.Abs(item.GetDouble()) > 1000.0)
			{
				throw new StrictJsonException(path, "holds numbers from -1000 to 1000.");
			}
			array[num++] = (float)item.GetDouble();
		}
		return new Vector3(array[0], array[1], array[2]);
	}

	internal static (Dictionary<string, FxHandle> Slots, HashSet<string> None) Read(BundleHandle bundle, JsonElement root, ModLog log)
	{
		StrictJson.OnlyKnown(root, "", new string[1] { "Slots" });
		JsonElement jsonElement = StrictJson.Object(root, "", "Slots");
		Dictionary<string, FxHandle> dictionary = new Dictionary<string, FxHandle>(StringComparer.Ordinal);
		Dictionary<string, FxHandle> dictionary2 = new Dictionary<string, FxHandle>(StringComparer.Ordinal);
		HashSet<string> hashSet = new HashSet<string>(StringComparer.Ordinal);
		HashSet<string> hashSet2 = new HashSet<string>(StringComparer.Ordinal);
		foreach (JsonProperty item3 in jsonElement.EnumerateObject())
		{
			string text = "Slots." + item3.Name + ".";
			StrictJson.OnlyKnown(item3.Value, text, new string[20]
			{
				"Item", "Size", "Line", "Hold", "Scale", "Seconds", "AxisUp", "Spacing", "Copies", "LaserHead",
				"LaserBodies", "LaserTile", "EndFade", "Linger", "Light", "Centre", "Body", "AlwaysDraw", "CullDistance", "None"
			});
			if (StrictJson.Bool(item3.Value, text, "None", false))
			{
				hashSet.Add(item3.Name);
				continue;
			}
			if (!item3.Value.TryGetProperty("Item", out var value))
			{
				value = item3.Value;
				if (value.TryGetProperty("Light", out var value2))
				{
					(PointLightSpec, float) tuple = Light(value2, text + "Light.", held: false);
					PointLightSpec item = tuple.Item1;
					float item2 = tuple.Item2;
					FxHandle fxHandle = new FxHandle(VisualNames.Join(bundle.Pack, item3.Name), item, item2);
					dictionary2[item3.Name] = fxHandle;
					Fx.RegisterLight(fxHandle, bundle.ModId);
					continue;
				}
			}
			value = item3.Value;
			if (!value.TryGetProperty("Item", out var value3) || value3.ValueKind != JsonValueKind.String)
			{
				throw new StrictJsonException(text + "Item", "is required and must be a prefab name.");
			}
			string @string = value3.GetString();
			JsonElement value4;
			FxOptions obj = new FxOptions
			{
				DefaultSize = (item3.Value.TryGetProperty("Size", out value) ? ((float)StrictJson.Number(item3.Value, text, "Size", null, 0.01, 1000.0)) : float.NaN),
				Line = StrictJson.Bool(item3.Value, text, "Line", false),
				HoldSeconds = (float)StrictJson.Number(item3.Value, text, "Hold", 0.0, 0.0, 3600.0),
				BaseScale = (float)StrictJson.Number(item3.Value, text, "Scale", 1.0, 0.0001, 100.0),
				Seconds = (float)StrictJson.Number(item3.Value, text, "Seconds", 0.0, 0.0, 3600.0),
				AxisUp = StrictJson.Bool(item3.Value, text, "AxisUp", false),
				Spacing = (float)StrictJson.Number(item3.Value, text, "Spacing", 0.0, 0.0, 100.0),
				Copies = (int)StrictJson.Number(item3.Value, text, "Copies", 16.0, 1.0, 256.0),
				LaserHead = (item3.Value.TryGetProperty("LaserHead", out value4) ? value4.GetString() : null)
			};
			value = item3.Value;
			obj.LaserBodies = (value.TryGetProperty("LaserBodies", out var value5) ? Strings(value5) : null);
			obj.LaserTile = (float)StrictJson.Number(item3.Value, text, "LaserTile", 0.0, 0.0, 100.0);
			obj.EndFade = (float)StrictJson.Number(item3.Value, text, "EndFade", 0.0, 0.0, 100.0);
			obj.Linger = (float)StrictJson.Number(item3.Value, text, "Linger", 8.0, 0.0, 100.0);
			obj.AlwaysDraw = (item3.Value.TryGetProperty("AlwaysDraw", out value) ? new bool?(StrictJson.Bool(item3.Value, text, "AlwaysDraw", false)) : null);
			obj.CullDistance = (float)StrictJson.Number(item3.Value, text, "CullDistance", 0.0, 0.0, 5000.0);
			FxOptions fxOptions = obj;
			if (item3.Value.TryGetProperty("Light", out var value6))
			{
				FxOptions fxOptions2 = fxOptions;
				(PointLightSpec, float) tuple2 = Light(value6, text + "Light.", fxOptions.HoldSeconds > 0f);
				PointLightSpec? light = tuple2.Item1;
				fxOptions.Light = light;
				fxOptions2.LightDelay = tuple2.Item2;
			}
			if (item3.Value.TryGetProperty("Centre", out var value7))
			{
				fxOptions.Centre = Centre(value7, text + "Centre");
			}
			if (item3.Value.TryGetProperty("Body", out var value8))
			{
				fxOptions.Body = Body(value8, text + "Body");
			}
			value = item3.Value;
			string rawText = value.GetRawText();
			if (!dictionary.TryGetValue(rawText, out var value9))
			{
				value9 = (dictionary[rawText] = Fx.Register(bundle, @string, hashSet2.Add(@string) ? @string : (@string + "." + dictionary.Count), fxOptions));
			}
			if (value9 == null)
			{
				log.ErrorOnce("visual-slot-effect-unregistered", "ForgeVisual slot " + item3.Name + " has no effect: prefab " + @string + " could not be registered.");
			}
			else
			{
				dictionary2[item3.Name] = value9;
			}
		}
		return (Slots: dictionary2, None: hashSet);
	}
}
