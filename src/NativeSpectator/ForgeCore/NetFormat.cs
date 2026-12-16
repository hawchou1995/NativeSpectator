using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;

namespace ForgeCore;

internal static class NetFormat
{
	internal readonly struct Entry
	{
		internal readonly string Name;

		internal readonly NetDelivery Delivery;

		internal readonly ulong Layout;

		internal Entry(string name, NetDelivery delivery, ulong layout)
		{
			Name = name;
			Delivery = delivery;
			Layout = layout;
		}
	}

	internal static string Bytes(int version)
	{
		return "bytes#v" + version.ToString(CultureInfo.InvariantCulture);
	}

	internal static string LayoutOf<T>() where T : unmanaged
	{
		StringBuilder stringBuilder = new StringBuilder();
		Describe(typeof(T), stringBuilder);
		return stringBuilder.Append('#').Append(Unsafe.SizeOf<T>()).ToString();
	}

	private static void Describe(Type type, StringBuilder text)
	{
		if (type.IsEnum)
		{
			text.Append("enum:").Append(Enum.GetUnderlyingType(type).Name);
			return;
		}
		if (type.IsPrimitive)
		{
			text.Append(type.Name);
			return;
		}
		text.Append('{');
		bool flag = true;
		foreach (FieldInfo item in from f in type.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
			orderby f.MetadataToken
			select f)
		{
			if (!flag)
			{
				text.Append(',');
			}
			flag = false;
			text.Append(item.Name);
			if (type.IsExplicitLayout)
			{
				text.Append('@').Append(item.GetCustomAttribute<FieldOffsetAttribute>()?.Value ?? 0);
			}
			text.Append(':');
			FixedBufferAttribute customAttribute = item.GetCustomAttribute<FixedBufferAttribute>();
			if (customAttribute != null)
			{
				Describe(customAttribute.ElementType, text);
				text.Append('[').Append(customAttribute.Length).Append(']');
			}
			else
			{
				Describe(item.FieldType, text);
			}
		}
		text.Append('}');
	}

	internal static ulong Fingerprint(List<Entry> entries)
	{
		StringBuilder stringBuilder = new StringBuilder();
		foreach (Entry item in entries.OrderBy<Entry, string>((Entry e) => e.Name, StringComparer.Ordinal))
		{
			stringBuilder.Append(item.Name).Append('|').Append((int)item.Delivery)
				.Append('|')
				.Append(item.Layout.ToString("x16", CultureInfo.InvariantCulture))
				.Append('\n');
		}
		return Fnv.Hash64(stringBuilder.ToString());
	}

	internal static byte[] Write(string modId, List<Entry> entries, byte[]? detail)
	{
		using MemoryStream memoryStream = new MemoryStream();
		using (BinaryWriter binaryWriter = new BinaryWriter(memoryStream, Encoding.UTF8, leaveOpen: true))
		{
			binaryWriter.Write(modId);
			binaryWriter.Write(entries.Count);
			foreach (Entry entry in entries)
			{
				binaryWriter.Write(entry.Name);
				binaryWriter.Write((byte)entry.Delivery);
				binaryWriter.Write(entry.Layout);
			}
			binaryWriter.Write((detail != null) ? detail.Length : 0);
			if (detail != null)
			{
				binaryWriter.Write(detail);
			}
		}
		return memoryStream.ToArray();
	}

	internal static List<Entry>? Read(byte[] data, out string modId, out byte[] detail)
	{
		detail = Array.Empty<byte>();
		modId = "";
		try
		{
			using BinaryReader binaryReader = new BinaryReader(new MemoryStream(data), Encoding.UTF8);
			modId = binaryReader.ReadString();
			int num = binaryReader.ReadInt32();
			if (num < 0 || num > 4096)
			{
				return null;
			}
			List<Entry> list = new List<Entry>(num);
			for (int i = 0; i < num; i++)
			{
				list.Add(new Entry(binaryReader.ReadString(), (NetDelivery)binaryReader.ReadByte(), binaryReader.ReadUInt64()));
			}
			int num2 = binaryReader.ReadInt32();
			if (num2 < 0 || num2 > data.Length)
			{
				return null;
			}
			detail = binaryReader.ReadBytes(num2);
			return (detail.Length == num2) ? list : null;
		}
		catch (Exception)
		{
			return null;
		}
	}

	internal static string Differences(List<Entry> here, List<Entry> there)
	{
		Dictionary<string, Entry> dictionary = new Dictionary<string, Entry>(StringComparer.Ordinal);
		foreach (Entry item in there)
		{
			dictionary[item.Name] = item;
		}
		List<string> list = new List<string>();
		foreach (Entry item2 in here.OrderBy<Entry, string>((Entry e) => e.Name, StringComparer.Ordinal))
		{
			if (!dictionary.TryGetValue(item2.Name, out var value))
			{
				list.Add("message '" + item2.Name + "' is missing there");
				continue;
			}
			if (value.Delivery != item2.Delivery)
			{
				list.Add("message '" + item2.Name + "' travels " + item2.Delivery.ToString() + " here but " + value.Delivery.ToString() + " there");
			}
			if (value.Layout != item2.Layout)
			{
				list.Add("message '" + item2.Name + "' has a different kind, field layout or version");
			}
		}
		HashSet<string> hashSet = new HashSet<string>(here.Select((Entry e) => e.Name), StringComparer.Ordinal);
		foreach (Entry item3 in there.OrderBy<Entry, string>((Entry e) => e.Name, StringComparer.Ordinal))
		{
			if (!hashSet.Contains(item3.Name))
			{
				list.Add("message '" + item3.Name + "' exists only there");
			}
		}
		return string.Join("; ", list);
	}
}
