using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace ForgeCore;

public sealed class NetTable<TKey, TRow> where TKey : unmanaged, IEquatable<TKey> where TRow : unmanaged
{
	private readonly NetByteTable<TKey> _table;

	private readonly Dictionary<TKey, TRow> _rows = new Dictionary<TKey, TRow>();

	public IReadOnlyDictionary<TKey, TRow> Rows => _rows;

	public event Action<TKey, TRow, bool>? Changed;

	internal NetTable(NetChannel channel, string name)
	{
		_table = new NetByteTable<TKey>(channel, name, Unsafe.SizeOf<TRow>(), 1048576, NetFormat.LayoutOf<TRow>());
		_table.Changed += delegate(TKey key, byte[]? bytes)
		{
			TRow val = ((bytes == null) ? default(TRow) : MemoryMarshal.Read<TRow>(bytes));
			if (bytes == null)
			{
				_rows.Remove(key);
			}
			else
			{
				_rows[key] = val;
			}
			this.Changed?.Invoke(key, val, bytes != null);
		};
	}

	public bool TryGet(TKey key, out TRow row)
	{
		return _rows.TryGetValue(key, out row);
	}

	public void Set(TKey key, TRow row)
	{
		_table.Set(key, MemoryMarshal.AsBytes(MemoryMarshal.CreateReadOnlySpan(ref row, 1)));
	}

	public bool Refresh(TKey key, TRow row)
	{
		if (!_table.Refresh(key, MemoryMarshal.AsBytes(MemoryMarshal.CreateReadOnlySpan(ref row, 1))))
		{
			return false;
		}
		_rows[key] = row;
		return true;
	}

	public bool Remove(TKey key)
	{
		return _table.Remove(key);
	}

	public void Clear()
	{
		_table.Clear();
	}
}
