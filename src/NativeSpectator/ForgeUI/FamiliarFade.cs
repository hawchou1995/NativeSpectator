using System;

namespace ForgeUI;

internal sealed class FamiliarFade
{
	public const float UsedDelay = 1.5f;

	public const float AttentionSeconds = 4f;

	public const float Rate = 4f;

	private float _shownAt = float.NaN;

	private float _usedAt = float.NaN;

	private float _attentionUntil = float.MinValue;

	private float _alpha = 1f;

	public float IdleSeconds { get; }

	public float FadedAlpha { get; }

	public FamiliarFade(float idleSeconds, float fadedAlpha)
	{
		IdleSeconds = Math.Max(0f, idleSeconds);
		FadedAlpha = Ease.Clamp01(fadedAlpha);
	}

	public void Hidden()
	{
		_shownAt = float.NaN;
	}

	public void Used(float now)
	{
		_usedAt = now;
	}

	public void Attention(float now)
	{
		_attentionUntil = now + 4f;
	}

	public float Update(float now, float dt, bool holding)
	{
		if (float.IsNaN(_shownAt))
		{
			_shownAt = now;
			_usedAt = float.NaN;
			_alpha = 1f;
		}
		bool flag = now - _shownAt >= IdleSeconds || (!float.IsNaN(_usedAt) && now - _usedAt >= 1.5f);
		float target = ((holding || now < _attentionUntil || !flag) ? 1f : FadedAlpha);
		_alpha = Ease.Damp(_alpha, target, 4f, dt);
		return _alpha;
	}
}
