using System;
using AIGraph;
using Player;
using SNetwork;
using UnityEngine;

namespace ForgeCore;

public static class Items
{
	private static Action<pItemSpawnData, ItemReplicator>? _spawned;

	public static event Action<pItemSpawnData, ItemReplicator>? Spawned
	{
		add
		{
			_spawned = (Action<pItemSpawnData, ItemReplicator>)Delegate.Combine(_spawned, value);
		}
		remove
		{
			_spawned = (Action<pItemSpawnData, ItemReplicator>)Delegate.Remove(_spawned, value);
		}
	}

	internal static void RaiseSpawned(pItemSpawnData data, ItemReplicator replicator)
	{
		Plugin.Logger.RaiseEach(_spawned, data, replicator, "core-items-spawned-handler-failed", "Items.Spawned");
	}

	public static ItemReplicator? Spawn(uint itemId, InventorySlot slot, pItemData_Custom? custom, ItemMode mode, Vector3 position, Quaternion rotation, AIG_CourseNode node, out ItemSpawnRefusal refusal)
	{
		if (node == null)
		{
			throw new ArgumentNullException("node");
		}
		SNet_ReplicationManager_Item sNet_ReplicationManager_Item = ItemReplicationManager.Current?.m_SNetReplicationManager_Item;
		if (!ItemSpawnManager.ReadyToSpawnItems || sNet_ReplicationManager_Item == null || sNet_ReplicationManager_Item.WasCollected)
		{
			refusal = ItemSpawnRefusal.NotReady;
			return null;
		}
		if (!ItemSpawnManager.ItemHasMode(itemId, mode))
		{
			refusal = ItemSpawnRefusal.ModeMissing;
			return null;
		}
		pCourseNode originCourseNode = default(pCourseNode);
		originCourseNode.Set(node);
		pItemData pItemData = default(pItemData);
		pItemData.itemID_gearCRC = itemId;
		pItemData.slot = slot;
		pItemData.originLayer = node.LayerType;
		pItemData.originCourseNode = originCourseNode;
		pItemData data = pItemData;
		if (custom.HasValue)
		{
			pItemData_Custom valueOrDefault = custom.GetValueOrDefault();
			data.custom = valueOrDefault;
		}
		sNet_ReplicationManager_Item.m_internalSpawnCallbackReturnReplicator = null;
		ItemReplicationManager.SpawnItem(data, null, mode, position, rotation, node, null);
		ItemReplicator internalSpawnCallbackReturnReplicator = sNet_ReplicationManager_Item.m_internalSpawnCallbackReturnReplicator;
		refusal = ((internalSpawnCallbackReturnReplicator == null || internalSpawnCallbackReturnReplicator.WasCollected) ? ItemSpawnRefusal.ResultUnavailable : ItemSpawnRefusal.None);
		if (refusal != 0)
		{
			return null;
		}
		return internalSpawnCallbackReturnReplicator;
	}

	public static void Despawn(IReplicator replicator)
	{
		ItemReplicationManager.DeSpawn(replicator);
	}
}
