using System;
using System.Runtime.InteropServices;
using Il2CppInterop.Runtime;
using Il2CppInterop.Runtime.InteropTypes;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using UnityEngine;

namespace ForgeCore;

public static class Il2CppArrays
{
	public unsafe static T[] ToManaged<T>(Il2CppStructArray<T> source) where T : unmanaged
	{
		int length = source.Length;
		T[] array = new T[length];
		if (length > 0)
		{
			new ReadOnlySpan<T>((void*)IntPtr.Add(source.Pointer, 4 * IntPtr.Size), length).CopyTo(array);
		}
		return array;
	}

	public unsafe static Il2CppStructArray<T> ToGame<T>(T[] source) where T : unmanaged
	{
		Il2CppStructArray<T> il2CppStructArray = new Il2CppStructArray<T>(source.Length);
		if (source.Length != 0)
		{
			source.AsSpan().CopyTo(new Span<T>((void*)IntPtr.Add(il2CppStructArray.Pointer, 4 * IntPtr.Size), source.Length));
		}
		return il2CppStructArray;
	}

	public unsafe static void Overwrite<T, S>(Il2CppStructArray<T> target, S[] source) where T : unmanaged where S : unmanaged
	{
		Span<byte> span = MemoryMarshal.AsBytes(source.AsSpan());
		if (span.Length != target.Length * sizeof(T))
		{
			throw new ArgumentException($"{span.Length} bytes do not fill {target.Length} elements of {sizeof(T)} bytes");
		}
		span.CopyTo(new Span<byte>((void*)IntPtr.Add(target.Pointer, 4 * IntPtr.Size), span.Length));
	}

	public static void Store<T>(Il2CppReferenceArray<T> array, int index, T? value) where T : Il2CppObjectBase
	{
		if ((uint)index >= (uint)array.Length)
		{
			throw new ArgumentOutOfRangeException("index");
		}
		IL2CPP.il2cpp_gc_wbarrier_set_field(array.Pointer, array.Pointer + (4 + index) * IntPtr.Size, value?.Pointer ?? IntPtr.Zero);
	}

	public static Il2CppReferenceArray<T> ToGameReferences<T>(T?[] source) where T : Il2CppObjectBase
	{
		Il2CppReferenceArray<T> il2CppReferenceArray = new Il2CppReferenceArray<T>(source.Length);
		for (int i = 0; i < source.Length; i++)
		{
			Store(il2CppReferenceArray, i, source[i]);
		}
		return il2CppReferenceArray;
	}

	public unsafe static void Upload(Texture2D texture, Color32[] pixels)
	{
		fixed (Color32* ptr = pixels)
		{
			texture.LoadRawTextureData((IntPtr)ptr, pixels.Length * 4);
		}
	}
}
