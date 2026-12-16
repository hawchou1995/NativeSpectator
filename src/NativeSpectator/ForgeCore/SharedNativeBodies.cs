using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text.Json;

namespace ForgeCore;

public static class SharedNativeBodies
{
	internal sealed record Entry(string Target, long Rva, string[] Sharers);

	public const string Reason = "shared-native-method-body";

	internal const string RefusedCode = "native-hook-shared-body-refused";

	private const string Resource = "shared-native-bodies.json";

	private static Dictionary<IntPtr, List<IntPtr>>? _shared;

	private static readonly Dictionary<Assembly, Entry[]> Registries = new Dictionary<Assembly, Entry[]>();

	internal static Action<string>? Notice;

	public static string? Refusal(MethodBase target, IntPtr body)
	{
		if (body == IntPtr.Zero || !(_shared ?? (_shared = Index())).TryGetValue(body, out List<IntPtr> value))
		{
			return null;
		}
		return Decide(target.DeclaringType?.Name + "." + target.Name, body.ToInt64() - GetModuleHandle("GameAssembly.dll").ToInt64(), value.ConvertAll<string>(MethodName), Registered());
	}

	internal static string? Decide(string target, long rva, IReadOnlyCollection<string> onBody, IEnumerable<Entry> registered)
	{
		List<string> second = onBody.OrderBy<string, string>((string name) => name, StringComparer.Ordinal).ToList();
		foreach (Entry item in registered)
		{
			if (!(item.Target != target) && item.Rva == rva && item.Sharers.Append(target).OrderBy<string, string>((string name) => name, StringComparer.Ordinal).SequenceEqual<string>(second, StringComparer.Ordinal))
			{
				return null;
			}
		}
		return "shared-native-method-body";
	}

	public static IReadOnlyList<string> Sharers(IntPtr body)
	{
		if (!(body != IntPtr.Zero) || !(_shared ?? (_shared = Index())).TryGetValue(body, out List<IntPtr> value))
		{
			return Array.Empty<string>();
		}
		return value.ConvertAll<string>(MethodName);
	}

	private static IEnumerable<Entry> Registered()
	{
		Assembly[] assemblies = AppDomain.CurrentDomain.GetAssemblies();
		foreach (Assembly assembly in assemblies)
		{
			if (assembly.IsDynamic)
			{
				continue;
			}
			string? name = assembly.GetName().Name;
			if (name != null && name.StartsWith("Forge", StringComparison.Ordinal))
			{
				if (!Registries.TryGetValue(assembly, out Entry[] value))
				{
					Registries.Add(assembly, value = Read(assembly));
				}
				Entry[] array = value;
				for (int j = 0; j < array.Length; j++)
				{
					yield return array[j];
				}
			}
		}
	}

	internal static Entry[] Read(Assembly assembly)
	{
		using Stream stream = assembly.GetManifestResourceStream("shared-native-bodies.json");
		return (stream == null) ? Array.Empty<Entry>() : Parse(stream);
	}

	internal static Entry[] Parse(Stream stream)
	{
		using JsonDocument jsonDocument = JsonDocument.Parse(stream);
		return (from e in jsonDocument.RootElement.EnumerateArray()
			select new Entry(e.GetProperty("target").GetString(), Convert.ToInt64(e.GetProperty("rva").GetString().Substring(2), 16), (from s in e.GetProperty("sharers").EnumerateArray()
				select s.GetString()).ToArray())).ToArray();
	}

	internal static Dictionary<IntPtr, List<IntPtr>> Shared(IEnumerable<(IntPtr Body, IntPtr Info)> infos)
	{
		Dictionary<IntPtr, IntPtr> dictionary = new Dictionary<IntPtr, IntPtr>();
		Dictionary<IntPtr, List<IntPtr>> dictionary2 = new Dictionary<IntPtr, List<IntPtr>>();
		foreach (var (intPtr, intPtr2) in infos)
		{
			if (intPtr == IntPtr.Zero)
			{
				continue;
			}
			if (!dictionary.TryGetValue(intPtr, out var value))
			{
				dictionary.Add(intPtr, intPtr2);
			}
			else if (!(value == intPtr2))
			{
				if (!dictionary2.TryGetValue(intPtr, out var value2))
				{
					List<IntPtr> obj = new List<IntPtr> { value };
					value2 = obj;
					dictionary2.Add(intPtr, obj);
				}
				if (!value2.Contains(intPtr2))
				{
					value2.Add(intPtr2);
				}
			}
		}
		return dictionary2;
	}

	private static Dictionary<IntPtr, List<IntPtr>> Index()
	{
		long timestamp = Stopwatch.GetTimestamp();
		Dictionary<IntPtr, List<IntPtr>> dictionary = Shared(Methods());
		Notice?.Invoke("core-native-body-index shared=" + dictionary.Count + " ms=" + ((double)(Stopwatch.GetTimestamp() - timestamp) * 1000.0 / (double)Stopwatch.Frequency).ToString("0.0", CultureInfo.InvariantCulture));
		return dictionary;
	}

	private static IEnumerable<(IntPtr, IntPtr)> Methods()
	{
		UIntPtr count;
		IntPtr assemblies = DomainAssemblies(Domain(), out count);
		for (ulong i = 0uL; i < count.ToUInt64(); i++)
		{
			IntPtr image = AssemblyImage(Marshal.ReadIntPtr(assemblies, checked((int)i * IntPtr.Size)));
			ulong classes = ImageClassCount(image).ToUInt64();
			for (uint j = 0u; j < classes; j++)
			{
				IntPtr klass = ImageClass(image, j);
				IntPtr iterator = IntPtr.Zero;
				IntPtr intPtr;
				while ((intPtr = ClassMethods(klass, ref iterator)) != IntPtr.Zero)
				{
					yield return (Marshal.ReadIntPtr(intPtr), intPtr);
				}
			}
		}
	}

	private static string MethodName(IntPtr info)
	{
		return Marshal.PtrToStringAnsi(ClassName(MethodClass(info))) + "." + Marshal.PtrToStringAnsi(MethodNameOf(info));
	}

	[DllImport("kernel32.dll", CharSet = CharSet.Unicode, EntryPoint = "GetModuleHandleW")]
	private static extern IntPtr GetModuleHandle(string module);

	[DllImport("GameAssembly", CallingConvention = CallingConvention.Cdecl, EntryPoint = "il2cpp_domain_get")]
	private static extern IntPtr Domain();

	[DllImport("GameAssembly", CallingConvention = CallingConvention.Cdecl, EntryPoint = "il2cpp_domain_get_assemblies")]
	private static extern IntPtr DomainAssemblies(IntPtr domain, out UIntPtr count);

	[DllImport("GameAssembly", CallingConvention = CallingConvention.Cdecl, EntryPoint = "il2cpp_assembly_get_image")]
	private static extern IntPtr AssemblyImage(IntPtr assembly);

	[DllImport("GameAssembly", CallingConvention = CallingConvention.Cdecl, EntryPoint = "il2cpp_image_get_class_count")]
	private static extern UIntPtr ImageClassCount(IntPtr image);

	[DllImport("GameAssembly", CallingConvention = CallingConvention.Cdecl, EntryPoint = "il2cpp_image_get_class")]
	private static extern IntPtr ImageClass(IntPtr image, uint index);

	[DllImport("GameAssembly", CallingConvention = CallingConvention.Cdecl, EntryPoint = "il2cpp_class_get_methods")]
	private static extern IntPtr ClassMethods(IntPtr klass, ref IntPtr iterator);

	[DllImport("GameAssembly", CallingConvention = CallingConvention.Cdecl, EntryPoint = "il2cpp_method_get_name")]
	private static extern IntPtr MethodNameOf(IntPtr method);

	[DllImport("GameAssembly", CallingConvention = CallingConvention.Cdecl, EntryPoint = "il2cpp_method_get_class")]
	private static extern IntPtr MethodClass(IntPtr method);

	[DllImport("GameAssembly", CallingConvention = CallingConvention.Cdecl, EntryPoint = "il2cpp_class_get_name")]
	private static extern IntPtr ClassName(IntPtr klass);
}
