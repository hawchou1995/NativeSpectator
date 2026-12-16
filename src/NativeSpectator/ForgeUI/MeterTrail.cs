namespace ForgeUI;

internal struct MeterTrail
{
	public const float HoldSeconds = 0.35f;

	private const float CatchUp = 5f;

	private float _target;

	private float _hold;

	public float Trail { get; private set; }

	public void Update(float target, float dt)
	{
		target = Ease.Clamp01(target);
		if (target < _target - 0.0001f)
		{
			_hold = 0.35f;
		}
		_target = target;
		if (target >= Trail)
		{
			Trail = target;
			_hold = 0f;
			return;
		}
		if (_hold > 0f)
		{
			_hold -= dt;
			return;
		}
		Trail = Ease.Damp(Trail, target, 5f, dt);
		if (Trail - target < 0.001f)
		{
			Trail = target;
		}
	}

	public void Reset(float value)
	{
		float target = (Trail = Ease.Clamp01(value));
		_target = target;
		_hold = 0f;
	}
}
