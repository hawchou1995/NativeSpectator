using System;
using ForgeCore;
using UnityEngine;

namespace ForgeVisual;

public sealed class Trail
{
	private readonly TrailStyle _style;

	private readonly RateDebt[] _debts;

	private readonly RibbonRing<Vector3>? _ring;

	private LineRenderer? _line;

	private Sprite _flame = Sprite.None;

	private Sprite _glow = Sprite.None;

	private Vector3 _last;

	private Vector3 _direction = Vector3.down;

	private float _lastTime = -1f;

	private int _key;

	internal bool Live;

	private float _fadeEnds;

	internal TrailStyle Style => _style;

	public bool Alive => Live;

	internal bool HasRibbon => _ring != null;

	internal LineRenderer? Line => _line;

	internal Trail(TrailStyle style)
	{
		_style = style;
		_debts = new RateDebt[style.Puffs.Length];
		if (style.RibbonPoints >= 2)
		{
			_ring = new RibbonRing<Vector3>(style.RibbonPoints, style.RibbonStep);
		}
	}

	internal void Begin(Vector3 start, LineRenderer? line)
	{
		Live = true;
		_key = Fx.NewKey();
		_last = start;
		_lastTime = -1f;
		_direction = Vector3.down;
		for (int i = 0; i < _debts.Length; i++)
		{
			_debts[i].Reset();
		}
		_line = line;
		if (_ring != null && line != null)
		{
			_ring.Reset(start, Scene.Now);
			line.gameObject.SetActive(value: true);
			for (int j = 0; j < _ring.Count; j++)
			{
				line.SetPosition(j, start);
			}
		}
		TrailStyle style = _style;
		if (style.Flame != null)
		{
			SpriteSpawn s = SpriteSpawn.Of(style.Flame, SpriteFace.Streak, start, 1f, style.FlameSize, style.FlameSize, style.FlameColour, style.FlameColour);
			s.Velocity = Vector3.down;
			s.Aspect = style.FlameAspect;
			s.Flip = true;
			s.FlipFps = style.FlameFps;
			s.FadeIn = 0f;
			_flame = SpritePool.Attach(in s);
		}
		if (style.Glow != null)
		{
			SpriteSpawn s2 = SpriteSpawn.Of(style.Glow, SpriteFace.Camera, start, 1f, style.GlowSize, style.GlowSize, style.GlowColour, style.GlowColour);
			s2.FadeIn = 0f;
			s2.Cell = 0;
			_glow = SpritePool.Attach(in s2);
		}
	}

	public void Move(Vector3 position, float progress)
	{
		if (!Live)
		{
			return;
		}
		if (Recording.Watched)
		{
			ShownEffect effect = new ShownEffect(ShownKind.Trail, 0, _key, position, default(Vector3), progress, Color.white, head: true, 0f, 0f, _style);
			Recording.Effect(in effect);
		}
		float now = Scene.Now;
		TrailStyle style = _style;
		Vector3 vector = position - _last;
		if (vector.sqrMagnitude > 1E-06f)
		{
			_direction = vector.normalized;
		}
		Vector3 position2 = position - _direction * style.HeadBack;
		float num = 1f - style.Flicker + style.Flicker * Mathf.Sin(now * 53f);
		if (_flame.Alive)
		{
			SpritePool.Move(_flame, position2, _direction);
			SpritePool.Resize(_flame, style.FlameSize, style.FlameAspect * (1f + style.FlameGrowth * progress) * num);
		}
		if (_glow.Alive)
		{
			SpritePool.Move(_glow, position2, Vector3.zero);
			SpritePool.Resize(_glow, style.GlowSize * (1f - style.Flicker * 0.5f + style.Flicker * num), 1f);
		}
		DrawRibbon(position, now);
		if (_lastTime >= 0f)
		{
			float seconds = Math.Min(now - _lastTime, 0.25f);
			for (int i = 0; i < style.Puffs.Length; i++)
			{
				TrailPuff trailPuff = style.Puffs[i];
				if (progress >= trailPuff.StopAt)
				{
					_debts[i].Reset();
					continue;
				}
				int num2 = _debts[i].Take(trailPuff.PerSecond, seconds);
				for (int j = 0; j < num2; j++)
				{
					Puff(trailPuff, Vector3.Lerp(_last, position, SpritePool.Rnd()), progress);
				}
			}
		}
		_last = position;
		_lastTime = now;
	}

	private void DrawRibbon(Vector3 position, float now)
	{
		if (_ring != null && !(_line == null) && !_line.WasCollected)
		{
			_ring.Sample(position, now);
			for (int i = 0; i < _ring.Count; i++)
			{
				_line.SetPosition(i, _ring[i]);
			}
		}
	}

	internal bool Fade(float now)
	{
		if (_line == null || _line.WasCollected || now >= _fadeEnds)
		{
			if (_line != null && !_line.WasCollected)
			{
				_line.gameObject.SetActive(value: false);
			}
			return true;
		}
		DrawRibbon(_last, now);
		return false;
	}

	private static void Puff(TrailPuff puff, Vector3 at, float progress)
	{
		float num = puff.Size * (1f + puff.SizeGrowth * progress) * (1f + SpritePool.Range(0f - puff.SizeJitter, puff.SizeJitter));
		float life = puff.Life * (1f + SpritePool.Range(0f - puff.LifeJitter, puff.LifeJitter));
		float f = SpritePool.Rnd() * ((float)Math.PI * 2f);
		float num2 = puff.Spread * Mathf.Sqrt(SpritePool.Rnd());
		Vector3 velocityJitter = puff.VelocityJitter;
		Vector3 position = at + puff.Offset + new Vector3(Mathf.Cos(f) * num2, num * puff.LiftBySize, Mathf.Sin(f) * num2);
		Vector3 velocity = puff.Velocity + new Vector3(SpritePool.Range(0f - velocityJitter.x, velocityJitter.x), SpritePool.Range(0f - velocityJitter.y, velocityJitter.y), SpritePool.Range(0f - velocityJitter.z, velocityJitter.z));
		if (puff.Channel != null)
		{
			puff.Channel.Emit(position, velocity, num, life, puff.Colour0, puff.Priority);
		}
		else if (puff.Sheet != null)
		{
			SpriteSpawn s = SpriteSpawn.Of(puff.Sheet, SpriteFace.Camera, position, life, num, num * puff.SizeEnd, puff.Colour0, puff.Colour1);
			s.Velocity = velocity;
			s.Drag = puff.Drag;
			s.Flip = puff.Flip;
			s.Spin = SpritePool.Range(0f - puff.Spin, puff.Spin);
			s.Priority = puff.Priority;
			SpritePool.Emit(in s);
		}
	}

	public void End()
	{
		Trails.Return(this);
	}

	internal void Stop()
	{
		if (Recording.Watched)
		{
			ShownEffect effect = new ShownEffect(ShownKind.Release, 0, _key, default(Vector3), default(Vector3), float.NaN, Color.white);
			Recording.Effect(in effect);
		}
		Live = false;
		SpritePool.Kill(_flame);
		SpritePool.Kill(_glow);
		_flame = (_glow = Sprite.None);
		_fadeEnds = ((_ring == null) ? 0f : (Scene.Now + (float)(_ring.Count + 1) * _ring.Step));
	}

	internal void Hide()
	{
		_fadeEnds = 0f;
		if (_line != null && !_line.WasCollected)
		{
			_line.gameObject.SetActive(value: false);
		}
	}

	internal void Discard()
	{
		if (_line != null && !_line.WasCollected)
		{
			UnityEngine.Object.Destroy(_line.gameObject);
		}
		_line = null;
	}
}
