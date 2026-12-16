using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using HarmonyLib;

namespace ForgeCore;

public static class Patches
{
	internal sealed record Fix(PatchKinds Kind, MethodInfo Method, MethodBase[] Targets);

	private static readonly Harmony Harmony = new Harmony("NAinfini.ForgeCore");

	private static readonly Dictionary<string, string> Missing = new Dictionary<string, string>(StringComparer.Ordinal);

	private static readonly HashSet<Type> Applied = new HashSet<Type>();

	private static Type[]? _ownTypes;

	private static readonly Dictionary<string, PatchKinds> On = new Dictionary<string, PatchKinds>(StringComparer.Ordinal);

	private static readonly Dictionary<Type, (Fix[] Fixes, PatchKinds Kinds, bool Carried)> Classes = new Dictionary<Type, (Fix[], PatchKinds, bool)>();

	internal static Type[] OwnTypes => _ownTypes ?? (_ownTypes = AccessTools.GetTypesFromAssembly(typeof(Patches).Assembly));

	public static LazyPatches Lazy(string modId, Action<Harmony> install)
	{
		if (string.IsNullOrWhiteSpace(modId))
		{
			throw new ArgumentException("Name the mod (its plugin GUID).", "modId");
		}
		return new LazyPatches(modId, install ?? throw new ArgumentNullException("install"));
	}

	internal static LazyGroups<TGroup> Groups<TGroup>(string modId, Func<Type, TGroup?> groupOf, Action<TGroup, Type, Exception> onFail) where TGroup : struct, Enum
	{
		return new LazyGroups<TGroup>(modId, groupOf, onFail);
	}

	internal static void CheckTargets()
	{
		Assembly[] assemblies = AppDomain.CurrentDomain.GetAssemblies();
		bool flag = false;
		(string, Modules.Target[])[] patched = Modules.Patched;
		for (int i = 0; i < patched.Length; i++)
		{
			(string, Modules.Target[]) tuple = patched[i];
			string item = tuple.Item1;
			Modules.Target[] item2 = tuple.Item2;
			for (int j = 0; j < item2.Length; j++)
			{
				Modules.Target target = item2[j];
				Type type = null;
				Assembly[] array = assemblies;
				for (int k = 0; k < array.Length; k++)
				{
					if ((type = array[k].GetType(target.Type, throwOnError: false)) != null)
					{
						break;
					}
				}
				if (type == null && !flag)
				{
					flag = true;
					AssemblyName[] referencedAssemblies = typeof(Patches).Assembly.GetReferencedAssemblies();
					foreach (AssemblyName assemblyRef in referencedAssemblies)
					{
						try
						{
							Assembly.Load(assemblyRef);
						}
						catch (Exception ex) when (((ex is IOException || ex is BadImageFormatException) ? 1 : 0) != 0)
						{
						}
					}
					assemblies = AppDomain.CurrentDomain.GetAssemblies();
					array = assemblies;
					for (int k = 0; k < array.Length; k++)
					{
						if ((type = array[k].GetType(target.Type, throwOnError: false)) != null)
						{
							break;
						}
					}
				}
				if (!(type != null) || !AccessTools.GetDeclaredMethods(type).Exists((MethodInfo m) => m.Name == target.Method))
				{
					Missing[item] = target.Type + "." + target.Method;
					Plugin.Logger.Error("core-module-unavailable-game", "ForgeCore module " + item + " is unavailable: the game has no " + target.Type + "." + target.Method + ".");
				}
			}
		}
	}

	internal static void Ensure(string module, Type patches)
	{
		if (!Applied.Contains(patches))
		{
			if (Missing.TryGetValue(module, out string value))
			{
				throw new InvalidOperationException("ForgeCore module " + module + " is unavailable: " + value + " cannot be patched.");
			}
			Harmony.PatchAll(patches);
			Applied.Add(patches);
		}
	}

	internal static PatchKinds Set(string module, Type patches, PatchKinds wanted)
	{
		var (array, patchKinds, flag) = Class(patches);
		wanted &= patchKinds;
		if (flag && (wanted & (PatchKinds.Postfix | PatchKinds.Finalizer)) != 0)
		{
			wanted |= PatchKinds.Prefix;
		}
		On.TryGetValue(module, out var on);
		if (wanted == on)
		{
			return on;
		}
		if ((wanted & ~on) != 0 && Missing.TryGetValue(module, out string value))
		{
			throw new InvalidOperationException("ForgeCore module " + module + " is unavailable: " + value + " cannot be patched.");
		}
		List<(MethodBase, MethodInfo)> list = new List<(MethodBase, MethodInfo)>();
		Fix[] array2;
		try
		{
			foreach (MethodBase item in array.SelectMany((Fix fix) => fix.Targets).Distinct())
			{
				MethodBase target = item;
				if (!Array.Exists(array, Adds))
				{
					continue;
				}
				HookBridge.Prepare(target);
				PatchProcessor patchProcessor = Harmony.CreateProcessor(target);
				array2 = array;
				foreach (Fix fix2 in array2)
				{
					if (Adds(fix2))
					{
						HarmonyMethod harmonyMethod = new HarmonyMethod(fix2.Method);
						switch (fix2.Kind)
						{
						case PatchKinds.Prefix:
							patchProcessor.AddPrefix(harmonyMethod);
							break;
						case PatchKinds.Postfix:
							patchProcessor.AddPostfix(harmonyMethod);
							break;
						default:
							patchProcessor.AddFinalizer(harmonyMethod);
							break;
						}
						list.Add((target, fix2.Method));
					}
				}
				patchProcessor.Patch();
				bool Adds(Fix fix)
				{
					if ((wanted & ~on & fix.Kind) != 0)
					{
						return Array.IndexOf(fix.Targets, target) >= 0;
					}
					return false;
				}
			}
		}
		catch
		{
			foreach (var (methodBase, patch) in list)
			{
				try
				{
					Harmony.Unpatch(methodBase, patch);
				}
				catch (Exception ex)
				{
					Plugin.Logger.ErrorOnce("core-module-could-not-take-failed-patch", "ForgeCore module " + module + " could not take a failed patch off " + methodBase.Name + ": " + ex);
				}
			}
			throw;
		}
		array2 = array;
		foreach (Fix fix3 in array2)
		{
			if ((on & ~wanted & fix3.Kind) != 0)
			{
				MethodBase[] targets = fix3.Targets;
				foreach (MethodBase original in targets)
				{
					Harmony.Unpatch(original, fix3.Method);
				}
			}
		}
		On[module] = wanted;
		return wanted;
	}

	internal static (Fix[] Fixes, PatchKinds Kinds, bool Carried) Class(Type patches)
	{
		if (Classes.TryGetValue(patches, out (Fix[], PatchKinds, bool) value))
		{
			return value;
		}
		List<Fix> list = new List<Fix>();
		bool item = false;
		List<HarmonyMethod> fromType = HarmonyMethodExtensions.GetFromType(patches);
		foreach (MethodInfo declaredMethod in AccessTools.GetDeclaredMethods(patches))
		{
			PatchKinds patchKinds = (declaredMethod.IsDefined(typeof(HarmonyPrefix), inherit: false) ? PatchKinds.Prefix : (declaredMethod.IsDefined(typeof(HarmonyPostfix), inherit: false) ? PatchKinds.Postfix : (declaredMethod.IsDefined(typeof(HarmonyFinalizer), inherit: false) ? PatchKinds.Finalizer : PatchKinds.None)));
			if (patchKinds != 0)
			{
				if (patchKinds != PatchKinds.Prefix && Array.Exists(declaredMethod.GetParameters(), (ParameterInfo parameter) => parameter.Name == "__state"))
				{
					item = true;
				}
				list.Add(new Fix(patchKinds, declaredMethod, Targets(patches, HarmonyMethod.Merge(fromType.Concat(HarmonyMethodExtensions.GetFromMethod(declaredMethod)).ToList()))));
			}
		}
		PatchKinds patchKinds2 = PatchKinds.None;
		foreach (Fix item2 in list)
		{
			patchKinds2 |= item2.Kind;
		}
		return Classes[patches] = (list.ToArray(), patchKinds2, item);
	}

	private static MethodBase[] Targets(Type patches, HarmonyMethod info)
	{
		if (info.declaringType == null)
		{
			return ((IEnumerable<MethodBase>)(AccessTools.DeclaredMethod(patches, "TargetMethods") ?? throw new MissingMethodException(patches.FullName + " names no game method: no [HarmonyPatch] target and no TargetMethods()")).Invoke(null, null)).ToArray();
		}
		MethodBase methodBase = ((info.methodType == MethodType.Getter) ? AccessTools.DeclaredPropertyGetter(info.declaringType, info.methodName) : ((info.argumentTypes == null) ? AccessTools.DeclaredMethod(info.declaringType, info.methodName) : AccessTools.DeclaredMethod(info.declaringType, info.methodName, info.argumentTypes)));
		return new MethodBase[1] { methodBase ?? throw new MissingMethodException(info.declaringType.FullName, info.methodName) };
	}
}
