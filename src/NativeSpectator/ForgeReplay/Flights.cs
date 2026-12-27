using System;
using System.Collections.Generic;
using HawReplayFoundation;
using HawReplayVisual;
using UnityEngine;

namespace ForgeReplay;

internal static class Flights
{
	private sealed class Flight
	{
		internal GameObject? Body;

		internal Vector3 At;

		internal Vector3 Velocity;

		internal uint TimeMs;
	}

	private const float CarrySeconds = 0.15f;

	private static readonly Dictionary<ulong, Flight> Live = new Dictionary<ulong, Flight>();

	private static readonly List<ulong> Gone = new List<ulong>();

	private static int _firedType = -1;

	internal static void Fired(int type)
	{
		_firedType = type;
	}

	internal static void Sample(ulong id, uint timeMs, Vector3 at, ulong type, Vector3 heading)
	{
		if (!Live.TryGetValue(id, out Flight value))
		{
			Dictionary<ulong, Flight> live = Live;
			Flight obj = new Flight
			{
				At = at,
				TimeMs = timeMs
			};
			value = obj;
			live[id] = obj;
			int num = ((type != 0) ? ((int)type - 1) : _firedType);
			if (num < 0)
			{
				return;
			}
			try
			{
				value.Body = ProjectileLooks.Copy((ProjectileType)num, at, Quaternion.LookRotation((Vec.SqrLength(heading) > 1E-06f) ? heading : Vec.Forward), needsSpeed: false, out float _, out string reason);
				if (value.Body == null)
				{
					Skipped.Note("a recorded enemy projectile could not be drawn", reason);
				}
				return;
			}
			catch (Exception ex)
			{
				Skipped.Note("a recorded enemy projectile could not be drawn", ex.Message);
				return;
			}
		}
		float num2 = (float)(timeMs - value.TimeMs) / 1000f;
		value.Velocity = ((num2 > 0f) ? ((at - value.At) / num2) : Vec.Zero);
		value.At = at;
		value.TimeMs = timeMs;
		Place(value, 0f);
	}

	internal static void Ended(ulong id)
	{
		if (Live.TryGetValue(id, out Flight value))
		{
			if (value.Body != null)
			{
				UnityEngine.Object.Destroy(value.Body);
			}
			Live.Remove(id);
		}
	}

	internal static void Frame(uint nowMs)
	{
		if (Live.Count == 0)
		{
			return;
		}
		Gone.Clear();
		foreach (KeyValuePair<ulong, Flight> item2 in Live)
		{
			item2.Deconstruct(out var key, out var value);
			ulong item = key;
			Flight flight = value;
			float num = ((nowMs >= flight.TimeMs) ? ((float)(nowMs - flight.TimeMs) / 1000f) : 0f);
			if (num > 1f)
			{
				Gone.Add(item);
			}
			else
			{
				Place(flight, Mathf.Min(num, 0.15f));
			}
		}
		foreach (ulong item3 in Gone)
		{
			Ended(item3);
		}
	}

	private static void Place(Flight flight, float seconds)
	{
		if (!(flight.Body == null) && !flight.Body.WasCollected)
		{
			Transform transform = flight.Body.transform;
			transform.position = flight.At + flight.Velocity * seconds;
			if (Vec.SqrLength(flight.Velocity) > 0.0001f)
			{
				transform.rotation = Quaternion.LookRotation(flight.Velocity);
			}
		}
	}

	internal static void Clear()
	{
		foreach (Flight value in Live.Values)
		{
			if (value.Body != null)
			{
				UnityEngine.Object.Destroy(value.Body);
			}
		}
		Live.Clear();
		_firedType = -1;
	}
}
