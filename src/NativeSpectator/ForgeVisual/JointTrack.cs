using System;
using UnityEngine;

namespace ForgeVisual;

public readonly struct JointTrack
{
	private readonly JointPlayer? _player;

	private readonly int _slot;

	private readonly int _generation;

	public bool Playing
	{
		get
		{
			if (_player != null)
			{
				return _player.Live(_slot, _generation);
			}
			return false;
		}
	}

	public float Elapsed
	{
		get
		{
			if (!Playing)
			{
				return 0f;
			}
			return Time.time - _player.StartOf(_slot);
		}
	}

	internal JointTrack(JointPlayer player, int slot, int generation)
	{
		_player = player;
		_slot = slot;
		_generation = generation;
	}

	public void Stop()
	{
		if (Playing)
		{
			_player.StopSlot(_slot);
		}
	}

	public void Stop(float seconds)
	{
		if (Playing)
		{
			_player.FadeSlot(_slot, seconds);
		}
	}

	public bool Seek(float elapsed)
	{
		if (!Playing)
		{
			return false;
		}
		_player.SeekSlot(_slot, elapsed);
		return true;
	}

	public bool Weigh(float weight)
	{
		if (!(weight >= 0f) || !(weight <= 1f))
		{
			throw new ArgumentOutOfRangeException("weight", "A track's weight is from 0 to 1.");
		}
		if (!Playing)
		{
			return false;
		}
		_player.WeighSlot(_slot, weight);
		return true;
	}

	public bool WeighJoints(ReadOnlySpan<float> weights)
	{
		if (weights.Length != 50)
		{
			throw new ArgumentException("A joint weight is required for each canonical joint.", "weights");
		}
		ReadOnlySpan<float> readOnlySpan = weights;
		for (int i = 0; i < readOnlySpan.Length; i++)
		{
			float num = readOnlySpan[i];
			if (!(num >= 0f) || !(num <= 1f))
			{
				throw new ArgumentOutOfRangeException("weights", "A joint weight is from 0 to 1.");
			}
		}
		if (!Playing)
		{
			return false;
		}
		_player.WeighJoints(_slot, weights);
		return true;
	}
}
