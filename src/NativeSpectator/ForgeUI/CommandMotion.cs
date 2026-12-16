using System;

namespace ForgeUI;

internal sealed class CommandMotion
{
	public const float Rate = 18f;

	private const float Settle = 0.002f;

	private readonly float[] _shown;

	private readonly float[] _shownTarget;

	private int _count;

	private bool _primed;

	private float _tableTarget;

	private float _noteTarget;

	public float Table { get; private set; }

	public float Note { get; private set; }

	public float Codes { get; private set; }

	public int Count => _count;

	public bool Settled { get; private set; } = true;

	public float Height => HeightOf(Table, Note, _shown);

	public float TargetHeight => HeightOf(_tableTarget, _noteTarget, _shownTarget);

	public CommandMotion(int maxRows)
	{
		_shown = new float[Math.Max(1, maxRows)];
		_shownTarget = new float[_shown.Length];
	}

	public float Shown(int index)
	{
		if ((uint)index >= (uint)_count)
		{
			return 0f;
		}
		return _shown[index];
	}

	public void Reset()
	{
		_primed = false;
	}

	public void Step(bool table, int count, int held, float codes, bool note, float dt)
	{
		count = Math.Clamp(count, 0, _shown.Length);
		_tableTarget = (table ? 1f : 0f);
		_noteTarget = (note ? 1f : 0f);
		for (int i = 0; i < count; i++)
		{
			_shownTarget[i] = ((held < 0 || i == held) ? 1f : 0f);
		}
		for (int j = _count; j < count; j++)
		{
			_shown[j] = _shownTarget[j];
		}
		_count = count;
		if (!_primed)
		{
			_primed = true;
			Table = _tableTarget;
			Note = _noteTarget;
			Codes = codes;
			for (int k = 0; k < count; k++)
			{
				_shown[k] = _shownTarget[k];
			}
			Settled = true;
		}
		else
		{
			bool settled = true;
			Table = Approach(Table, _tableTarget, dt, ref settled);
			Note = Approach(Note, _noteTarget, dt, ref settled);
			Codes = Approach(Codes, codes, dt, ref settled, 0.05f);
			for (int l = 0; l < count; l++)
			{
				_shown[l] = Approach(_shown[l], _shownTarget[l], dt, ref settled);
			}
			Settled = settled;
		}
	}

	private static float Approach(float value, float target, float dt, ref bool settled, float snap = 0.002f)
	{
		float num = Ease.Damp(value, target, 18f, dt);
		if (Math.Abs(num - target) <= snap)
		{
			return target;
		}
		settled = false;
		return num;
	}

	private float HeightOf(float table, float note, float[] shown)
	{
		float num = 0f;
		float num2 = CommandGeometry.Row(table) + CommandGeometry.Gap(table);
		for (int i = 0; i < _count; i++)
		{
			num += num2 * shown[i];
		}
		if (num > 0f)
		{
			num -= CommandGeometry.Gap(table);
		}
		return 26f * table + 28f * Math.Max(table, note) + num;
	}

	public static float TallestHeight(int count)
	{
		return 54f + (float)Math.Max(0, count) * 43f - ((count > 0) ? 5f : 0f);
	}
}
