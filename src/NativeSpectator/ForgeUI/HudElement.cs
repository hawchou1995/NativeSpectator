using System;
using System.Linq;
using ForgeCore;
using TMPro;
using UnityEngine;

namespace ForgeUI;

public sealed class HudElement
{
	private const float MeasureEvery = 0.25f;

	private const float CollectEvery = 1f;

	private Renderer[]? _renderers;

	private int _piecesSeen;

	private float _nextCollect;

	private GameObject? _root;

	private PUI_Inventory? _builtFor;

	private PUI_Inventory? _failedFor;

	private float _nextDrawn;

	private UITexts? _texts;

	internal float RevealedAt = float.NegativeInfinity;

	private bool _drawnExact;

	internal bool? WrittenActive;

	internal Vector3? WrittenPosition;

	public string Id { get; }

	public string Mod { get; }

	public string Name { get; }

	internal UITexts Texts => _texts ?? (_texts = UIKit.Mod(Mod).Texts);

	internal LayoutEntry Entry { get; }

	internal bool IsRegistered { get; set; }

	public UIKitFont Font { get; set; }

	public bool Effects { get; set; } = true;

	public float Tilt { get; set; }

	public HudSlot Slot => Entry.Slot;

	public HudRegion Region => Entry.Slot.Region;

	public int FlowX => HudRegions.Flow(Region).X;

	public int FlowY => HudRegions.Flow(Region).Y;

	public LayoutState State => Entry.State;

	public HudBox Box => Entry.Box;

	public float HalfWidth { get; internal set; }

	public float HalfHeight { get; internal set; }

	public float BarWidth { get; internal set; }

	public int ScreenVersion => Hud.ScreenVersion;

	internal HudWidget? Widget { get; set; }

	internal int Generation { get; private set; }

	internal bool Faulted { get; private set; }

	public bool Visible { get; set; } = true;

	public Transform? Root => RootObject?.transform;

	public PUI_Inventory? WeaponList
	{
		get
		{
			if ((object)RootObject == null)
			{
				return null;
			}
			return _builtFor;
		}
	}

	public float FontSize => Hud.FontSize;

	internal Action<HudElement> BuildCallback { get; }

	internal GameObject? RootObject
	{
		get
		{
			if (!NativeObjects.Gone(_root))
			{
				return _root;
			}
			return null;
		}
	}

	internal HudElement(string id, Action<HudElement> build, HudSlot slot)
	{
		Id = id;
		(string, string) tuple = ModIds.Split(id);
		Mod = tuple.Item1;
		Name = tuple.Item2;
		BuildCallback = build;
		Entry = new LayoutEntry(id, slot);
	}

	internal HudElement(string id, HudWidget widget, HudSlot slot)
		: this(id, widget.Build, slot)
	{
		Widget = widget;
	}

	internal string Show(UIText? text)
	{
		if (text != null)
		{
			return text.In(Texts);
		}
		return "";
	}

	public void Resize(float width, float height)
	{
		Hud.SetSlot(this, Entry.Slot.With(Entry.Slot.Priority, width, height));
	}

	public bool WorldToHud(Vector3 world, out Vector2 point, out bool behind)
	{
		return HudScreen.WorldToHud(this, world, out point, out behind);
	}

	internal void Prepare(float now)
	{
		if (Widget == null || Faulted)
		{
			return;
		}
		try
		{
			Widget.Prepare(this, now);
		}
		catch (Exception error)
		{
			Fault(error);
		}
	}

	internal void Tick(float now, float dt)
	{
		if (Widget == null)
		{
			return;
		}
		try
		{
			Widget.Tick(this, now, dt);
		}
		catch (Exception error)
		{
			Fault(error);
		}
	}

	private void Fault(Exception error)
	{
		Faulted = true;
		Visible = false;
		Plugin.Error("ui-hud-element-failed-while-updating-stays", "HUD element '" + Id + "' failed while updating and stays off: " + error);
	}

	public void Reveal()
	{
		RevealedAt = Frame.GameTime;
	}

	public float Px(float px)
	{
		return Hud.FontSize * px / 20f;
	}

	public TextMeshPro AddText(Transform? parent = null)
	{
		return Hud.Text(Parent(parent));
	}

	public SpriteRenderer AddSprite(Sprite sprite, int order = 0, Transform? parent = null)
	{
		return Hud.Sprite(Parent(parent), sprite, order);
	}

	public bool HasGlyph(char c)
	{
		return Hud.HasGlyph(c);
	}

	public void Remove()
	{
		Hud.Remove(this);
	}

	private Transform Parent(Transform? parent)
	{
		return parent ?? Root ?? throw new InvalidOperationException("HUD element '" + Id + "' has no HUD yet; add its pieces from its build callback.");
	}

	internal bool BuiltFor(PUI_Inventory list)
	{
		if (!(_failedFor != null) || !(_failedFor.Pointer == list.Pointer))
		{
			if ((object)RootObject != null && (object)_builtFor != null)
			{
				return _builtFor.Pointer == list.Pointer;
			}
			return false;
		}
		return true;
	}

	internal void Attach(GameObject root, PUI_Inventory list)
	{
		_root = root;
		_builtFor = list;
		_failedFor = null;
		Generation++;
		_renderers = null;
		_nextDrawn = 0f;
		_drawnExact = false;
		WrittenActive = null;
		WrittenPosition = null;
		LayoutEntry entry = Entry;
		float drawnWidth = (Entry.DrawnHeight = 0f);
		entry.DrawnWidth = drawnWidth;
	}

	internal void Fail(PUI_Inventory list)
	{
		Discard();
		_failedFor = list;
	}

	internal void MeasureDrawn(float now)
	{
		GameObject rootObject = RootObject;
		if (_drawnExact || now < _nextDrawn || (object)rootObject == null || !rootObject.activeSelf)
		{
			return;
		}
		_nextDrawn = now + 0.25f;
		float left = float.MaxValue;
		float bottom = float.MaxValue;
		float right = float.MinValue;
		float top = float.MinValue;
		Matrix4x4 listSpace = Hud.ListSpace;
		if (_renderers == null || _piecesSeen != Hud.PiecesAdded || now >= _nextCollect)
		{
			_renderers = rootObject.GetComponentsInChildren<Renderer>(includeInactive: true).ToArray();
			_piecesSeen = Hud.PiecesAdded;
			_nextCollect = now + 1f;
		}
		Renderer[] renderers = _renderers;
		foreach (Renderer renderer in renderers)
		{
			if (!NativeObjects.Gone(renderer) && renderer.enabled && renderer.gameObject.activeInHierarchy)
			{
				Hud.Extend(renderer.bounds, listSpace, ref left, ref bottom, ref right, ref top);
			}
		}
		if (right < left)
		{
			LayoutEntry entry = Entry;
			float drawnWidth = (Entry.DrawnHeight = 0f);
			entry.DrawnWidth = drawnWidth;
		}
		else
		{
			Vector3 localPosition = rootObject.transform.localPosition;
			Entry.DrawnWidth = HudBoxes.Step(Extent(FlowX, left - localPosition.x, right - localPosition.x));
			Entry.DrawnHeight = HudBoxes.Step(Extent(FlowY, bottom - localPosition.y, top - localPosition.y));
		}
	}

	internal void SetDrawn(float width, float height)
	{
		_drawnExact = true;
		Entry.DrawnWidth = Math.Max(0f, width);
		Entry.DrawnHeight = Math.Max(0f, height);
	}

	private static float Extent(int flow, float low, float high)
	{
		if (flow >= 0)
		{
			if (flow <= 0)
			{
				return 2f * Math.Max(Math.Max(0f, 0f - low), Math.Max(0f, high));
			}
			return Math.Max(0f, high);
		}
		return Math.Max(0f, 0f - low);
	}

	internal void Discard()
	{
		if (_root != null && !_root.WasCollected)
		{
			_root.SetActive(value: false);
			UnityEngine.Object.Destroy(_root);
		}
		_root = null;
		_renderers = null;
		_builtFor = null;
	}
}
