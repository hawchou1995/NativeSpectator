using System;
using ForgeCore;
using UnityEngine;
using UnityEngine.Rendering;

namespace ForgeVisual;

public static class SpritePool
{
	public const int Capacity = 256;

	private const float InvisibleAlpha = 0.004f;

	private static readonly SpriteParticle[] All = new SpriteParticle[256];

	private static readonly SlotBook Book = new SlotBook(256);

	private static readonly FxRandom Random = new FxRandom(2654435769u);

	private static MaterialPropertyBlock? _block;

	private static int _colorId;

	private static bool _ready;

	private static bool _failed;

	private static GameObject? _root;

	private static float _shed;

	private static float _covTotal;

	private static float _covShed;

	private static DecalRing?[] _rings = new DecalRing[4];

	private static int _ringCount;

	public static int Live => Book.LiveCount;

	public static float Rnd()
	{
		return Random.Next();
	}

	public static float Range(float low, float high)
	{
		return Random.Range(low, high);
	}

	public static Sprite Emit(in SpriteSpawn s)
	{
		if (!Ready() || s.Sheet == null)
		{
			return Sprite.None;
		}
		bool replaced;
		int num = Book.Take(s.Priority, pinned: false, out replaced);
		if (num < 0)
		{
			return Sprite.None;
		}
		SpriteParticle p = All[num];
		if (replaced)
		{
			Hide(p);
		}
		Start(p, in s, Scene.Now);
		return new Sprite(num, Book.Generation(num), null);
	}

	public static Sprite Attach(in SpriteSpawn s)
	{
		if (!Ready() || s.Sheet == null)
		{
			return Sprite.None;
		}
		bool replaced;
		int num = Book.Take(int.MaxValue, pinned: true, out replaced);
		if (num < 0)
		{
			return Sprite.None;
		}
		SpriteParticle spriteParticle = All[num];
		if (replaced)
		{
			Hide(spriteParticle);
		}
		Start(spriteParticle, in s, Scene.Now);
		spriteParticle.Attached = true;
		return new Sprite(num, Book.Generation(num), null);
	}

	public static void Move(Sprite sprite, Vector3 position, Vector3 velocity)
	{
		if (TryGet(sprite, out SpriteParticle p))
		{
			p.Pos = position;
			p.Vel = velocity;
		}
	}

	public static void Resize(Sprite sprite, float size, float aspect)
	{
		if (TryGet(sprite, out SpriteParticle p))
		{
			p.Size0 = (p.Size1 = size);
			p.Aspect = aspect;
		}
	}

	public static void Recolour(Sprite sprite, Color colour)
	{
		if (TryGet(sprite, out SpriteParticle p))
		{
			p.C0 = (p.C1 = colour);
		}
	}

	public static void Turn(Sprite sprite, float radians)
	{
		if (TryGet(sprite, out SpriteParticle p))
		{
			p.Rot = radians;
		}
	}

	public static void Kill(Sprite sprite)
	{
		if (TryGet(sprite, out SpriteParticle p))
		{
			if (sprite.Ring != null)
			{
				sprite.Ring.Kill(sprite.Slot);
				return;
			}
			Hide(p);
			Book.Free(sprite.Slot);
		}
	}

	public static DecalRing? CreateDecals(int capacity)
	{
		if (!Ready())
		{
			return null;
		}
		DecalRing decalRing = new DecalRing(capacity, _root.transform);
		if (_ringCount == _rings.Length)
		{
			Array.Resize(ref _rings, _ringCount * 2);
		}
		_rings[_ringCount++] = decalRing;
		return decalRing;
	}

	public static void Warm(Vector3 at, params SpriteSheet[] sheets)
	{
		if (!Ready())
		{
			return;
		}
		Color color = new Color(1f, 1f, 1f, 0.03f);
		foreach (SpriteSheet spriteSheet in sheets)
		{
			if (spriteSheet != null)
			{
				SpriteSpawn s = SpriteSpawn.Of(spriteSheet, SpriteFace.Camera, at, 0.3f, 0.05f, 0.05f, color, color);
				s.Cell = 0;
				s.Priority = int.MinValue;
				Emit(in s);
			}
		}
	}

	internal static bool IsCurrent(Sprite sprite)
	{
		if (sprite.Ring != null)
		{
			return sprite.Ring.IsCurrent(sprite);
		}
		if (_ready && sprite.Slot < 256 && Book.Live(sprite.Slot))
		{
			return Book.Generation(sprite.Slot) == sprite.Generation;
		}
		return false;
	}

	private static bool TryGet(Sprite sprite, out SpriteParticle p)
	{
		p = null;
		if (sprite.Slot < 0 || !IsCurrent(sprite))
		{
			return false;
		}
		p = ((sprite.Ring != null) ? sprite.Ring.At(sprite.Slot) : All[sprite.Slot]);
		return true;
	}

	internal static SpriteParticle MakeParticle(Transform parent)
	{
		GameObject gameObject = new GameObject("sprite");
		gameObject.transform.SetParent(parent, worldPositionStays: false);
		MeshFilter f = gameObject.AddComponent<MeshFilter>();
		MeshRenderer meshRenderer = gameObject.AddComponent<MeshRenderer>();
		meshRenderer.shadowCastingMode = ShadowCastingMode.Off;
		meshRenderer.receiveShadows = false;
		meshRenderer.enabled = false;
		return new SpriteParticle
		{
			T = gameObject.transform,
			R = meshRenderer,
			F = f
		};
	}

	private static bool Ready()
	{
		if (_ready && _root != null && !_root.WasCollected)
		{
			return true;
		}
		if (_failed)
		{
			return false;
		}
		if (_ready)
		{
			Rebuild();
		}
		if (Shaders.Particle == null)
		{
			_failed = true;
			return false;
		}
		_root = new GameObject("ForgeVisual sprites");
		UnityEngine.Object.DontDestroyOnLoad(_root);
		Assets.Keep(_root);
		for (int i = 0; i < 256; i++)
		{
			All[i] = MakeParticle(_root.transform);
		}
		_colorId = Shader.PropertyToID("_Color");
		_block = new MaterialPropertyBlock();
		_ready = true;
		return true;
	}

	private static void Rebuild()
	{
		_ready = false;
		Book.Clear();
		_ringCount = 0;
	}

	internal static void Start(SpriteParticle p, in SpriteSpawn s, float now)
	{
		Mesh[] cells = s.Sheet.Cells;
		float num = now + s.Delay;
		p.Live = true;
		p.Shown = (p.Drawn = (p.Attached = false));
		p.Sheet = s.Sheet;
		p.Face = s.Face;
		p.Pos = s.Position;
		p.Vel = s.Velocity;
		p.Normal = ((s.Normal.sqrMagnitude > 1E-06f) ? s.Normal : Vector3.up);
		p.Drag = s.Drag;
		p.Gravity = s.Gravity;
		p.Spin = s.Spin;
		p.Rot = (float.IsNaN(s.Rotation) ? (Random.Next() * ((float)Math.PI * 2f)) : s.Rotation);
		p.Born = (p.Last = num);
		p.T0 = num - s.FlipPhase;
		p.Life = Math.Max(0.01f, s.Life);
		p.Size0 = s.Size0;
		p.Size1 = s.Size1;
		p.Aspect = s.Aspect;
		p.Stretch = s.Stretch;
		p.Hold = s.Hold;
		p.FadeIn = s.FadeIn;
		p.C0 = s.Colour0;
		p.C1 = s.Colour1;
		p.Cut = Random.Next();
		p.OnEnd = s.OnEnd;
		p.EndScale = s.EndScale;
		p.R.sharedMaterial = s.Sheet.Material(s.Blend);
		if (s.Flip)
		{
			p.FlipCount = ((s.FlipFrames > 0) ? Math.Min(s.FlipFrames, cells.Length) : cells.Length);
			p.FlipFps = s.FlipFps;
			p.Cell = 0;
		}
		else
		{
			p.FlipCount = 0;
			p.FlipFps = 0f;
			p.Cell = ((s.Cell >= 0) ? (s.Cell % cells.Length) : ((int)(Random.Next() * (float)cells.Length) % cells.Length));
		}
		p.F.sharedMesh = cells[p.Cell];
		p.R.enabled = false;
		p.PlacedTurn = float.NaN;
		p.Tint.a = float.NaN;
	}

	private static void Hide(SpriteParticle p)
	{
		p.Live = (p.Shown = (p.Drawn = false));
		if (p.R != null && !p.R.WasCollected)
		{
			p.R.enabled = false;
		}
	}

	internal static void Tick(float now)
	{
		if (!_ready)
		{
			return;
		}
		if (_root == null || _root.WasCollected)
		{
			Rebuild();
			return;
		}
		if (Book.LiveCount == 0 && _ringCount == 0)
		{
			_covTotal = (_covShed = (_shed = 0f));
			return;
		}
		_covTotal = (_covShed = 0f);
		if (Book.LiveCount > 0)
		{
			for (int i = 0; i < 256; i++)
			{
				SpriteParticle spriteParticle = All[i];
				if (spriteParticle.Live && !Step(spriteParticle, now))
				{
					Book.Free(i);
					Ended(spriteParticle);
				}
			}
		}
		for (int j = 0; j < _ringCount; j++)
		{
			_rings[j].Tick(now);
		}
		_shed = Overdraw.Shed(_covTotal, _covShed, 5f);
	}

	internal static void Ended(SpriteParticle p)
	{
		SpriteEnd onEnd = p.OnEnd;
		if (onEnd == null)
		{
			return;
		}
		try
		{
			onEnd(p.Pos, p.EndScale);
		}
		catch (Exception ex)
		{
			Plugin.Logger.ErrorOnce("visual-sprite-end-failed", "A ForgeVisual sprite's OnEnd callback failed: " + ex);
		}
	}

	internal static bool Step(SpriteParticle p, float now)
	{
		float num = now - p.Born;
		if (num < 0f)
		{
			return true;
		}
		if (p.Attached)
		{
			p.Born = now;
			num = 0f;
		}
		else if (num >= p.Life)
		{
			Hide(p);
			return false;
		}
		if (!p.Shown)
		{
			p.Shown = true;
			p.Last = now;
		}
		float num2 = Mathf.Clamp(now - p.Last, 0f, 0.1f);
		p.Last = now;
		if (!p.Attached)
		{
			if (p.Drag > 0f)
			{
				p.Vel *= Math.Max(0f, 1f - p.Drag * num2);
			}
			p.Vel.y -= p.Gravity * num2;
			p.Pos += p.Vel * num2;
		}
		float num3 = (p.Attached ? 0f : (num / p.Life));
		float num4 = 1f - (1f - num3) * (1f - num3);
		float num5 = p.Size0 + (p.Size1 - p.Size0) * num4;
		float num6 = ((num3 < p.Hold) ? 0f : ((num3 - p.Hold) / Math.Max(0.0001f, 1f - p.Hold)));
		float num7 = ((p.FadeIn > 0f && !p.Attached) ? Math.Min(1f, num / p.FadeIn) : 1f);
		Color color = new Color(p.C0.r + (p.C1.r - p.C0.r) * num3, p.C0.g + (p.C1.g - p.C0.g) * num3, p.C0.b + (p.C1.b - p.C0.b) * num3, (p.C0.a + (p.C1.a - p.C0.a) * num6) * num7);
		Vector3 eye = Scene.Eye;
		if (color.a > 0.004f && p.Face == SpriteFace.Camera)
		{
			float num8 = Overdraw.Coverage(num5, (p.Pos - eye).magnitude, Scene.TanHalfFov);
			_covTotal += num8;
			if (p.Sheet.Sheddable)
			{
				_covShed += num8;
			}
		}
		if (p.Sheet.Sheddable)
		{
			color.a *= Overdraw.Fade(p.Cut, _shed);
		}
		if (color.a <= 0.004f)
		{
			if (p.Drawn)
			{
				p.Drawn = false;
				p.R.enabled = false;
			}
			return true;
		}
		if (p.FlipCount > 0)
		{
			int num9 = ((p.FlipFps > 0f) ? (((int)((now - p.T0) * p.FlipFps) % p.FlipCount + p.FlipCount) % p.FlipCount) : Math.Min(p.FlipCount - 1, (int)(num3 * (float)p.FlipCount)));
			if (num9 != p.Cell)
			{
				p.Cell = num9;
				p.F.sharedMesh = p.Sheet.Cells[num9];
			}
		}
		switch (p.Face)
		{
		case SpriteFace.Floor:
		{
			float num11 = p.Rot + num * p.Spin;
			if (num11 != p.PlacedTurn || num5 != p.PlacedSize || p.Pos.x != p.PlacedAt.x || p.Pos.y != p.PlacedAt.y || p.Pos.z != p.PlacedAt.z)
			{
				p.PlacedTurn = num11;
				p.PlacedSize = num5;
				p.PlacedAt = p.Pos;
				Vector3 upwards = ((Math.Abs(p.Normal.y) > 0.98f) ? Vector3.forward : Vector3.up);
				p.T.SetPositionAndRotation(p.Pos, Quaternion.LookRotation(p.Normal, upwards) * Quaternion.Euler(0f, 0f, num11 * 57.29578f));
				p.T.localScale = new Vector3(num5, num5, 1f);
			}
			break;
		}
		case SpriteFace.Streak:
		{
			float magnitude = p.Vel.magnitude;
			Vector3 vector = ((magnitude > 0.001f) ? (p.Vel * (-1f / magnitude)) : Vector3.up);
			float num10 = Math.Max(num5 * p.Aspect + magnitude * p.Stretch, 0.01f);
			Vector3 vector2 = p.Pos - eye;
			Vector3 forward2 = ((vector2.sqrMagnitude > 0.0001f) ? vector2 : Vector3.forward);
			p.T.SetPositionAndRotation(p.Pos + vector * (num10 * 0.5f), Quaternion.LookRotation(forward2, vector));
			p.T.localScale = new Vector3(num5, num10, 1f);
			break;
		}
		default:
		{
			Vector3 forward = p.Pos - eye;
			Quaternion quaternion = ((forward.sqrMagnitude > 0.0001f) ? Quaternion.LookRotation(forward) : Quaternion.identity);
			p.T.SetPositionAndRotation(p.Pos, quaternion * Quaternion.Euler(0f, 0f, (p.Rot + num * p.Spin) * 57.29578f));
			p.T.localScale = new Vector3(num5, num5, 1f);
			break;
		}
		}
		if (color.r != p.Tint.r || color.g != p.Tint.g || color.b != p.Tint.b || color.a != p.Tint.a)
		{
			p.Tint = color;
			_block.SetColor(_colorId, color);
			p.R.SetPropertyBlock(_block);
		}
		if (!p.Drawn)
		{
			p.Drawn = true;
			p.R.enabled = true;
		}
		return true;
	}

	internal static void Clear()
	{
		if (_ready)
		{
			for (int i = 0; i < 256; i++)
			{
				Hide(All[i]);
			}
			Book.Clear();
			for (int j = 0; j < _ringCount; j++)
			{
				_rings[j].Clear();
			}
			_shed = 0f;
		}
	}

	public static Vector3 Settle(Vector3 at, out Vector3 normal)
	{
		if (Physics.Raycast(at + Vector3.up * 0.4f, Vector3.down, out var hitInfo, 1.6f, Scene.WorldMask, QueryTriggerInteraction.Ignore))
		{
			normal = hitInfo.normal;
			return hitInfo.point + hitInfo.normal * 0.035f;
		}
		normal = Vector3.up;
		return at + Vector3.up * 0.035f;
	}
}
