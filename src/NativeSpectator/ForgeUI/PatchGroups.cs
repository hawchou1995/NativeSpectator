using System;
using ForgeCore;

namespace ForgeUI;

internal static class PatchGroups
{
	private static readonly LazyGroups<PatchGroup> Groups = Patches.Groups("HawChow.NativeSpectator.Core", delegate(Type type)
	{
		object[] customAttributes = type.GetCustomAttributes(typeof(PatchGroupAttribute), inherit: false);
		return (customAttributes == null || customAttributes.Length <= 0) ? null : new PatchGroup?(((PatchGroupAttribute)customAttributes[0]).Group);
	}, delegate(PatchGroup group, Type type, Exception error)
	{
		Plugin.Error("ui-hooks-could-not-be-put-feature", "Hooks of " + group.ToString() + " (" + type.Name + ") could not be put on; the feature stays unhooked: " + error);
	});

	internal static bool Has(PatchGroup group)
	{
		return Groups.Has(group);
	}

	internal static void Ensure(PatchGroup group)
	{
		if (!Groups.Ensure(group))
		{
			return;
		}
		try
		{
			Subscribe(group);
		}
		catch (Exception ex)
		{
			Plugin.Error("ui-hooks-could-not-be-set-up", "Hooks of " + group.ToString() + " could not be set up; the feature stays unhooked: " + ex);
		}
	}

	private static void Subscribe(PatchGroup group)
	{
		switch (group)
		{
		case PatchGroup.Objectives:
			GameObjectives.Subscribe();
			UIKit.ObjectivesReading.ReadInFull();
			break;
		case PatchGroup.Inventory:
			UIKit.InventoryReading.ReadInFull();
			Ensure(PatchGroup.ListCalls);
			break;
		case PatchGroup.GearNames:
			Ensure(PatchGroup.ListCalls);
			break;
		case PatchGroup.Intel:
			GameWardenIntel.Subscribe();
			break;
		case PatchGroup.GearIcons:
			GearIcons.FollowBuilds();
			break;
		}
	}
}
