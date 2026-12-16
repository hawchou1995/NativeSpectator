using System;
using System.Collections.Generic;
using HarmonyLib;

namespace ForgeCore;

internal sealed class LazyGroups<TGroup> where TGroup : struct, Enum
{
	private readonly string _modId;

	private readonly Func<Type, TGroup?> _groupOf;

	private readonly Action<TGroup, Type, Exception> _onFail;

	private readonly HashSet<TGroup> _on = new HashSet<TGroup>();

	private Dictionary<TGroup, List<Type>>? _types;

	private Harmony? _harmony;

	internal LazyGroups(string modId, Func<Type, TGroup?> groupOf, Action<TGroup, Type, Exception> onFail)
	{
		_modId = modId;
		_groupOf = groupOf;
		_onFail = onFail;
	}

	internal bool Has(TGroup group)
	{
		return _on.Contains(group);
	}

	internal bool Ensure(TGroup group)
	{
		if (!_on.Add(group))
		{
			return false;
		}
		if (_types == null)
		{
			_types = Scan();
		}
		bool result = true;
		if (_types.TryGetValue(group, out List<Type> value))
		{
			if (_harmony == null)
			{
				_harmony = new Harmony(_modId);
			}
			foreach (Type item in value)
			{
				try
				{
					_harmony.CreateClassProcessor(item).Patch();
				}
				catch (Exception arg)
				{
					result = false;
					_onFail(group, item, arg);
				}
			}
		}
		return result;
	}

	private Dictionary<TGroup, List<Type>> Scan()
	{
		Dictionary<TGroup, List<Type>> dictionary = new Dictionary<TGroup, List<Type>>();
		Type[] ownTypes = Patches.OwnTypes;
		foreach (Type type in ownTypes)
		{
			TGroup? val = _groupOf(type);
			if (val.HasValue)
			{
				TGroup valueOrDefault = val.GetValueOrDefault();
				if (!dictionary.TryGetValue(valueOrDefault, out var value))
				{
					value = (dictionary[valueOrDefault] = new List<Type>());
				}
				value.Add(type);
			}
		}
		return dictionary;
	}
}
