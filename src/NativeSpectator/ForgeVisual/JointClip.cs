using System;
using System.Collections.Generic;
using System.Numerics;
using System.Text.Json;

namespace ForgeVisual;

public sealed class JointClip
{
	private readonly Quaternion[] _local;

	private readonly Vector3[] _hip;

	private readonly Quaternion[] _world = new Quaternion[50];

	private static readonly Dictionary<string, JointClip> Named = new Dictionary<string, JointClip>(StringComparer.Ordinal);

	private const float SinkTolerance = 0.01f;

	private const float SeatTolerance = 0.1f;

	private const float RestTolerance = 1E-05f;

	public string Name { get; internal set; } = "";

	public float Rate { get; }

	public int Frames { get; }

	public int Joints { get; }

	public float Duration { get; }

	private JointClip(float rate, int joints, Quaternion[] local, Vector3[] hip)
	{
		Rate = rate;
		Joints = joints;
		_local = local;
		_hip = hip;
		Frames = hip.Length;
		Duration = (float)(Frames - 1) * rate;
	}

	public static JointClip? Find(string name)
	{
		if (!Named.TryGetValue(name, out JointClip value))
		{
			return null;
		}
		return value;
	}

	public static JointClip FromTurns(float rate, int joints, Quaternion[] turns, Vector3[] hips)
	{
		if (!(rate > 0f) || hips.Length < 2 || turns.Length != hips.Length * joints)
		{
			throw new ArgumentException("the sampled poses do not fill the clip");
		}
		Quaternion[] array = new Quaternion[turns.Length];
		Quaternion[] array2 = new Quaternion[joints];
		Vector3[] array3 = new Vector3[hips.Length];
		for (int i = 0; i < hips.Length; i++)
		{
			for (int j = 0; j < joints; j++)
			{
				array2[j] = Quaternion.Normalize(ClipRig.Mirror(turns[i * joints + j]) * ClipRig.RestWorld[j]);
				int num = ClipRig.Parent[j];
				array[i * joints + j] = ((num < 0) ? array2[j] : Quaternion.Normalize(Quaternion.Inverse(array2[num]) * array2[j]));
			}
			array3[i] = new Vector3(0f - hips[i].X, hips[i].Y + 1.04f, hips[i].Z);
		}
		return new JointClip(rate, joints, array, array3);
	}

	public static JointClip FromTurns(float rate, int joints, Quaternion[] turns, Vector3[] hips, string name)
	{
		return Register(FromTurns(rate, joints, turns, hips), name);
	}

	public static JointClip Read(byte[] file, string name)
	{
		return Register(Read(file), name);
	}

	private static JointClip Register(JointClip clip, string name)
	{
		if (string.IsNullOrEmpty(name))
		{
			throw new ArgumentException("A clip name is not empty.", "name");
		}
		clip.Name = name;
		Named[name] = clip;
		return clip;
	}

	public float SeatOnFloor()
	{
		Quaternion[] array = new Quaternion[20];
		Vector3[] array2 = new Vector3[20];
		float num = 1.04f - ClipRig.LegHeight;
		float[] array3 = new float[Frames];
		float num2 = float.MaxValue;
		for (int i = 0; i < Frames; i++)
		{
			array3[i] = float.MaxValue;
			for (int j = 0; j < 20; j++)
			{
				int num3 = ClipRig.Parent[j];
				Quaternion quaternion = _local[i * Joints + j];
				array[j] = ((num3 < 0) ? quaternion : Quaternion.Normalize(array[num3] * quaternion));
				array2[j] = ((num3 < 0) ? _hip[i] : (array2[num3] + Vector3.Transform(ClipRig.Offset[j], array[num3])));
				array3[i] = Math.Min(array3[i], array2[j].Y);
			}
			num2 = Math.Min(num2, array3[i]);
		}
		float num4 = 0f;
		if (num2 - num > 0.1f)
		{
			num4 = num2 - num;
			for (int k = 0; k < Frames; k++)
			{
				_hip[k].Y -= num4;
				array3[k] -= num4;
			}
		}
		float num5 = 0f;
		for (int l = 0; l < Frames; l++)
		{
			float num6 = num - array3[l];
			if (!(num6 <= 0.01f))
			{
				_hip[l].Y += num6;
				num5 = Math.Max(num5, num6);
			}
		}
		if (num4 == 0f)
		{
			return 0f - num5;
		}
		return num4;
	}

	public void Evaluate(float time, bool loop, Quaternion[] turns, out Vector3 hip)
	{
		if (turns.Length < 50)
		{
			throw new ArgumentException("turns holds fewer than " + 50 + " joints", "turns");
		}
		if (loop && Duration > 0f)
		{
			time %= Duration;
			if (time < 0f)
			{
				time += Duration;
			}
		}
		float num = Math.Clamp(time, 0f, Duration) / Rate;
		int num2 = Math.Min((int)num, Frames - 2);
		float amount = num - (float)num2;
		for (int i = 0; i < Joints; i++)
		{
			Quaternion quaternion = Quaternion.Slerp(_local[num2 * Joints + i], _local[(num2 + 1) * Joints + i], amount);
			int num3 = ClipRig.Parent[i];
			_world[i] = ((num3 < 0) ? quaternion : Quaternion.Normalize(_world[num3] * quaternion));
			turns[i] = ClipRig.Mirror(Quaternion.Normalize(_world[i] * ClipRig.RestWorldInverse[i]));
		}
		Vector3 vector = Vector3.Lerp(_hip[num2], _hip[num2 + 1], amount);
		hip = new Vector3(0f - vector.X, vector.Y - 1.04f, vector.Z);
	}

	public static JointClip Read(byte[] file)
	{
		ArgumentNullException.ThrowIfNull(file, "file");
		Need(file.Length >= 28 && U32(file, 0) == 1179937895 && U32(file, 4) == 2 && U32(file, 8) == (uint)file.Length, "not a glTF 2.0 binary");
		int num = (int)Math.Min(U32(file, 12), 2147483647u);
		Need(U32(file, 16) == 1313821514 && num % 4 == 0 && 28L + (long)num <= file.Length, "JSON chunk");
		int num2 = 28 + num;
		long num3 = U32(file, 20 + num);
		Need(U32(file, 24 + num) == 5130562 && num2 + num3 == file.Length, "BIN chunk");
		JsonDocument jsonDocument;
		try
		{
			jsonDocument = JsonDocument.Parse(file.AsMemory(20, num));
		}
		catch (JsonException)
		{
			throw Fault("JSON chunk");
		}
		using (jsonDocument)
		{
			return Read(jsonDocument.RootElement, file, num2, (int)num3);
		}
	}

	private static JointClip Read(JsonElement root, byte[] file, int binStart, int binLength)
	{
		byte[] file2 = file;
		Only(root, "root", "asset", "scene", "scenes", "nodes", "animations", "accessors", "bufferViews", "buffers");
		JsonElement value = Only(Field(root, "asset"), "asset", "version", "generator");
		Need(Field(value, "version").ValueKind == JsonValueKind.String && Field(value, "version").GetString() == "2.0", "asset version");
		JsonElement jsonElement = Items(Field(root, "buffers"), "buffers");
		Need(jsonElement.GetArrayLength() == 1 && Int(Field(Only(jsonElement[0], "buffer", "byteLength"), "byteLength"), "buffer") == binLength, "buffer length");
		JsonElement jsonElement2 = Items(Field(root, "bufferViews"), "bufferViews");
		(int Start, int Length)[] views = new(int, int)[jsonElement2.GetArrayLength()];
		for (int i = 0; i < views.Length; i++)
		{
			JsonElement jsonElement3 = Only(jsonElement2[i], "bufferView", "buffer", "byteOffset", "byteLength");
			int num = Optional(jsonElement3, "byteOffset", "bufferView");
			int num2 = Int(Field(jsonElement3, "byteLength"), "bufferView");
			Need(Int(Field(jsonElement3, "buffer"), "bufferView") == 0 && num >= 0 && num2 >= 0 && (long)num + (long)num2 <= binLength, "bufferView");
			views[i] = (Start: num, Length: num2);
		}
		JsonElement accessors = Items(Field(root, "accessors"), "accessors");
		JsonElement jsonElement4 = Items(Field(root, "nodes"), "nodes");
		int arrayLength = jsonElement4.GetArrayLength();
		if (arrayLength != 20 && arrayLength != 50)
		{
			throw Fault("the file holds " + arrayLength + " nodes, not the " + 20 + " body joints or all " + 50 + " joints");
		}
		int[] array = new int[arrayLength];
		Array.Fill(array, -1);
		for (int j = 0; j < arrayLength; j++)
		{
			string text = ClipRig.Names[j];
			JsonElement value2 = Only(jsonElement4[j], text, "name", "children", "translation", "rotation", "scale");
			Need(Field(value2, "name").ValueKind == JsonValueKind.String && Field(value2, "name").GetString() == text, text);
			if (value2.TryGetProperty("children", out var value3))
			{
				foreach (JsonElement item in Items(value3, text).EnumerateArray())
				{
					int num3 = Int(item, text);
					Need(num3 > j && num3 < arrayLength && array[num3] < 0, text);
					array[num3] = j;
				}
			}
			if (value2.TryGetProperty("scale", out var value4))
			{
				Need(Near(Numbers(value4, 3, text), Vector3.One, 0f), text);
			}
			JsonElement value5;
			float[] value6 = (value2.TryGetProperty("translation", out value5) ? Numbers(value5, 3, text) : new float[3]);
			JsonElement value7;
			float[] array2 = (value2.TryGetProperty("rotation", out value7) ? Numbers(value7, 4, text) : new float[4] { 0f, 0f, 0f, 1f });
			Quaternion quaternion = ClipRig.Pose[j];
			Need(Near(value6, ClipRig.Offset[j], 1E-05f) && Math.Abs(array2[0] - quaternion.X) <= 1E-05f && Math.Abs(array2[1] - quaternion.Y) <= 1E-05f && Math.Abs(array2[2] - quaternion.Z) <= 1E-05f && Math.Abs(array2[3] - quaternion.W) <= 1E-05f, text);
		}
		for (int k = 0; k < arrayLength; k++)
		{
			Need(array[k] == ClipRig.Parent[k], ClipRig.Names[k]);
		}
		JsonElement jsonElement5 = Items(Field(root, "scenes"), "scenes");
		Need(jsonElement5.GetArrayLength() == 1 && Int(Field(root, "scene"), "scene") == 0, "scenes");
		JsonElement jsonElement6 = Items(Field(Only(jsonElement5[0], "scene", "nodes"), "nodes"), "scene");
		Need(jsonElement6.GetArrayLength() == 1 && Int(jsonElement6[0], "scene") == 0, "scene roots");
		JsonElement jsonElement7 = Items(Field(root, "animations"), "animations");
		Need(jsonElement7.GetArrayLength() == 1, "animations");
		JsonElement value8 = Only(jsonElement7[0], "animation", "name", "channels", "samplers");
		Need(Field(value8, "name").ValueKind == JsonValueKind.String, "animation");
		JsonElement jsonElement8 = Items(Field(value8, "channels"), "animation channels");
		JsonElement jsonElement9 = Items(Field(value8, "samplers"), "animation samplers");
		Need(jsonElement8.GetArrayLength() > 0 && jsonElement8.GetArrayLength() == jsonElement9.GetArrayLength(), "animation channels");
		int[] array3 = new int[arrayLength];
		Array.Fill(array3, -1);
		int num4 = -1;
		int num5 = -1;
		for (int l = 0; l < jsonElement8.GetArrayLength(); l++)
		{
			JsonElement value9 = Only(jsonElement8[l], "channel", "sampler", "target");
			JsonElement value10 = Only(Field(value9, "target"), "channel target", "node", "path");
			Need(Int(Field(value9, "sampler"), "channel") == l, "channel sampler");
			JsonElement value11 = Only(jsonElement9[l], "sampler", "input", "output", "interpolation");
			Need(!value11.TryGetProperty("interpolation", out var value12) || (value12.ValueKind == JsonValueKind.String && value12.GetString() == "LINEAR"), "sampler interpolation");
			int num6 = Int(Field(value10, "node"), "channel node");
			JsonElement jsonElement10 = Field(value10, "path");
			Need(num6 >= 0 && num6 < arrayLength && jsonElement10.ValueKind == JsonValueKind.String, "channel target");
			bool num7 = jsonElement10.GetString() == "rotation";
			Need(num7 || (jsonElement10.GetString() == "translation" && num6 == 0), "only the hip moves");
			Need(num7 ? (array3[num6] < 0) : (num4 < 0), "duplicate channel");
			int num8 = Int(Field(value11, "input"), "sampler");
			Need(num5 < 0 || num8 == num5, "channels share one time accessor");
			num5 = num8;
			if (num7)
			{
				array3[num6] = Int(Field(value11, "output"), "sampler");
			}
			else
			{
				num4 = Int(Field(value11, "output"), "sampler");
			}
		}
		Need(num4 >= 0, "the hip does not move");
		for (int m = 0; m < arrayLength; m++)
		{
			if (array3[m] < 0)
			{
				throw Fault("the clip does not turn " + ClipRig.Names[m]);
			}
		}
		var (num9, num10) = Accessor(num5, 1, "keyframe times");
		Need(num10 >= 2, "fewer than two keyframes");
		Need(Float(num9) == 0f, "keyframe times start at 0");
		float num11 = Float(num9 + 4);
		Need(num11 > 0f, "keyframe times increase");
		for (int n = 2; n < num10; n++)
		{
			float num12 = Float(num9 + n * 4);
			if (Math.Abs(num12 - (float)n * num11) > 0.0001f * num11 * (float)n + 1E-06f)
			{
				throw Fault("keyframes are not evenly spaced");
			}
			if (!(num12 > Float(num9 + (n - 1) * 4)))
			{
				throw Fault("keyframe times increase");
			}
		}
		JsonElement jsonElement11 = accessors[num5];
		Need(jsonElement11.TryGetProperty("min", out var value13) && jsonElement11.TryGetProperty("max", out var value14) && Numbers(value13, 1, "time bounds")[0] == 0f && Numbers(value14, 1, "time bounds")[0] == Float(num9 + (num10 - 1) * 4), "time bounds");
		Vector3[] array4 = new Vector3[num10];
		(int From, int Count) tuple2 = Accessor(num4, 3, "hip place");
		var (num13, _) = tuple2;
		Need(tuple2.Count == num10, "hip place");
		for (int num14 = 0; num14 < num10; num14++)
		{
			array4[num14] = new Vector3(Float(num13 + num14 * 12), Float(num13 + num14 * 12 + 4), Float(num13 + num14 * 12 + 8));
		}
		Quaternion[] array5 = new Quaternion[num10 * arrayLength];
		for (int num15 = 0; num15 < arrayLength; num15++)
		{
			(int From, int Count) tuple4 = Accessor(array3[num15], 4, "joint turns");
			var (num16, _) = tuple4;
			Need(tuple4.Count == num10, "joint turns");
			for (int num17 = 0; num17 < num10; num17++)
			{
				Quaternion value15 = new Quaternion(Float(num16 + num17 * 16), Float(num16 + num17 * 16 + 4), Float(num16 + num17 * 16 + 8), Float(num16 + num17 * 16 + 12));
				if (Math.Abs(value15.Length() - 1f) > 0.001f)
				{
					throw Fault("rotation is not a unit quaternion: " + ClipRig.Names[num15]);
				}
				array5[num17 * arrayLength + num15] = Quaternion.Normalize(value15);
			}
		}
		return new JointClip(num11, arrayLength, array5, array4);
		(int From, int Count) Accessor(int at, int size, string where)
		{
			Need(at >= 0 && at < accessors.GetArrayLength(), where);
			JsonElement jsonElement12 = Only(accessors[at], where, "bufferView", "byteOffset", "componentType", "count", "type", "min", "max");
			int num19 = Int(Field(jsonElement12, "bufferView"), where);
			int num20 = Optional(jsonElement12, "byteOffset", where);
			int num21 = Int(Field(jsonElement12, "count"), where);
			JsonElement jsonElement13 = Field(jsonElement12, "type");
			Need(num19 >= 0 && num19 < views.Length && Int(Field(jsonElement12, "componentType"), where) == 5126 && num21 >= 1, where);
			Need(jsonElement13.ValueKind == JsonValueKind.String && jsonElement13.GetString() == size switch
			{
				3 => "VEC3",
				1 => "SCALAR",
				_ => "VEC4",
			}, where);
			Need(num20 >= 0 && num20 % 4 == 0 && num20 + (long)num21 * (long)size * 4 <= views[num19].Length, where);
			return (From: binStart + views[num19].Start + num20, Count: num21);
		}
		float Float(int at)
		{
			float num18 = BitConverter.ToSingle(file2, at);
			if (!float.IsFinite(num18))
			{
				throw Fault("a value is not finite");
			}
			return num18;
		}
	}

	private static uint U32(byte[] bytes, int at)
	{
		return BitConverter.ToUInt32(bytes, at);
	}

	private static FormatException Fault(string detail)
	{
		return new FormatException("not a Forge animation file: " + detail);
	}

	private static void Need(bool ok, string detail)
	{
		if (!ok)
		{
			throw Fault(detail);
		}
	}

	private static JsonElement Only(JsonElement value, string where, params string[] names)
	{
		Need(value.ValueKind == JsonValueKind.Object, where);
		foreach (JsonProperty item in value.EnumerateObject())
		{
			if (Array.IndexOf(names, item.Name) < 0)
			{
				throw Fault("unexpected field " + item.Name + " in " + where);
			}
		}
		return value;
	}

	private static JsonElement Field(JsonElement value, string name)
	{
		if (!value.TryGetProperty(name, out var value2))
		{
			throw Fault("no " + name);
		}
		return value2;
	}

	private static JsonElement Items(JsonElement value, string where)
	{
		Need(value.ValueKind == JsonValueKind.Array, where);
		return value;
	}

	private static int Int(JsonElement value, string where)
	{
		int value2 = 0;
		Need(value.ValueKind == JsonValueKind.Number && value.TryGetInt32(out value2), where);
		return value2;
	}

	private static int Optional(JsonElement row, string name, string where)
	{
		if (!row.TryGetProperty(name, out var value))
		{
			return 0;
		}
		return Int(value, where);
	}

	private static float[] Numbers(JsonElement value, int size, string where)
	{
		Need(value.ValueKind == JsonValueKind.Array && value.GetArrayLength() == size, where);
		float[] array = new float[size];
		for (int i = 0; i < size; i++)
		{
			Need(value[i].ValueKind == JsonValueKind.Number && value[i].TryGetSingle(out array[i]) && float.IsFinite(array[i]), where);
		}
		return array;
	}

	private static bool Near(float[] value, Vector3 to, float tolerance)
	{
		if (Math.Abs(value[0] - to.X) <= tolerance && Math.Abs(value[1] - to.Y) <= tolerance)
		{
			return Math.Abs(value[2] - to.Z) <= tolerance;
		}
		return false;
	}
}
