namespace ForgeUI;

internal sealed class LayerHits
{
	public const float HitSeconds = 0.18f;

	public const float BreakSeconds = 0.3f;

	public const float MinDrop = 0.002f;

	private float _last = -1f;

	private float _hitAt = float.NegativeInfinity;

	private float _brokeAt = float.NegativeInfinity;

	public void Update(float value, bool shown, float now)
	{
		value = Ease.Clamp01(value);
		if (shown && _last >= 0f && value < _last - 0.002f)
		{
			_hitAt = now;
			if (value <= 0f)
			{
				_brokeAt = now;
			}
		}
		_last = value;
	}

	public float Flash(float now)
	{
		float num = now - _brokeAt;
		if (num >= 0f && num < 0.3f)
		{
			return 0.9f * (1f - num / 0.3f);
		}
		float num2 = now - _hitAt;
		if (!(num2 >= 0f) || !(num2 < 0.18f))
		{
			return 0f;
		}
		return 0.6f * (1f - num2 / 0.18f);
	}

	public void Restart()
	{
		_last = -1f;
		_hitAt = (_brokeAt = float.NegativeInfinity);
	}
}
