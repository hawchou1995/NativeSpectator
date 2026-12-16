using System;
using System.Linq;
using System.Reflection;
using Il2CppInterop.Runtime;

namespace ForgeCore;

internal static class HookBridgeBackend
{
	private static readonly Guid PinnedSupport = new Guid("7e35e396-35f6-4f3d-8c58-5682870d6b42");

	internal static readonly MethodInfo BoxMethod = typeof(HookBridgeBackend).GetMethod("Box", BindingFlags.Static | BindingFlags.NonPublic);

	internal static readonly MethodInfo UnboxMethod = typeof(IL2CPP).GetMethod("il2cpp_object_unbox", BindingFlags.Static | BindingFlags.Public);

	internal static MethodInfo? Generator()
	{
		return Patcher()?.GetMethod("GenerateNativeToManagedTrampoline", BindingFlags.Instance | BindingFlags.NonPublic);
	}

	internal static MethodInfo? OriginalCopier()
	{
		return Patcher()?.GetMethod("CopyOriginal", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
	}

	internal static string? Mismatch()
	{
		Assembly[] array = (from assembly in AppDomain.CurrentDomain.GetAssemblies()
			where assembly.GetName().Name == "Il2CppInterop.HarmonySupport"
			select assembly).ToArray();
		if (array.Length == 1 && array[0].ManifestModule.ModuleVersionId == PinnedSupport)
		{
			return null;
		}
		return "Il2CppInterop.HarmonySupport expected module " + PinnedSupport.ToString() + ", loaded: " + ((array.Length == 0) ? "none" : string.Join(", ", array.Select((Assembly assembly) => assembly.ManifestModule.ModuleVersionId.ToString()))) + "; by-reference game hooks that need the bridge repair are refused (native-hook-bridge-backend-unavailable).";
	}

	private static Type? Patcher()
	{
		Assembly[] array = (from assembly in AppDomain.CurrentDomain.GetAssemblies()
			where assembly.GetName().Name == "Il2CppInterop.HarmonySupport"
			select assembly).ToArray();
		if (array.Length != 1 || !(array[0].ManifestModule.ModuleVersionId == PinnedSupport))
		{
			return null;
		}
		return array[0].GetType("Il2CppInterop.HarmonySupport.Il2CppDetourMethodPatcher", throwOnError: false);
	}

	internal static IntPtr ClassPointer(Type valueType)
	{
		return Il2CppClassPointerStore.GetNativeClassPointer(valueType);
	}

	private static IntPtr Box(IntPtr data, long klass)
	{
		return IL2CPP.il2cpp_value_box(new IntPtr(klass), data);
	}
}
