using System;
using Agents;
using Il2CppSystem.Collections.Generic;

namespace ForgeCore;

public static class AgentModifiers
{
	public static bool Ready => AgentModifierManager.Current != null;

	private static bool Synced => AgentModifierManager.Current?.m_modificationPacket != null;

	public static uint Add(Agent agent, AgentModifier modifier, float amount)
	{
		if (agent == null)
		{
			throw new ArgumentNullException("agent");
		}
		uint result = (Synced ? AgentModifierManager.AddSyncedModifierValue(agent, modifier, amount) : AgentModifierManager.AddModifierValue(agent, modifier, amount));
		AgentModifierManager.ApplyModifier(agent, modifier, 1f);
		return result;
	}

	public static ModifierTable? TableOf(Agent agent)
	{
		if (!AgentModifierManager.TryGetModifierInstance(agent, out var modifierInstance) || modifierInstance == null || !(modifierInstance.Pointer != IntPtr.Zero))
		{
			return null;
		}
		return new ModifierTable(modifierInstance);
	}

	public static bool TryRead(Agent agent, uint id, AgentModifier modifier, out ModifierReading reading)
	{
		reading = default(ModifierReading);
		if (!AgentModifierManager.TryGetModifierInstance(agent, out var modifierInstance) || modifierInstance == null || modifierInstance.Pointer == IntPtr.Zero)
		{
			return false;
		}
		Dictionary<uint, ValueModification> dictionary = modifierInstance.m_idToModificationInstanceValue ?? throw new InvalidOperationException("The game's modifier table is unavailable.");
		if (!dictionary.ContainsKey(id))
		{
			return false;
		}
		ValueModification valueModification = dictionary[id];
		if (valueModification.Modifier != modifier || valueModification.DeltaPerSec != 0f)
		{
			throw new InvalidOperationException("The game's modifier entry " + id + " is not the contribution that was added.");
		}
		reading = new ModifierReading(valueModification.OriginalValue, valueModification.CachedValue, valueModification.TimeStamp);
		return true;
	}

	public static bool TryTotal(Agent agent, AgentModifier modifier, out float total)
	{
		total = 0f;
		if (!AgentModifierManager.TryGetModifierInstance(agent, out var modifierInstance) || modifierInstance == null || modifierInstance.Pointer == IntPtr.Zero)
		{
			return false;
		}
		Dictionary<uint, ValueModification>.Enumerator enumerator = (modifierInstance.m_idToModificationInstanceValue ?? throw new InvalidOperationException("The game's modifier table is unavailable.")).GetEnumerator();
		while (enumerator.MoveNext())
		{
			ValueModification value = enumerator.Current.Value;
			if (value.Modifier == modifier && value.DeltaPerSec == 0f)
			{
				total += value.CachedValue;
			}
		}
		return true;
	}

	public static void Clear(uint id)
	{
		if (Synced)
		{
			AgentModifierManager.ClearSyncedModifierChange(id);
		}
		else
		{
			AgentModifierManager.ClearModifierChange(id);
		}
	}
}
