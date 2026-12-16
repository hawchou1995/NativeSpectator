using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;
using Il2CppInterop.Runtime;
using Il2CppInterop.Runtime.InteropTypes;
using Il2CppSystem;
using UnityEngine;

namespace ForgeCore;

public static class NativeObjects
{
	private static class CachedPtr
	{
		internal static readonly int Offset = FieldOffset<UnityEngine.Object>("m_CachedPtr");
	}

	private sealed class NativeIdentity : IEqualityComparer<Il2CppObjectBase>
	{
		public bool Equals(Il2CppObjectBase? x, Il2CppObjectBase? y)
		{
			return Same(x, y);
		}

		public int GetHashCode(Il2CppObjectBase obj)
		{
			return obj.Pointer.GetHashCode();
		}
	}

	public static IEqualityComparer<Il2CppObjectBase> Identity { get; } = new NativeIdentity();

	public static bool Gone([NotNullWhen(false)] UnityEngine.Object? target)
	{
		if ((object)target != null && !target.WasCollected)
		{
			return target.m_CachedPtr == System.IntPtr.Zero;
		}
		return true;
	}

	public static bool GoneAt(System.IntPtr pointer)
	{
		if (!(pointer == System.IntPtr.Zero))
		{
			return Marshal.ReadIntPtr(pointer, CachedPtr.Offset) == System.IntPtr.Zero;
		}
		return true;
	}

	public static bool Is<T>([NotNullWhen(true)] Il2CppObjectBase? target) where T : Il2CppObjectBase
	{
		if (target != null && target.Pointer != System.IntPtr.Zero)
		{
			return IL2CPP.il2cpp_class_is_assignable_from(Il2CppClassPointerStore<T>.NativeClassPtr, IL2CPP.il2cpp_object_get_class(target.Pointer));
		}
		return false;
	}

	public static bool Same(Il2CppObjectBase? a, Il2CppObjectBase? b)
	{
		if (a != b)
		{
			if (a != null && b != null)
			{
				return a.Pointer == b.Pointer;
			}
			return false;
		}
		return true;
	}

	public static int FieldOffset<T>(string name) where T : Il2CppObjectBase
	{
		System.IntPtr il2CppField = IL2CPP.GetIl2CppField(Il2CppClassPointerStore<T>.NativeClassPtr, name);
		if (il2CppField == System.IntPtr.Zero)
		{
			throw new System.MissingFieldException(typeof(T).Name, name);
		}
		return checked((int)IL2CPP.il2cpp_field_get_offset(il2CppField));
	}

	public static System.IntPtr Zeroed<T>() where T : Il2CppSystem.ValueType
	{
		return IL2CPP.il2cpp_object_new(Il2CppClassPointerStore<T>.NativeClassPtr);
	}
}
