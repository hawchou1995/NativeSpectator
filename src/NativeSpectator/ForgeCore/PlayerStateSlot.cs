using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace ForgeCore;

public sealed class PlayerStateSlot<T> where T : unmanaged
{
	private readonly NetLobbyValue _row;

	private readonly NetNode _node;

	private readonly Dictionary<ulong, (T Value, float Start)> _values = new Dictionary<ulong, (T, float)>();

	private readonly ModLog _log;

	private T _own;

	private float _ownStart;

	private static readonly (int At, int Size)[] FloatFields = FloatsOf();

	public event Action<ulong, bool>? Changed;

	internal PlayerStateSlot(NetLobbyValue row, NetNode node, ModLog log)
	{
		_row = row;
		_node = node;
		_log = log;
		row.Fresh = Frame;
		row.Changed += Received;
	}

	public void Publish(T value, float start)
	{
		if (_row.Local == null || start != _ownStart || !BytesOf(ref value).SequenceEqual(BytesOf(ref _own)))
		{
			_own = value;
			_ownStart = start;
			_row.Keep(Frame());
		}
	}

	private static ReadOnlySpan<byte> BytesOf(ref T value)
	{
		return MemoryMarshal.AsBytes(MemoryMarshal.CreateReadOnlySpan(ref value, 1));
	}

	public void Clear()
	{
		_row.Set(null);
	}

	public bool TryGet(ulong player, out T value, out float start)
	{
		if (player == _node.Local)
		{
			value = _own;
			start = _ownStart;
			return _row.Local != null;
		}
		if (_values.TryGetValue(player, out (T, float) value2))
		{
			(value, start) = value2;
			return true;
		}
		value = default(T);
		start = 0f;
		return false;
	}

	private byte[] Frame()
	{
		byte[] array = new byte[4 + Unsafe.SizeOf<T>()];
		BitConverter.TryWriteBytes(array.AsSpan(0), _node.Clock() - _ownStart);
		MemoryMarshal.Write(array.AsSpan(4), ref _own);
		return array;
	}

	private void Received(ulong sender)
	{
		if (!_row.TryGet(sender, out byte[] value))
		{
			if (_values.Remove(sender))
			{
				this.Changed?.Invoke(sender, arg2: false);
			}
		}
		else if (value.Length != 4 + Unsafe.SizeOf<T>())
		{
			Net.Drop("net-state-size");
			_log.ErrorOnce("net-state-size", "A player state of " + _log.ModId + " came with " + value.Length + " bytes; it was dropped.");
		}
		else
		{
			float num = BitConverter.ToSingle(value, 0);
			T val = MemoryMarshal.Read<T>(value.AsSpan(4));
			if (!float.IsFinite(num) || num < 0f || !Finite(val))
			{
				Net.Drop("net-state-invalid");
				_log.ErrorOnce("net-state-invalid", "A player state of " + _log.ModId + " carried an impossible time or number; it was dropped.");
			}
			else
			{
				_values[sender] = (val, _row.ArrivedAt(sender) - num);
				this.Changed?.Invoke(sender, arg2: true);
			}
		}
	}

	private static (int At, int Size)[] FloatsOf()
	{
		List<(int, int)> list = new List<(int, int)>();
		FieldInfo[] fields = typeof(T).GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
		foreach (FieldInfo fieldInfo in fields)
		{
			bool flag = fieldInfo.FieldType == typeof(float);
			if (flag || !(fieldInfo.FieldType != typeof(double)))
			{
				object obj = default(T);
				fieldInfo.SetValue(obj, flag ? ((object)BitConverter.Int32BitsToSingle(16843009)) : ((object)BitConverter.Int64BitsToDouble(72340172838076673L)));
				T value = (T)obj;
				ReadOnlySpan<byte> readOnlySpan = BytesOf(ref value);
				int j;
				for (j = 0; readOnlySpan[j] == 0; j++)
				{
				}
				list.Add((j, flag ? 4 : 8));
			}
		}
		return list.ToArray();
	}

	private static bool Finite(T value)
	{
		ReadOnlySpan<byte> readOnlySpan = BytesOf(ref value);
		(int, int)[] floatFields = FloatFields;
		for (int i = 0; i < floatFields.Length; i++)
		{
			(int, int) tuple = floatFields[i];
			var (start, _) = tuple;
			if ((tuple.Item2 == 4) ? (!float.IsFinite(BitConverter.ToSingle(readOnlySpan.Slice(start)))) : (!double.IsFinite(BitConverter.ToDouble(readOnlySpan.Slice(start)))))
			{
				return false;
			}
		}
		return true;
	}
}
