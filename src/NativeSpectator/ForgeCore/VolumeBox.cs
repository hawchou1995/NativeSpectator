using System;

namespace ForgeCore;

internal readonly struct VolumeBox
{
	public int Dimension { get; }

	public float OriginX { get; }

	public float OriginZ { get; }

	public float Cos { get; }

	public float Sin { get; }

	public float MinX { get; }

	public float MinY { get; }

	public float MinZ { get; }

	public float MaxX { get; }

	public float MaxY { get; }

	public float MaxZ { get; }

	internal float Size => (MaxX - MinX) * (MaxY - MinY) * (MaxZ - MinZ);

	public VolumeBox(int dimension, float minX, float minY, float minZ, float maxX, float maxY, float maxZ)
		: this(dimension, 0f, 0f, 0f, minX, minY, minZ, maxX, maxY, maxZ)
	{
	}

	public VolumeBox(int dimension, float originX, float originZ, float yaw, float minX, float minY, float minZ, float maxX, float maxY, float maxZ)
	{
		Dimension = dimension;
		OriginX = originX;
		OriginZ = originZ;
		Cos = MathF.Cos(yaw);
		Sin = MathF.Sin(yaw);
		MinX = minX;
		MinY = minY;
		MinZ = minZ;
		MaxX = maxX;
		MaxY = maxY;
		MaxZ = maxZ;
	}

	internal bool ContainsXz(float x, float z)
	{
		float num = x - OriginX;
		float num2 = z - OriginZ;
		float num3 = num * Cos - num2 * Sin;
		float num4 = num * Sin + num2 * Cos;
		if (num3 >= MinX && num3 <= MaxX && num4 >= MinZ)
		{
			return num4 <= MaxZ;
		}
		return false;
	}

	internal bool ContainsY(float y)
	{
		if (y >= MinY)
		{
			return y <= MaxY;
		}
		return false;
	}

	internal float GapY(float y)
	{
		if (!(y < MinY))
		{
			if (!(y > MaxY))
			{
				return 0f;
			}
			return y - MaxY;
		}
		return MinY - y;
	}
}
