using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace ForgeCore;

public static class NetBody
{
	public static byte[] Of<T>(in T value) where T : unmanaged
	{
		byte[] array = new byte[Unsafe.SizeOf<T>()];
		MemoryMarshal.Write(array, ref Unsafe.AsRef(in value));
		return array;
	}

	public static bool TryRead<T>(ReadOnlySpan<byte> data, out T value) where T : unmanaged
	{
		if (data.Length != Unsafe.SizeOf<T>())
		{
			value = default(T);
			return false;
		}
		value = MemoryMarshal.Read<T>(data);
		return true;
	}
}
