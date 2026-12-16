using System;

namespace ForgeVisual;

public readonly struct ChainLimit
{
	public ChainLimitKind Kind { get; }

	public double Angle { get; }

	public double Yaw { get; }

	public double CentreX { get; }

	public double CentreY { get; }

	public double CentreZ { get; }

	public double AxisX { get; }

	public double AxisY { get; }

	public double AxisZ { get; }

	internal bool OwnCentre => CentreX * CentreX + CentreY * CentreY + CentreZ * CentreZ < 1E-12;

	private ChainLimit(ChainLimitKind kind, double angle, double yaw, double cx, double cy, double cz, double ax, double ay, double az)
	{
		if (!(angle >= 0.0) || !(yaw >= 0.0) || double.IsInfinity(angle) || double.IsInfinity(yaw))
		{
			throw new ArgumentException("a joint limit's angles are degrees from 0 up");
		}
		if (!double.IsFinite(cx + cy + cz + ax + ay + az))
		{
			throw new ArgumentException("a joint limit's centre and axis are finite");
		}
		if (kind != 0 && ax * ax + ay * ay + az * az < 1E-12)
		{
			throw new ArgumentException("a hinge or spherical limit needs an axis");
		}
		Kind = kind;
		Angle = angle;
		Yaw = yaw;
		CentreX = cx;
		CentreY = cy;
		CentreZ = cz;
		AxisX = ax;
		AxisY = ay;
		AxisZ = az;
	}

	public static ChainLimit Cone(double degrees)
	{
		return new ChainLimit(ChainLimitKind.Cone, degrees, 0.0, 0.0, 0.0, 0.0, 0.0, 0.0, 0.0);
	}

	public static ChainLimit Cone(double degrees, double cx, double cy, double cz)
	{
		return new ChainLimit(ChainLimitKind.Cone, degrees, 0.0, cx, cy, cz, 0.0, 0.0, 0.0);
	}

	public static ChainLimit Hinge(double degrees, double cx, double cy, double cz, double ax, double ay, double az)
	{
		return new ChainLimit(ChainLimitKind.Hinge, degrees, 0.0, cx, cy, cz, ax, ay, az);
	}

	public static ChainLimit Spherical(double pitch, double yaw, double cx, double cy, double cz, double ax, double ay, double az)
	{
		return new ChainLimit(ChainLimitKind.Spherical, pitch, yaw, cx, cy, cz, ax, ay, az);
	}

	public ChainLimit Turned(double x, double y, double z, double w)
	{
		double[] array = new double[6];
		ChainState.Rotate(x, y, z, w, CentreX, CentreY, CentreZ, array, 0);
		ChainState.Rotate(x, y, z, w, AxisX, AxisY, AxisZ, array, 3);
		return new ChainLimit(Kind, Angle, Yaw, array[0], array[1], array[2], array[3], array[4], array[5]);
	}
}
