using System.Collections.Generic;
using Player;
using UnityEngine;

namespace ForgeVisual;

public sealed class HeldMirror
{
	private const int Keep = 4;

	private readonly PlayerAgent? _agent;

	private readonly Transform? _socket;

	private readonly bool _local;

	private readonly int _layer;

	private readonly string _label;

	private readonly List<HeldCopy> _copies = new List<HeldCopy>();

	private HeldCopy? _current;

	private Transform? _source;

	private bool _shadowOnly;

	private float _scale = 1f;

	public bool Shown
	{
		get
		{
			if (_current != null)
			{
				return _current.Shown;
			}
			return false;
		}
	}

	internal HeldMirror(PlayerAgent? agent, Transform? socket, int layer, string label)
	{
		_agent = agent;
		_socket = socket;
		_local = agent != null && BodyConvert.IsLocal(agent);
		_layer = layer;
		_label = label;
	}

	public void Refresh()
	{
		if (_agent == null)
		{
			ItemEquippable itemEquippable = ((_socket != null && !_socket.WasCollected) ? _socket.GetComponentInChildren<ItemEquippable>(includeInactive: false) : null);
			Select(itemEquippable);
			_source = ((itemEquippable != null) ? itemEquippable.transform : null);
			return;
		}
		PlayerInventoryBase playerInventoryBase = ((!_agent.WasCollected) ? _agent.Inventory : null);
		InventorySlot inventorySlot = ((playerInventoryBase != null) ? playerInventoryBase.WieldedSlot : InventorySlot.None);
		bool flag = ((inventorySlot == InventorySlot.None || inventorySlot == InventorySlot.InLevelCarry) ? true : false);
		ItemEquippable itemEquippable2 = ((flag || playerInventoryBase == null) ? null : playerInventoryBase.WieldedItem);
		if (itemEquippable2 != null && itemEquippable2.WasCollected)
		{
			itemEquippable2 = null;
		}
		Select(itemEquippable2);
		if (itemEquippable2 == null)
		{
			_source = null;
			return;
		}
		PlayerSyncModelData playerSyncModelData = (_local ? _agent.PlayerSyncModel : null);
		Transform transform = ((!_local) ? itemEquippable2.transform : ((playerSyncModelData != null) ? playerSyncModelData.ItemAlign : null));
		if (transform == null)
		{
			Plugin.Logger.ErrorOnce("visual-held-copy-players-third-person-body", "ForgeVisual held copy " + _label + ": the player's third-person body has no item align; the hand holds nothing.");
		}
		_source = transform;
	}

	private void Select(ItemEquippable? item)
	{
		if (_current != null && (item == null || _current.SourceId != item.GetInstanceID()))
		{
			_current.Show(on: false);
			_current = null;
		}
		if (item == null)
		{
			return;
		}
		GunMount gunMount = GunMount.Of(item.GearPartHolder);
		for (int num = _copies.Count - 1; num >= 0; num--)
		{
			if (_copies[num].SourceId == item.GetInstanceID() && _copies[num].Mount != gunMount)
			{
				if (_current == _copies[num])
				{
					_current = null;
				}
				_copies[num].Destroy();
				_copies.RemoveAt(num);
			}
		}
		if (_current != null)
		{
			return;
		}
		for (int i = 0; i < _copies.Count; i++)
		{
			if (_copies[i].SourceId == item.GetInstanceID())
			{
				Use(_copies[i]);
				return;
			}
		}
		HeldCopy heldCopy = HeldCopy.Build(item, gunMount, _layer, !_local, _label);
		if (heldCopy != null)
		{
			if (_copies.Count >= 4)
			{
				_copies[0].Destroy();
				_copies.RemoveAt(0);
			}
			_copies.Add(heldCopy);
			Use(heldCopy);
		}
	}

	private void Use(HeldCopy copy)
	{
		if (!copy.Failed)
		{
			_current = copy;
			copy.ShadowOnly(_shadowOnly);
			copy.Resize(_scale);
		}
	}

	public void Place(PoseCopy copy, Transform bodyHand, Transform modelHand)
	{
		if (_current == null)
		{
			return;
		}
		if (_source == null || _source.WasCollected)
		{
			_current.Show(on: false);
			return;
		}
		float scale = copy.Scale;
		if (scale != _scale)
		{
			_scale = scale;
			_current.Resize(scale);
		}
		_current.Place(copy.CarriesHeld, copy.Turn, _source, bodyHand, modelHand, scale);
		_current.Show(on: true);
	}

	public void Hide()
	{
		_current?.Show(on: false);
	}

	public void ShadowOnly(bool on)
	{
		_shadowOnly = on;
		_current?.ShadowOnly(on);
	}

	public bool TryMuzzle(out Vector3 muzzle)
	{
		muzzle = default(Vector3);
		if (_current == null || !_current.Shown)
		{
			return false;
		}
		muzzle = _current.Muzzle;
		return true;
	}

	public void Destroy()
	{
		for (int i = 0; i < _copies.Count; i++)
		{
			_copies[i].Destroy();
		}
		_copies.Clear();
		_current = null;
		_source = null;
	}
}
