using System;

namespace ForgeUI;

internal struct PlacedReading : IEquatable<PlacedReading>
{
	internal long Value;

	internal long Maximum;

	internal long Clock;

	internal int Percent;

	internal bool Low;

	internal readonly float Fill => (float)Percent / 100f;

	public readonly bool Equals(PlacedReading other)
	{
		if (Value == other.Value && Maximum == other.Maximum && Clock == other.Clock && Percent == other.Percent)
		{
			return Low == other.Low;
		}
		return false;
	}

	internal static PlacedReading Of(double value, double maximum, double lowBelow)
	{
		PlacedReading result = default(PlacedReading);
		result.Value = Whole(value);
		result.Maximum = Whole(maximum);
		result.Clock = HudClock.Seconds(value);
		result.Percent = (int)Math.Round(Math.Clamp((maximum > 0.0) ? (value / maximum) : value, 0.0, 1.0) * 100.0);
		result.Low = value < lowBelow;
		return result;
	}

	internal static double Carried(double value, double maximum, double rate, double elapsed)
	{
		double num = value + rate * elapsed;
		if (rate < 0.0)
		{
			return Math.Min(value, Math.Max(0.0, num));
		}
		if (!(maximum > 0.0))
		{
			return num;
		}
		return Math.Max(value, Math.Min(maximum, num));
	}

	private static long Whole(double n)
	{
		if (!double.IsFinite(n))
		{
			return 0L;
		}
		return (long)Math.Round(n);
	}
}
