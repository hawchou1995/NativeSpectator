using System;
using HawReplayFoundation;

namespace ForgeReplay;

internal sealed class RunSummary
{
	internal Outcome Outcome { get; init; }

	internal uint DurationMs { get; init; }

	internal long StartUnixMs { get; init; }

	internal long EndUnixMs { get; init; }

	internal PlayerStats[] Players { get; init; } = Array.Empty<PlayerStats>();

	internal RecordingHealth Health { get; init; } = new RecordingHealth();

	internal byte[] Encode()
	{
		byte[] array = new byte[32 + Players.Length * 10 * 10 + 460];
		int position = 0;
		array[position++] = (byte)Outcome;
		Compact.WriteVar(array, ref position, DurationMs);
		Compact.WriteVarSigned(array, ref position, StartUnixMs);
		Compact.WriteVarSigned(array, ref position, EndUnixMs);
		Compact.WriteVar(array, ref position, (ulong)Players.Length);
		PlayerStats[] players = Players;
		foreach (PlayerStats playerStats in players)
		{
			Compact.WriteVar(array, ref position, (ulong)playerStats.Rays);
			Compact.WriteVar(array, ref position, (ulong)playerStats.RayHits);
			Compact.WriteVar(array, ref position, (ulong)playerStats.Kills);
			Compact.WriteVar(array, ref position, (ulong)playerStats.Downs);
			Compact.WriteVar(array, ref position, (ulong)playerStats.Revives);
			Compact.WriteVar(array, ref position, (ulong)playerStats.Packs);
			Tenths(array, ref position, playerStats.BulletDamage);
			Tenths(array, ref position, playerStats.MeleeDamage);
			Tenths(array, ref position, playerStats.ExplosionDamage);
			Tenths(array, ref position, playerStats.DamageTaken);
		}
		Health.Write(array, ref position);
		return array.AsSpan(0, position).ToArray();
	}

	internal static RunSummary Decode(byte[] data)
	{
		if (data.Length == 0)
		{
			throw new FormatException("The footer is empty.");
		}
		int position = 1;
		Outcome outcome = (Outcome)data[0];
		if ((int)outcome > 3)
		{
			int num = (int)outcome;
			throw new FormatException("The outcome " + num + " is unknown.");
		}
		uint durationMs = checked((uint)Compact.ReadVar(data, ref position));
		long startUnixMs = Compact.ReadVarSigned(data, ref position);
		long endUnixMs = Compact.ReadVarSigned(data, ref position);
		ulong num2 = Compact.ReadVar(data, ref position);
		if (num2 > 4)
		{
			throw new FormatException("The footer lists " + num2 + " players.");
		}
		PlayerStats[] array = new PlayerStats[num2];
		for (int i = 0; i < array.Length; i++)
		{
			array[i] = new PlayerStats
			{
				Rays = Int(data, ref position),
				RayHits = Int(data, ref position),
				Kills = Int(data, ref position),
				Downs = Int(data, ref position),
				Revives = Int(data, ref position),
				Packs = Int(data, ref position),
				BulletDamage = (float)Compact.ReadVar(data, ref position) / 10f,
				MeleeDamage = (float)Compact.ReadVar(data, ref position) / 10f,
				ExplosionDamage = (float)Compact.ReadVar(data, ref position) / 10f,
				DamageTaken = (float)Compact.ReadVar(data, ref position) / 10f
			};
		}
		RecordingHealth health = RecordingHealth.Read(data, ref position);
		if (position != data.Length)
		{
			throw new FormatException("The footer has " + (data.Length - position) + " unread bytes.");
		}
		return new RunSummary
		{
			Outcome = outcome,
			DurationMs = durationMs,
			StartUnixMs = startUnixMs,
			EndUnixMs = endUnixMs,
			Players = array,
			Health = health
		};
	}

	internal static RunSummary Of(Outcome outcome, uint durationMs, long startUnixMs, long endUnixMs, Analysis counted, RecordingHealth health)
	{
		return new RunSummary
		{
			Outcome = outcome,
			DurationMs = durationMs,
			StartUnixMs = startUnixMs,
			EndUnixMs = endUnixMs,
			Players = counted.Players,
			Health = health
		};
	}

	private static void Tenths(byte[] bytes, ref int at, float value)
	{
		Compact.WriteVar(bytes, ref at, (ulong)Math.Max(0L, (long)MathF.Round(value * 10f)));
	}

	private static int Int(byte[] data, ref int at)
	{
		return checked((int)Compact.ReadVar(data, ref at));
	}
}
