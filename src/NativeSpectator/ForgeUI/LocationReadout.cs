using System;
using System.Collections.Generic;
using System.Globalization;

namespace ForgeUI;

internal sealed class LocationReadout
{
	private static readonly string[] Headings = MakeHeadings();

	private readonly Dictionary<int, string> _zones = new Dictionary<int, string>();

	private readonly Dictionary<int, string> _altitudes = new Dictionary<int, string>();

	private int _zone = int.MinValue;

	private int _heading = -1;

	private int _altitude = int.MinValue;

	public string Zone { get; private set; } = "";

	public string Heading { get; private set; } = "";

	public string Altitude { get; private set; } = "";

	public int Version { get; private set; }

	public void SetZone(int? number)
	{
		int num = number ?? int.MinValue;
		if (num != _zone)
		{
			_zone = num;
			Zone = ((!number.HasValue) ? "" : Cached(value: number.GetValueOrDefault(), cache: _zones, make: (int v) => "ZONE " + v.ToString(CultureInfo.InvariantCulture)));
			Version++;
		}
	}

	public void SetHeading(float forwardX, float forwardZ)
	{
		int num;
		if (float.IsNaN(forwardX) || float.IsNaN(forwardZ))
		{
			num = -1;
		}
		else
		{
			if (forwardX * forwardX + forwardZ * forwardZ < 1E-08f)
			{
				return;
			}
			num = HeadingDegrees(forwardX, forwardZ);
		}
		if (num != _heading)
		{
			_heading = num;
			Heading = ((num < 0) ? "" : Headings[num]);
			Version++;
		}
	}

	public void SetAltitude(float worldY)
	{
		int num = (float.IsNaN(worldY) ? int.MinValue : ((int)MathF.Round(worldY)));
		if (num != _altitude)
		{
			_altitude = num;
			Altitude = ((num == int.MinValue) ? "" : Cached(_altitudes, num, (int v) => v.ToString(CultureInfo.InvariantCulture) + " M"));
			Version++;
		}
	}

	public void Clear()
	{
		SetZone(null);
		_heading = 0;
		SetHeading(float.NaN, float.NaN);
		SetAltitude(float.NaN);
	}

	internal static int HeadingDegrees(float forwardX, float forwardZ)
	{
		return ((int)MathF.Round(MathF.Atan2(forwardX, forwardZ) * (180f / (float)Math.PI)) % 360 + 360) % 360;
	}

	internal static char Cardinal(int degrees)
	{
		return "NESW"[(degrees + 45) / 90 % 4];
	}

	private static string[] MakeHeadings()
	{
		string[] array = new string[360];
		for (int i = 0; i < 360; i++)
		{
			array[i] = i.ToString("000", CultureInfo.InvariantCulture) + "° " + Cardinal(i);
		}
		return array;
	}

	private static string Cached(Dictionary<int, string> cache, int value, Func<int, string> make)
	{
		if (!cache.TryGetValue(value, out string value2))
		{
			value2 = (cache[value] = make(value));
		}
		return value2;
	}
}
