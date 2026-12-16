using System;
using System.Runtime.InteropServices;
using Il2CppInterop.Runtime;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using Il2CppInterop.Runtime.Runtime;
using UnityEngine;

namespace ForgeAudio;

internal static class ClipUpload
{
	internal static AudioFailure? Failure;

	internal static void Initialize()
	{
		Failure = null;
		try
		{
			IntPtr nativeClassPtr = Il2CppClassPointerStore<AudioClip>.NativeClassPtr;
			RequireNativeMethod(nativeClassPtr, "Create", 7u);
			RequireNativeMethod(nativeClassPtr, "Construct_Internal", 0u);
			RequireNativeMethod(nativeClassPtr, "CreateUserSound", 5u);
			if (IL2CPP.il2cpp_resolve_icall("UnityEngine.AudioClip::SetData") == IntPtr.Zero)
			{
				throw new MissingMethodException("Native UnityEngine.AudioClip::SetData icall is unavailable.");
			}
		}
		catch (Exception ex)
		{
			Failure = new AudioFailure(AudioError.DecodeFailed, "PCM upload unavailable at startup: " + ex);
			AudioLog.Report(Failure.Value);
		}
	}

	private unsafe static void RequireNativeMethod(IntPtr klass, string name, uint parameters)
	{
		IntPtr iter = IntPtr.Zero;
		IntPtr intPtr;
		while (klass != IntPtr.Zero && (intPtr = IL2CPP.il2cpp_class_get_methods(klass, ref iter)) != IntPtr.Zero)
		{
			if (Marshal.PtrToStringAnsi(IL2CPP.il2cpp_method_get_name(intPtr)) == name && IL2CPP.il2cpp_method_get_param_count(intPtr) == parameters && UnityVersionHandler.Wrap((Il2CppMethodInfo*)(void*)intPtr).MethodPointer != IntPtr.Zero)
			{
				return;
			}
		}
		throw new MissingMethodException("Native AudioClip." + name + "/" + parameters + " is unavailable.");
	}

	internal static void SetData(AudioClip clip, DecodedAudio audio)
	{
		Il2CppStructArray<float> il2CppStructArray = new Il2CppStructArray<float>(audio.Samples);
		if (!AudioClip.SetData(clip, il2CppStructArray, audio.Frames, 0))
		{
			throw new InvalidOperationException("Unity refused decoded PCM.");
		}
		GC.KeepAlive(il2CppStructArray);
	}
}
