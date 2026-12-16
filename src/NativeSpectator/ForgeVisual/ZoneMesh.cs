using System;
using System.Collections.Generic;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using UnityEngine;

namespace ForgeVisual;

internal sealed class ZoneMesh : IDisposable
{
	private readonly Vector3[] _unit;

	private readonly Il2CppStructArray<Vector3> _vertices;

	private readonly float[] _spine;

	private readonly bool _disc;

	private readonly ZoneShape _shape;

	internal Mesh Mesh { get; }

	private ZoneMesh(ZoneShape shape, Vector3[] unit, float[] spine, int[] triangles, bool disc)
	{
		_shape = shape;
		_unit = unit;
		_spine = spine;
		_disc = disc;
		_vertices = new Il2CppStructArray<Vector3>(unit.Length);
		Color[] array = new Color[unit.Length];
		Array.Fill(array, new Color
		{
			r = 1f,
			g = 1f,
			b = 1f,
			a = 1f
		});
		Mesh = new Mesh
		{
			name = "ForgeVisual zone volume",
			vertices = _vertices,
			colors = new Il2CppStructArray<Color>(array),
			triangles = new Il2CppStructArray<int>(triangles)
		};
	}

	internal static ZoneMesh Create(ZoneShape shape, bool disc = false)
	{
		List<Vector3> points = new List<Vector3>();
		List<float> spine = new List<float>();
		List<int> triangles = new List<int>();
		if (disc || shape == ZoneShape.Cylinder)
		{
			int num = (disc ? 1 : 2);
			for (int i = 0; i < num; i++)
			{
				for (int j = 0; j < 48; j++)
				{
					float x2 = (float)j * (float)Math.PI * 2f / 48f;
					Add(MathF.Cos(x2) / 2f, disc ? 0f : ((float)i - 0.5f), MathF.Sin(x2) / 2f);
				}
			}
			int count = points.Count;
			Add(0f, disc ? 0f : (-0.5f), 0f);
			int count2 = points.Count;
			if (!disc)
			{
				Add(0f, 0.5f, 0f);
			}
			for (int k = 0; k < 48; k++)
			{
				int num2 = (k + 1) % 48;
				Face(count, k, num2);
				if (!disc)
				{
					Face(count2, 48 + num2, 48 + k);
					Face(k, 48 + k, num2);
					Face(num2, 48 + k, 48 + num2);
				}
			}
		}
		else if (shape == ZoneShape.Box)
		{
			for (int l = 0; l < 8; l++)
			{
				Add(((l & 1) == 0) ? (-0.5f) : 0.5f, ((l & 2) == 0) ? (-0.5f) : 0.5f, ((l & 4) == 0) ? (-0.5f) : 0.5f);
			}
			int[][] array = new int[6][]
			{
				new int[4] { 0, 1, 3, 2 },
				new int[4] { 4, 6, 7, 5 },
				new int[4] { 0, 4, 5, 1 },
				new int[4] { 2, 3, 7, 6 },
				new int[4] { 0, 2, 6, 4 },
				new int[4] { 1, 5, 7, 3 }
			};
			foreach (int[] array2 in array)
			{
				Face(array2[0], array2[1], array2[2]);
				Face(array2[0], array2[2], array2[3]);
			}
		}
		else
		{
			int num3 = ((shape == ZoneShape.Capsule) ? 18 : 17);
			for (int n = 0; n < num3; n++)
			{
				float x3 = (float)((shape == ZoneShape.Capsule && n > 8) ? (n - 1) : n) * (float)Math.PI / 16f;
				for (int num4 = 0; num4 < 48; num4++)
				{
					float x4 = (float)num4 * (float)Math.PI * 2f / 48f;
					Add(MathF.Sin(x3) * MathF.Cos(x4) / 2f, MathF.Cos(x3) / 2f, MathF.Sin(x3) * MathF.Sin(x4) / 2f, (n <= 8) ? 1 : (-1));
				}
			}
			for (int num5 = 0; num5 < num3 - 1; num5++)
			{
				for (int num6 = 0; num6 < 48; num6++)
				{
					int num7 = num5 * 48 + num6;
					int num8 = num5 * 48 + (num6 + 1) % 48;
					Face(num7, num8, num7 + 48);
					Face(num8, num8 + 48, num7 + 48);
				}
			}
		}
		return new ZoneMesh(shape, points.ToArray(), spine.ToArray(), triangles.ToArray(), disc);
		void Add(float x, float y, float z, float s = 0f)
		{
			points.Add(new Vector3
			{
				x = x,
				y = y,
				z = z
			});
			spine.Add(s);
		}
		void Face(int a, int b, int c)
		{
			triangles.Add(a);
			triangles.Add(b);
			triangles.Add(c);
			triangles.Add(c);
			triangles.Add(b);
			triangles.Add(a);
		}
	}

	internal void Resize(float sizeX, float sizeY, float sizeZ)
	{
		float num = sizeY;
		float num2 = sizeZ;
		ZoneShape shape = _shape;
		if ((uint)(shape - 1) <= 2u)
		{
			num2 = sizeX;
		}
		shape = _shape;
		if ((shape == ZoneShape.Sphere || shape == ZoneShape.Capsule) ? true : false)
		{
			num = sizeX;
		}
		float num3 = ((_shape == ZoneShape.Capsule) ? Math.Max((sizeY - sizeX) / 2f, 0f) : 0f);
		for (int i = 0; i < _unit.Length; i++)
		{
			Vector3 vector = _unit[i];
			_vertices[i] = new Vector3
			{
				x = vector.x * sizeX,
				y = (_disc ? 0f : (vector.y * num + _spine[i] * num3)),
				z = vector.z * num2
			};
		}
		Mesh.vertices = _vertices;
		Mesh.RecalculateBounds();
	}

	public void Dispose()
	{
		UnityEngine.Object.Destroy(Mesh);
	}
}
