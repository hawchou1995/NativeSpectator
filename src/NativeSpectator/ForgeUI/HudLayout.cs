using System;
using System.Collections.Generic;

namespace ForgeUI;

internal sealed class HudLayout
{
	public const string GameWeaponList = "game/weapon list";

	public const string GameVitals = "game/vitals";

	private const int MaxSteps = 32;

	private readonly List<LayoutEntry> _entries = new List<LayoutEntry>();

	private readonly List<LayoutEntry> _order = new List<LayoutEntry>();

	private readonly List<LayoutEntry> _row = new List<LayoutEntry>();

	private readonly List<HudBox> _occupied = new List<HudBox>();

	private readonly float[] _cursor = new float[Enum.GetValues(typeof(HudRegion)).Length];

	private readonly LayoutEntry?[] _slotHolder = new LayoutEntry[Enum.GetValues(typeof(HudRegion)).Length];

	private bool _orderDirty = true;

	private int _run;

	public IReadOnlyList<LayoutEntry> Entries => _entries;

	public void Add(LayoutEntry entry)
	{
		_entries.Add(entry);
		_orderDirty = true;
	}

	public void Remove(LayoutEntry entry)
	{
		if (_entries.Remove(entry))
		{
			_orderDirty = true;
		}
	}

	public void Reorder()
	{
		_orderDirty = true;
	}

	public void Run(in HudScene scene)
	{
		if (_orderDirty)
		{
			Sort();
		}
		_run++;
		_occupied.Clear();
		HudBox? weaponList = scene.WeaponList;
		if (weaponList.HasValue)
		{
			HudBox valueOrDefault = weaponList.GetValueOrDefault();
			if (!scene.WeaponListFree)
			{
				_occupied.Add(valueOrDefault);
			}
		}
		weaponList = scene.Vitals;
		if (weaponList.HasValue)
		{
			HudBox valueOrDefault2 = weaponList.GetValueOrDefault();
			if (!scene.VitalsFree)
			{
				_occupied.Add(valueOrDefault2);
			}
		}
		for (int i = 0; i < _cursor.Length; i++)
		{
			_cursor[i] = float.NaN;
			_slotHolder[i] = null;
		}
		LayoutEntry layoutEntry = null;
		if (scene.WeaponListFree)
		{
			foreach (LayoutEntry item in _order)
			{
				if (item.WeaponListStandIn && item.Visible && item.Slot.Region != 0)
				{
					layoutEntry = item;
					break;
				}
			}
		}
		foreach (LayoutEntry item2 in _order)
		{
			if (layoutEntry == null || item2.Slot.Region != 0)
			{
				Place(item2, in scene, item2.Slot.Region);
			}
		}
		if (layoutEntry == null)
		{
			return;
		}
		HudRegion home = ((layoutEntry.State == LayoutState.Placed) ? layoutEntry.Slot.Region : HudRegion.WeaponList);
		foreach (LayoutEntry item3 in _order)
		{
			if (item3.Slot.Region == HudRegion.WeaponList)
			{
				Place(item3, in scene, home);
			}
		}
	}

	private void Sort()
	{
		_order.Clear();
		_order.AddRange(_entries);
		_order.Sort((LayoutEntry a, LayoutEntry b) => (a.Slot.Priority == b.Slot.Priority) ? string.CompareOrdinal(a.Id, b.Id) : b.Slot.Priority.CompareTo(a.Slot.Priority));
		_orderDirty = false;
	}

	private void Place(LayoutEntry entry, in HudScene scene, HudRegion home)
	{
		if (entry.Run == _run)
		{
			return;
		}
		entry.Run = _run;
		entry.Home = home;
		if (!entry.Visible)
		{
			entry.State = LayoutState.Hidden;
			return;
		}
		RegionFrame? regionFrame = HudRegions.Frame(home, in scene);
		if (regionFrame.HasValue)
		{
			RegionFrame frame = regionFrame.GetValueOrDefault();
			HudBox box2;
			if (home == HudRegion.World)
			{
				entry.State = LayoutState.Free;
				entry.RootX = frame.X;
				entry.RootY = frame.Y;
				entry.Box = new HudBox(frame.X, frame.Y, frame.X, frame.Y);
			}
			else if (frame.FlowY == 0)
			{
				if (_slotHolder[(uint)home] != null)
				{
					Collapse(entry);
					return;
				}
				HudBox box = HudRegions.Box(frame.X, frame.Y, frame.FlowX, 0, entry.Width, entry.Height);
				if (Blocker(box) >= 0)
				{
					Collapse(entry);
					return;
				}
				_slotHolder[(uint)home] = entry;
				Accept(entry, box);
			}
			else if (entry.Slot.Row != 0)
			{
				PlaceRow(entry, in frame, home);
			}
			else if (!Find((int)home, in frame, entry.Width, entry.Height, entry.Slot.Space, out box2))
			{
				Collapse(entry);
			}
			else
			{
				Accept(entry, box2);
			}
		}
		else
		{
			entry.State = LayoutState.Unavailable;
		}
	}

	private void PlaceRow(LayoutEntry first, in RegionFrame frame, HudRegion home)
	{
		_row.Clear();
		float num = 0f;
		float num2 = 0f;
		float num3 = 0f;
		foreach (LayoutEntry item in _order)
		{
			if (item.Slot.Region != first.Slot.Region || item.Slot.Row != first.Slot.Row || !item.Visible)
			{
				continue;
			}
			if (item != first)
			{
				if (item.Run == _run)
				{
					continue;
				}
				item.Run = _run;
				item.Home = home;
			}
			num += ((_row.Count > 0) ? 12f : 0f) + item.Width;
			num2 = Math.Max(num2, item.Height);
			num3 = Math.Max(num3, item.Slot.Space);
			_row.Add(item);
		}
		if (!Find((int)home, in frame, num, num2, num3, out var box))
		{
			foreach (LayoutEntry item2 in _row)
			{
				Collapse(item2);
			}
			return;
		}
		float num4 = ((frame.FlowX < 0) ? box.Right : box.Left);
		foreach (LayoutEntry item3 in _row)
		{
			float width = item3.Width;
			float height = item3.Height;
			float num5 = ((frame.FlowX < 0) ? (num4 - width) : num4);
			float num6 = ((frame.FlowY < 0) ? (box.Top - height) : box.Bottom);
			Accept(item3, new HudBox(num5, num6, num5 + width, num6 + height));
			num4 = ((frame.FlowX < 0) ? (num5 - 12f) : (num5 + width + 12f));
		}
	}

	private bool Find(int index, in RegionFrame frame, float width, float height, float space, out HudBox box)
	{
		float y = (float.IsNaN(_cursor[index]) ? frame.Y : _cursor[index]) + ((frame.FlowY < 0) ? (0f - space) : space);
		for (int i = 0; i < 32; i++)
		{
			box = HudRegions.Box(frame.X, y, frame.FlowX, frame.FlowY, width, height);
			if ((frame.FlowY < 0) ? (box.Bottom < frame.Limit) : (box.Top > frame.Limit))
			{
				return false;
			}
			int num = Blocker(box);
			if (num < 0)
			{
				_cursor[index] = ((frame.FlowY < 0) ? (box.Bottom - 12f) : (box.Top + 12f));
				return true;
			}
			HudBox hudBox = _occupied[num];
			y = ((frame.FlowY < 0) ? (hudBox.Bottom - 12f - space) : (hudBox.Top + 12f + space));
		}
		box = default(HudBox);
		return false;
	}

	private int Blocker(HudBox box)
	{
		if (box.Width <= 0f || box.Height <= 0f)
		{
			return -1;
		}
		for (int i = 0; i < _occupied.Count; i++)
		{
			if (_occupied[i].Overlaps(box))
			{
				return i;
			}
		}
		return -1;
	}

	private void Accept(LayoutEntry entry, HudBox box)
	{
		(int X, int Y) tuple = HudRegions.Flow(entry.Slot.Region);
		int item = tuple.X;
		int item2 = tuple.Y;
		(float X, float Y) tuple2 = HudRegions.Root(box, item, item2);
		float item3 = tuple2.X;
		float item4 = tuple2.Y;
		entry.State = LayoutState.Placed;
		entry.RootX = item3;
		entry.RootY = item4;
		entry.Box = box;
		if (box.Width > 0f && box.Height > 0f)
		{
			_occupied.Add(box);
		}
	}

	private static void Collapse(LayoutEntry entry)
	{
		entry.State = LayoutState.Collapsed;
	}
}
