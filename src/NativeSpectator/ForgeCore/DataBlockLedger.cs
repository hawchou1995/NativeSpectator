using System;
using System.Collections.Generic;
using System.Linq;

namespace ForgeCore;

internal sealed class DataBlockLedger
{
	internal readonly record struct Row(string Mod, string Name, Type Table, object Value);

	internal static readonly DataBlockLedger Shared = new DataBlockLedger();

	private readonly Dictionary<(string Table, uint Id), Row> _owners = new Dictionary<(string, uint), Row>();

	internal IEnumerable<(uint Id, Row Row)> Rows => _owners.Select(pair => (pair.Key.Id, pair.Value));

	internal DataBlockResult Decide(string table, uint id, string modId, string name, string? existingName)
	{
		if (id == 0)
		{
			throw new ArgumentOutOfRangeException("id", "Data block ID 0 is never valid.");
		}
		if (string.IsNullOrEmpty(name))
		{
			throw new ArgumentException("Name the data block.", "name");
		}
		if (existingName == null)
		{
			return DataBlockResult.Free;
		}
		if (!_owners.TryGetValue((table, id), out var value) || !(value.Mod == modId) || !(value.Name == name) || !(existingName == name))
		{
			return DataBlockResult.Conflict;
		}
		return DataBlockResult.AlreadyAdded;
	}

	internal void Owns(Type table, uint id, string modId, string name, object value)
	{
		_owners[(table.Name, id)] = new Row(modId, name, table, value);
	}

	internal void Forget(Type table, uint id)
	{
		_owners.Remove((table.Name, id));
	}

	internal bool TryGet(Type table, uint id, out Row row)
	{
		return _owners.TryGetValue((table.Name, id), out row);
	}

	internal string? OwnerOf(string table, uint id)
	{
		if (!_owners.TryGetValue((table, id), out var value))
		{
			return null;
		}
		return value.Mod;
	}
}
