using System;
using ForgeCore;
using UnityEngine;

namespace ForgeVisual;

public sealed class DecalRing
{
	public const float Lift = 0.02f;

	private readonly SpriteParticle[] _marks;

	private readonly DecalSlots _slots;

	public int Capacity => _marks.Length;

	public int Live => _slots.LiveCount;

	public bool Alive
	{
		get
		{
			if (_marks.Length != 0)
			{
				if (_marks[0].R != null)
				{
					return !_marks[0].R.WasCollected;
				}
				return false;
			}
			return true;
		}
	}

	internal DecalRing(int capacity, Transform parent)
	{
		_slots = new DecalSlots(Math.Max(1, capacity));
		_marks = new SpriteParticle[_slots.Capacity];
		for (int i = 0; i < _marks.Length; i++)
		{
			_marks[i] = SpritePool.MakeParticle(parent);
		}
	}

	public Sprite Place(in SpriteSpawn s)
	{
		if (s.Sheet == null || !Alive)
		{
			return Sprite.None;
		}
		if (Recording.Watched)
		{
			ShownEffect effect = new ShownEffect(ShownKind.Decal, s.Sheet.Seen, 0, s.Position, s.Normal, s.Size0, s.Colour0, head: true, s.Life, s.Life * (1f - s.Hold));
			Recording.Effect(in effect);
		}
		int num = _slots.Take();
		SpriteParticle obj = _marks[num];
		SpritePool.Start(obj, in s, Scene.Now);
		obj.Face = SpriteFace.Floor;
		return new Sprite(num, _slots.Generation(num), this);
	}

	public Sprite Place(SpriteSheet sheet, Vector3 point, Vector3 normal, float size, Color colour, float life, float fade, int cell = -1)
	{
		if (sheet == null)
		{
			return Sprite.None;
		}
		Vector3 vector = ((normal.sqrMagnitude > 1E-06f) ? normal.normalized : Vector3.up);
		Color colour2 = colour;
		colour2.a = 0f;
		SpriteSpawn s = SpriteSpawn.Of(sheet, SpriteFace.Floor, point + vector * 0.02f, life, size, size, colour, colour2);
		s.Normal = vector;
		s.Cell = cell;
		s.Hold = DecalMath.Hold(life, fade);
		return Place(in s);
	}

	internal bool IsCurrent(Sprite sprite)
	{
		return _slots.Current(sprite.Slot, sprite.Generation);
	}

	internal SpriteParticle At(int slot)
	{
		return _marks[slot];
	}

	internal void Kill(int slot)
	{
		SpriteParticle spriteParticle = _marks[slot];
		spriteParticle.Live = (spriteParticle.Shown = (spriteParticle.Drawn = false));
		if (spriteParticle.R != null && !spriteParticle.R.WasCollected)
		{
			spriteParticle.R.enabled = false;
		}
		_slots.End(slot);
	}

	internal void Tick(float now)
	{
		for (int i = 0; i < _marks.Length; i++)
		{
			if (_marks[i].Live && !SpritePool.Step(_marks[i], now))
			{
				_slots.End(i);
				SpritePool.Ended(_marks[i]);
			}
		}
	}

	internal void Clear()
	{
		SpriteParticle[] marks = _marks;
		foreach (SpriteParticle spriteParticle in marks)
		{
			spriteParticle.Live = (spriteParticle.Shown = (spriteParticle.Drawn = false));
			if (spriteParticle.R != null && !spriteParticle.R.WasCollected)
			{
				spriteParticle.R.enabled = false;
			}
		}
		_slots.Clear();
	}
}
