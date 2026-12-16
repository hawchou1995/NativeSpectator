using System;
using System.Collections.Generic;
using Player;
using UnityEngine;

namespace ForgeVisual;

public static class Persons
{
	private static readonly List<PersonHide> Holds = new List<PersonHide>();

	private static readonly Dictionary<IntPtr, (PlayerAgent Agent, int Count)> Switched = new Dictionary<IntPtr, (PlayerAgent, int)>();

	public static PersonHide Hide(PlayerAgent agent, string label, PersonHideOptions? options = null)
	{
		if (agent == null || agent.WasCollected)
		{
			throw new ArgumentNullException("agent");
		}
		return Add(new PersonHide(agent, null, Labelled(label), options ?? new PersonHideOptions()));
	}

	public static PersonHide Hide(Animator body, string label, PersonHideOptions? options = null)
	{
		if (body == null || body.WasCollected)
		{
			throw new ArgumentNullException("body");
		}
		return Add(new PersonHide(null, body.transform, Labelled(label), options ?? new PersonHideOptions()));
	}

	private static string Labelled(string label)
	{
		if (!string.IsNullOrEmpty(label))
		{
			return label;
		}
		throw new ArgumentException("A label is required.", "label");
	}

	private static PersonHide Add(PersonHide hold)
	{
		PlayerAgent agent = hold.Agent;
		string label = hold.Label;
		Holds.Add(hold);
		try
		{
			if (hold.Switched)
			{
				Switch(agent, 1);
			}
			hold.Refresh(Scene.Now);
		}
		catch (Exception ex)
		{
			Plugin.Logger.ErrorOnce("person-hide-failed", "Hiding a person for " + label + " failed: " + ex);
		}
		return hold;
	}

	private static void Switch(PlayerAgent agent, int by)
	{
		IntPtr pointer = agent.Pointer;
		Switched.TryGetValue(pointer, out (PlayerAgent, int) value);
		int num = value.Item2 + by;
		PlayerSyncModelData playerSyncModelData = (agent.WasCollected ? null : agent.PlayerSyncModel);
		if (num <= 0)
		{
			Switched.Remove(pointer);
			playerSyncModelData?.SetAllVisible(visible: true);
			return;
		}
		Switched[pointer] = (agent, num);
		if (value.Item2 == 0)
		{
			playerSyncModelData?.SetAllVisible(visible: false);
		}
	}

	internal static void Remove(PersonHide hold)
	{
		Holds.Remove(hold);
		try
		{
			if (hold.Switched)
			{
				Switch(hold.Agent, -1);
			}
		}
		catch (Exception ex)
		{
			Plugin.Logger.ErrorOnce("person-show-failed", "Showing a person for " + hold.Label + " failed: " + ex);
		}
	}

	internal static void Tick(float now)
	{
		for (int num = Holds.Count - 1; num >= 0; num--)
		{
			PersonHide personHide = Holds[num];
			try
			{
				personHide.Ghost();
			}
			catch (Exception ex)
			{
				Plugin.Logger.ErrorOnce("person-ghost-failed", "Showing a look's ghost for " + personHide.Label + " failed: " + ex);
			}
			if (personHide.Due(now))
			{
				try
				{
					personHide.Refresh(now);
				}
				catch (Exception ex2)
				{
					Plugin.Logger.ErrorOnce("person-hide-failed", "Hiding a person for " + personHide.Label + " failed: " + ex2);
				}
			}
		}
	}

	internal static void Clear()
	{
		foreach (PersonHide hold in Holds)
		{
			hold.Forget();
		}
		Holds.Clear();
		foreach (var value in Switched.Values)
		{
			PlayerAgent item = value.Agent;
			if (item != null && !item.WasCollected && item.PlayerSyncModel != null)
			{
				item.PlayerSyncModel.SetAllVisible(visible: true);
			}
		}
		Switched.Clear();
	}
}
