using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using HarmonyLib;
using HarmonyLib.Public.Patching;
using Il2CppInterop.Common;
using MonoMod.Cil;
using MonoMod.RuntimeDetour;

namespace ForgeCore;

public static class Hooks
{
	private sealed class Removal : IDisposable
	{
		private Action? _remove;

		internal Removal(Action remove)
		{
			_remove = remove;
		}

		public void Dispose()
		{
			if (_remove != null)
			{
				_remove();
				_remove = null;
			}
		}
	}

	private static readonly Dictionary<string, Harmony> Writers = new Dictionary<string, Harmony>(StringComparer.Ordinal);

	private static readonly HashSet<(string Owner, MethodBase Target)> Observers = new HashSet<(string, MethodBase)>();

	private static readonly Dictionary<MethodBase, string> Wrapped = new Dictionary<MethodBase, string>();

	private static readonly HashSet<MethodBase> Reported = new HashSet<MethodBase>();

	private static readonly Dictionary<MethodBase, string?> Entries = new Dictionary<MethodBase, string>();

	public static void Own(string owner, MethodBase target, IReadOnlyList<HookPart> parts)
	{
		Validate(owner, target);
		if (parts == null || parts.Count == 0 || parts.Any((HookPart part) => part == null || (part.Prefix == null && part.Postfix == null && part.Finalizer == null)))
		{
			throw new ArgumentException("native-hook-declaration-invalid");
		}
		string text = Unsupported(target);
		if (text != null)
		{
			throw new NotSupportedException(text);
		}
		string text2 = HookOwners.Claim(owner, target, Signature(parts));
		if (text2 == "")
		{
			return;
		}
		if (text2 != null)
		{
			throw new NotSupportedException(text2);
		}
		Harmony harmony = Writer("ForgeCore.Hooks/" + owner);
		try
		{
			HookBridge.Prepare(target);
			HarmonyMethod[] array = parts.Select((HookPart part) => part.Prefix).OfType<HarmonyMethod>().ToArray();
			HarmonyMethod[] array2 = parts.Select((HookPart part) => part.Postfix).OfType<HarmonyMethod>().ToArray();
			HarmonyMethod[] array3 = parts.Select((HookPart part) => part.Finalizer).OfType<HarmonyMethod>().ToArray();
			for (int i = 0; i < Math.Max(array.Length, Math.Max(array2.Length, array3.Length)); i++)
			{
				Patch(harmony, target, new HookPart(array.ElementAtOrDefault(i), array2.ElementAtOrDefault(i), array3.ElementAtOrDefault(i)));
			}
		}
		catch
		{
			HookOwners.Release(owner, target);
			try
			{
				harmony.Unpatch(target, HarmonyPatchType.All, harmony.Id);
			}
			catch (Exception ex)
			{
				Plugin.Logger.ErrorOnce("core-hooks-could-not-be-taken-off", "Hooks of " + owner + " on " + Name(target) + " could not be taken off after a failed patch: " + ex);
			}
			throw;
		}
		Check(target);
	}

	public static void Disown(string owner, MethodBase target)
	{
		Validate(owner, target);
		if (!(HookOwners.OwnerOf(target) != owner))
		{
			Harmony harmony = Writer("ForgeCore.Hooks/" + owner);
			harmony.Unpatch(target, HarmonyPatchType.All, harmony.Id);
			HookOwners.Release(owner, target);
		}
	}

	public static string? OwnerOf(MethodBase target)
	{
		return HookOwners.OwnerOf(target ?? throw new ArgumentNullException("target"));
	}

	public static string? Refusal(string owner, MethodBase target)
	{
		Validate(owner, target);
		return Unsupported(target) ?? HookOwners.Refusal(owner, target);
	}

	public static string? Unsupported(MethodBase target)
	{
		if (!HookBridge.Il2Cpp(target ?? throw new ArgumentNullException("target")))
		{
			return null;
		}
		string text = Entry(target);
		if (text != null)
		{
			return text;
		}
		try
		{
			return (HookByRef.Repairs(target).Count != 0 && HookBridgeBackend.Generator() == null) ? "native-hook-bridge-backend-unavailable" : null;
		}
		catch (NotSupportedException ex)
		{
			return ex.Message;
		}
	}

	private static string? Entry(MethodBase target)
	{
		if (Entries.TryGetValue(target, out string value))
		{
			return value;
		}
		if (Harmony.GetPatchInfo(target) == null)
		{
			return Read(target);
		}
		return null;
	}

	internal static void Resolve(object? sender, PatchManager.PatcherResolverEventArgs args)
	{
		MethodBase original = args.Original;
		if (!HookBridge.Il2Cpp(original))
		{
			return;
		}
		string value;
		string text = (Entries.TryGetValue(original, out value) ? value : Read(original));
		if (text == null)
		{
			return;
		}
		string text2 = FromForge();
		if (text2 == null)
		{
			return;
		}
		PatchInfo patchInfo = original.GetPatchInfo();
		if (patchInfo != null)
		{
			Patch[] array = patchInfo.prefixes.Concat(patchInfo.postfixes).Concat(patchInfo.finalizers).Concat(patchInfo.transpilers)
				.Concat(patchInfo.ilmanipulators)
				.ToArray();
			foreach (Patch patch in array)
			{
				patchInfo.RemovePatch(patch.PatchMethod);
			}
		}
		if (text != "shared-native-method-body")
		{
			Plugin.Logger.Error("native-hook-prologue-refused", "package=" + text2 + " target=" + Name(original) + " reason=" + text);
		}
		throw new NotSupportedException(text + " target=" + Name(original));
	}

	private static string? FromForge()
	{
		StackFrame[] frames = new StackTrace(1, fNeedFileInfo: false).GetFrames();
		for (int i = 0; i < frames.Length; i++)
		{
			Type type = frames[i].GetMethod()?.DeclaringType;
			if (!(type == typeof(Hooks)) && !(type?.DeclaringType == typeof(Hooks)))
			{
				string text = type?.Assembly.GetName().Name;
				if (text != null && text.StartsWith("Forge", StringComparison.Ordinal))
				{
					return text;
				}
			}
		}
		return null;
	}

	private static string? Read(MethodBase target)
	{
		IntPtr intPtr = (IntPtr)Il2CppInteropUtils.GetIl2CppMethodInfoPointerFieldForGeneratedMethod(target).GetValue(null);
		IntPtr intPtr2 = ((intPtr == IntPtr.Zero) ? IntPtr.Zero : Marshal.ReadIntPtr(intPtr));
		string text;
		if (intPtr2 == IntPtr.Zero)
		{
			text = "native-body-unavailable";
		}
		else
		{
			byte[] array = new byte[32];
			Marshal.Copy(intPtr2, array, 0, array.Length);
			text = HookPrologue.Rejection(array) ?? SharedNativeBodies.Refusal(target, intPtr2);
			if (text == "shared-native-method-body")
			{
				string text2 = FromForge();
				if (text2 != null)
				{
					Plugin.Logger.Error("native-hook-shared-body-refused", "package=" + text2 + " target=" + Name(target) + " sharers=" + string.Join(",", SharedNativeBodies.Sharers(intPtr2)));
				}
			}
		}
		Entries.Add(target, text);
		return text;
	}

	public static IDisposable Observe(string owner, MethodBase target, HookPart part)
	{
		MethodBase target2 = target;
		string owner2 = owner;
		Validate(owner2, target2);
		if (part == null || (part.Prefix == null && part.Postfix == null && part.Finalizer == null))
		{
			throw new ArgumentException("native-hook-observation-invalid");
		}
		string text = Unsupported(target2);
		if (text != null)
		{
			throw new NotSupportedException(text);
		}
		if (!Observers.Add((owner2, target2)))
		{
			throw new NotSupportedException("native-hook-observation-duplicate");
		}
		Harmony writer = Writer("ForgeCore.Observe/" + owner2);
		try
		{
			HookBridge.Prepare(target2);
			Patch(writer, target2, part);
		}
		catch
		{
			Observers.Remove((owner2, target2));
			try
			{
				writer.Unpatch(target2, HarmonyPatchType.All, writer.Id);
			}
			catch (Exception ex)
			{
				Plugin.Logger.ErrorOnce("core-observer-could-not-be-taken-off", "Observer " + owner2 + " on " + Name(target2) + " could not be taken off after a failed patch: " + ex);
			}
			throw;
		}
		return new Removal(delegate
		{
			writer.Unpatch(target2, HarmonyPatchType.All, writer.Id);
			Observers.Remove((owner2, target2));
		});
	}

	public static IDisposable ObserveClass(string owner, Type patches)
	{
		Patches.Fix[] fixes = ForgeCore.Patches.Class(patches ?? throw new ArgumentNullException("patches")).Fixes;
		List<IDisposable> taken = new List<IDisposable>();
		try
		{
			foreach (MethodBase item in fixes.SelectMany((Patches.Fix fix) => fix.Targets).Distinct())
			{
				MethodBase target = item;
				taken.Add(Observe(owner, target, new HookPart(Of(PatchKinds.Prefix), Of(PatchKinds.Postfix), Of(PatchKinds.Finalizer))));
				HarmonyMethod? Of(PatchKinds kind)
				{
					return (from fix in fixes
						where fix.Kind == kind && Array.IndexOf(fix.Targets, target) >= 0
						select new HarmonyMethod(fix.Method)).SingleOrDefault();
				}
			}
		}
		catch
		{
			foreach (IDisposable item2 in taken)
			{
				item2.Dispose();
			}
			throw;
		}
		return new Removal(delegate
		{
			foreach (IDisposable item3 in taken)
			{
				item3.Dispose();
			}
		});
	}

	public static IDisposable Wrap(string owner, MethodInfo target, HookPart part)
	{
		MethodInfo target2 = target;
		Validate(owner, target2);
		if (part == null || (part.Prefix == null && part.Postfix == null && part.Finalizer == null))
		{
			throw new ArgumentException("managed-hook-declaration-invalid");
		}
		if (Wrapped.TryGetValue(target2, out string value))
		{
			throw new NotSupportedException("managed-hook-declaration-conflict existing=" + value);
		}
		string id2 = "ForgeCore.Observe/" + owner;
		PatchInfo info = new PatchInfo
		{
			prefixes = One(part.Prefix, id2),
			postfixes = One(part.Postfix, id2),
			finalizers = One(part.Finalizer, id2)
		};
		ILHook hook = new ILHook(target2, delegate(ILContext context)
		{
			HarmonyManipulator.Manipulate(target2, info, context);
		}, new ILHookConfig
		{
			ManualApply = true
		});
		try
		{
			hook.Apply();
			if (!hook.IsValid || !hook.IsApplied)
			{
				throw new InvalidOperationException("managed-hook-ilwrapper-installation-unverified");
			}
		}
		catch
		{
			hook.Dispose();
			throw;
		}
		Wrapped.Add(target2, owner);
		return new Removal(delegate
		{
			hook.Dispose();
			if (hook.IsApplied)
			{
				throw new InvalidOperationException("managed-hook-removal-unverified");
			}
			Wrapped.Remove(target2);
		});
		static Patch[] One(HarmonyMethod? method, string id)
		{
			if (method != null)
			{
				return new Patch[1]
				{
					new Patch(method, 0, id)
				};
			}
			return Array.Empty<Patch>();
		}
	}

	internal static void CheckAll()
	{
		foreach (string item in HookOwners.Shared(Patches))
		{
			Plugin.Logger.Error("native-hook-method-shared", item + " (one game method belongs to one package; the others must subscribe to its owner).");
		}
	}

	private static void Check(MethodBase target)
	{
		SortedSet<string> sortedSet = HookOwners.Packages(Patches(target));
		if (sortedSet.Count > 1 && Reported.Add(target))
		{
			Plugin.Logger.Error("native-hook-method-shared", Name(target) + ": " + string.Join(", ", sortedSet) + " (one game method belongs to one package; the others must subscribe to its owner).");
		}
	}

	private static IEnumerable<(string Owner, MethodInfo Callback)> Patches(MethodBase target)
	{
		HarmonyLib.Patches patchInfo = Harmony.GetPatchInfo(target);
		if (patchInfo == null)
		{
			return Enumerable.Empty<(string, MethodInfo)>();
		}
		return from patch in patchInfo.Prefixes.Concat(patchInfo.Postfixes).Concat(patchInfo.Finalizers).Concat(patchInfo.Transpilers)
				.Concat(patchInfo.ILManipulators)
			select (owner: patch.owner, PatchMethod: patch.PatchMethod);
	}

	private static void Patch(Harmony writer, MethodBase target, HookPart part)
	{
		StartupOperationTiming.CountPatch(target);
		writer.Patch(target, part.Prefix, part.Postfix, null, part.Finalizer, null);
	}

	private static Harmony Writer(string id)
	{
		if (!Writers.TryGetValue(id, out Harmony value))
		{
			Writers.Add(id, value = new Harmony(id));
		}
		return value;
	}

	private static void Validate(string owner, MethodBase target)
	{
		if (string.IsNullOrWhiteSpace(owner) || owner.Length > 128)
		{
			throw new ArgumentException("native-hook-declaration-invalid owner");
		}
		if (target == null)
		{
			throw new ArgumentNullException("target");
		}
		if (target.IsAbstract || target.ContainsGenericParameters)
		{
			throw new NotSupportedException("native-hook-target-declaration-invalid");
		}
	}

	private static string Signature(IReadOnlyList<HookPart> parts)
	{
		StringBuilder text = new StringBuilder();
		foreach (HookPart part in parts)
		{
			Add("pre", part.Prefix);
			Add("post", part.Postfix);
			Add("fin", part.Finalizer);
			text.Append('|');
		}
		return text.ToString();
		void Add(string phase, HarmonyMethod? method)
		{
			if (method != null)
			{
				text.Append(phase).Append(':').Append(method.method.DeclaringType?.FullName)
					.Append('.')
					.Append(method.method.Name)
					.Append('@')
					.Append(method.priority)
					.Append('<')
					.Append(string.Join(",", method.before ?? Array.Empty<string>()))
					.Append('>')
					.Append(string.Join(",", method.after ?? Array.Empty<string>()))
					.Append(';');
			}
		}
	}

	internal static string Name(MethodBase target)
	{
		return target.DeclaringType?.FullName + "." + target.Name;
	}
}
