using System;

namespace ForgeCore;

public sealed class ModifierTable
{
	private readonly ModifierInstance _table;

	public IntPtr Pointer { get; }

	public bool IsLive => _table.Pointer == Pointer;

	internal ModifierTable(ModifierInstance table)
	{
		_table = table;
		Pointer = table.Pointer;
	}

	public bool Holds(uint id)
	{
		if (!IsLive)
		{
			throw new InvalidOperationException("The game's modifier table was replaced.");
		}
		return (_table.m_idToModificationInstanceValue ?? throw new InvalidOperationException("The game's modifier table is unavailable.")).ContainsKey(id);
	}
}
