using System;
using System.Collections.Generic;

namespace ForgeVisual;

public sealed class ChainShape
{
	internal readonly List<int> Parent = new List<int>();

	internal readonly List<double> Length = new List<double>();

	internal readonly List<double> Mass = new List<double>();

	internal readonly List<double> Bend = new List<double>();

	internal readonly List<double> Radius = new List<double>();

	internal readonly List<ChainLimit?> Limit = new List<ChainLimit?>();

	internal readonly List<double> Dir = new List<double>();

	internal readonly List<bool> Rigid = new List<bool>();

	internal readonly List<int> Side = new List<int>();

	internal readonly double[] BoundTurn = new double[4] { 0.0, 0.0, 0.0, 1.0 };

	public int Count => Parent.Count;

	public void Bound(double x, double y, double z, double w)
	{
		double num = Math.Sqrt(x * x + y * y + z * z + w * w);
		if (!(num > 0.0))
		{
			throw new ArgumentException("a rotation needs a length");
		}
		BoundTurn[0] = x / num;
		BoundTurn[1] = y / num;
		BoundTurn[2] = z / num;
		BoundTurn[3] = w / num;
	}

	public int AddRoot(double x, double y, double z)
	{
		return Push(-1, 0.0, x, y, z, 0.0, 0.0, 0.0, rigid: false, null);
	}

	public int Add(int parent, double length, double dx, double dy, double dz, double mass = 1.0, double bend = 1.0, double radius = -1.0, bool rigid = false, ChainLimit? limit = null)
	{
		if (parent < 0 || parent >= Count)
		{
			throw new ArgumentOutOfRangeException("parent");
		}
		double num = Math.Sqrt(dx * dx + dy * dy + dz * dz);
		if (!(num > 0.0) || !(length > 0.0) || !(mass > 0.0))
		{
			throw new ArgumentException("a node needs a length, a direction and a mass");
		}
		return Push(parent, length, dx / num, dy / num, dz / num, mass, bend, radius, rigid, limit);
	}

	public void Link(int a, int b)
	{
		if (a == b || a < 0 || b < 0 || a >= Count || b >= Count)
		{
			throw new ArgumentOutOfRangeException("b");
		}
		Side.Add(a);
		Side.Add(b);
	}

	public void LinkSide(IReadOnlyList<int[]> strands, bool loop)
	{
		for (int i = 0; i + 1 < strands.Count || (loop && strands.Count > 2 && i < strands.Count); i++)
		{
			int[] array = strands[i];
			int[] array2 = strands[(i + 1) % strands.Count];
			for (int j = 1; j < Math.Min(array.Length, array2.Length); j++)
			{
				Link(array[j], array2[j]);
			}
		}
	}

	private int Push(int parent, double length, double x, double y, double z, double mass, double bend, double radius, bool rigid, ChainLimit? limit)
	{
		Parent.Add(parent);
		Length.Add(length);
		Mass.Add(mass);
		Bend.Add(bend);
		Radius.Add(radius);
		Rigid.Add(rigid);
		Limit.Add(limit);
		Dir.Add(x);
		Dir.Add(y);
		Dir.Add(z);
		return Count - 1;
	}
}
