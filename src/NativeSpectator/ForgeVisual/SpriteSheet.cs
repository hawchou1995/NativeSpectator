using System;
using ForgeCore;
using UnityEngine;

namespace ForgeVisual;

public sealed class SpriteSheet
{
	private static readonly NameTable<SpriteSheet> All = new NameTable<SpriteSheet>();

	private static SpriteSheet? _softDot;

	private static SpriteSheet? _softLine;

	private readonly Texture2D? _texture;

	private readonly Func<Texture2D>? _make;

	private Texture2D? _made;

	private Material? _alpha;

	private Material? _additive;

	private Mesh[]? _cells;

	internal readonly int Seen;

	private static readonly string SoftDotName = VisualNames.Join("Forge", "soft-dot");

	private static readonly string SoftLineName = VisualNames.Join("Forge", "soft-line");

	public string Name { get; }

	public int Columns { get; }

	public int Rows { get; }

	public int Frames { get; }

	public FxBlend Blend { get; }

	public bool Sheddable { get; }

	public static SpriteSheet SoftDot => _softDot ?? (_softDot = BuiltIn("soft-dot", Shaders.SoftDot));

	public static SpriteSheet SoftLine => _softLine ?? (_softLine = BuiltIn("soft-line", Shaders.SoftLine));

	internal Texture2D Texture
	{
		get
		{
			if (_texture != null)
			{
				return _texture;
			}
			if (_made == null || _made.WasCollected)
			{
				_made = _make();
			}
			return _made;
		}
	}

	internal Mesh[] Cells
	{
		get
		{
			if (_cells != null && (_cells.Length == 0 || !_cells[0].WasCollected))
			{
				return _cells;
			}
			Mesh[] array = new Mesh[Frames];
			for (int i = 0; i < array.Length; i++)
			{
				array[i] = Shaders.Cell(Columns, Rows, i, Name + "#" + i);
			}
			return _cells = array;
		}
	}

	private SpriteSheet(string name, Texture2D? texture, Func<Texture2D>? make, int columns, int rows, int frames, FxBlend blend, bool sheddable)
	{
		Name = name;
		_texture = texture;
		_make = make;
		Columns = columns;
		Rows = rows;
		Frames = frames;
		Blend = blend;
		Sheddable = sheddable;
		Seen = RecordingNames.Of(name);
	}

	public static SpriteSheet? Register(string modId, string name, Texture2D texture, int columns, int rows, FxBlend blend, bool sheddable = false, int frames = 0)
	{
		ModLog modLog = Log.For(string.IsNullOrEmpty(modId) ? "HawChow.NativeSpectator.Core" : modId);
		if (texture == null)
		{
			modLog.ErrorOnce("visual-sprite-sheet-not-registered-no-texture", "ForgeVisual sprite sheet " + name + " not registered: no texture.");
			return null;
		}
		if (columns < 1 || rows < 1 || frames < 0 || frames > columns * rows)
		{
			modLog.ErrorOnce("visual-sprite-sheet-not-registered-x-grid", "ForgeVisual sprite sheet " + name + " not registered: a " + columns + " x " + rows + " grid with " + frames + " frames does not fit.");
			return null;
		}
		if (VisualNames.TrySplit(name, out string pack, out string _, out string _))
		{
			string text = VisualNames.CheckPack(pack);
			if (text != null)
			{
				modLog.ErrorOnce("visual-sprite-sheet-not-registered", "ForgeVisual sprite sheet " + name + " not registered: " + text + ".");
				return null;
			}
		}
		Assets.Keep(texture);
		SpriteSheet spriteSheet = new SpriteSheet(name, texture, null, columns, rows, (frames == 0) ? (columns * rows) : frames, blend, sheddable);
		string text2 = All.Add(name, spriteSheet);
		if (text2 != null)
		{
			modLog.ErrorOnce("visual-sprite-sheet-not-registered", "ForgeVisual sprite sheet " + name + " not registered: " + text2 + ".");
			return null;
		}
		return spriteSheet;
	}

	public static SpriteSheet? Get(string name)
	{
		if (name == SoftDotName)
		{
			return SoftDot;
		}
		if (name == SoftLineName)
		{
			return SoftLine;
		}
		if (All.TryGet(name, out SpriteSheet value))
		{
			return value;
		}
		if (Missing.First("sprite sheet", name))
		{
			Plugin.Logger.ErrorOnce("visual-has-no-sprite-sheet-sprite-sheet", "ForgeVisual has no sprite sheet " + name + ": " + Missing.Why(name, (string p) => p == "Forge" || SheetPack(p), "sprite sheet") + ".");
		}
		return null;
	}

	private static bool SheetPack(string pack)
	{
		foreach (string name in All.Names)
		{
			if (name.StartsWith(pack + ":", StringComparison.Ordinal))
			{
				return true;
			}
		}
		return false;
	}

	private static SpriteSheet BuiltIn(string item, Func<Texture2D> make)
	{
		return new SpriteSheet(VisualNames.Join("Forge", item), null, make, 1, 1, 1, FxBlend.Additive, sheddable: false);
	}

	internal Material? Material(FxBlend blend)
	{
		ref Material reference = ref blend == FxBlend.Additive ? ref _additive : ref _alpha;
		if (reference != null && !reference.WasCollected)
		{
			return reference;
		}
		return reference = Shaders.Make(Texture, blend, Name + ((blend == FxBlend.Additive) ? " additive" : " alpha"));
	}
}
