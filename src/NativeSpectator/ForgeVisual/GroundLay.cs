using System;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using UnityEngine;

namespace ForgeVisual;

internal sealed class GroundLay
{
	private const float WallCheck = 0.5f;

	private const float RiserMin = 0.06f;

	private const float HiddenFollow = 0.2f;

	private const float Walkable = 0.5f;

	private const float Lift = 0.03f;

	private const float Inset = 0.02f;

	private const float SideLight = 0.6f;

	private const float VoidLight = 0.5f;

	private const float ShadowRun = 3f;

	private const float Steep = 0.5f;

	private const float SteepAcross = 0.85f;

	private const byte Flat = 0;

	private const byte Riser = 1;

	private const byte Wall = 2;

	private readonly int _spokes;

	private readonly int _rings;

	private readonly int _slots;

	private float _radius;

	private readonly Vector3[] _direction;

	private readonly float[] _spacing;

	private Vector3 _right = Vector3.right;

	private Vector3 _forward = Vector3.forward;

	private readonly float[] _height;

	private readonly float[] _light;

	private readonly bool[] _open;

	private readonly byte[] _kind;

	private readonly float[] _edge;

	private readonly float[] _distance;

	private readonly int[] _used;

	private readonly int[] _edges;

	private readonly int[] _edgeAt;

	private readonly Vector3[] Vertices;

	private readonly Vector2[] Uvs;

	private readonly Vector2[] Drapes;

	private readonly Color32[] Colours;

	private readonly int[] Triangles;

	private readonly Il2CppStructArray<Vector3> _vertices;

	private readonly Il2CppStructArray<Vector2> _uvs;

	private readonly Il2CppStructArray<Vector2> _drapes;

	private readonly Il2CppStructArray<Color32> _colours;

	private readonly Il2CppStructArray<int> _triangles;

	internal readonly Mesh Mesh;

	internal bool InUse;

	internal int Spokes => _spokes;

	internal int Rings => _rings;

	internal GroundLay(string name, int spokes, int rings)
	{
		_radius = 1f;
		_spokes = spokes;
		_rings = rings;
		_slots = rings * 3;
		_direction = new Vector3[spokes];
		_spacing = new float[spokes];
		Disc(1f);
		_height = new float[spokes * (rings + 1)];
		_light = new float[spokes * (rings + 1)];
		_open = new bool[spokes * (rings + 1)];
		_kind = new byte[spokes * rings];
		_edge = new float[spokes * rings];
		_distance = new float[1 + spokes * _slots + spokes];
		_used = new int[spokes];
		_edges = new int[spokes];
		_edgeAt = new int[spokes * rings];
		int num = 1 + spokes * _slots + spokes;
		Vertices = new Vector3[num];
		Uvs = new Vector2[num];
		Drapes = new Vector2[num];
		Colours = new Color32[num];
		Triangles = new int[spokes * 3 * (3 + 2 * _slots + 2 * rings)];
		_vertices = new Il2CppStructArray<Vector3>(num);
		_uvs = new Il2CppStructArray<Vector2>(num);
		_drapes = new Il2CppStructArray<Vector2>(num);
		_colours = new Il2CppStructArray<Color32>(num);
		_triangles = new Il2CppStructArray<int>(Triangles.Length);
		Mesh = new Mesh
		{
			name = name,
			hideFlags = HideFlags.HideAndDontSave
		};
		Mesh.MarkDynamic();
	}

	internal void Lay(Vector3 centre, float radius, float extent)
	{
		_radius = Math.Max(0.05f, radius);
		Disc(Math.Max(0.05f, extent));
		Build(centre);
	}

	internal void LayStrip(Vector3 centre, Vector3 forward, float halfWidth, float halfLength, float margin)
	{
		_radius = Math.Max(0.05f, halfWidth);
		_forward = new Vector3(forward.x, 0f, forward.z).normalized;
		if (_forward.sqrMagnitude < 0.5f)
		{
			_forward = Vector3.forward;
		}
		_right = new Vector3(_forward.z, 0f, 0f - _forward.x);
		float num = _radius + margin;
		float num2 = Math.Max(0.05f, halfLength) + margin;
		int num3 = Math.Max(1, (int)Math.Round((float)_spokes * num / (2f * (num + num2))));
		int num4 = Math.Max(1, _spokes / 2 - num3);
		num3 = _spokes / 2 - num4;
		int s = 0;
		Side(ref s, num, num2, num, 0f - num2, num4);
		Side(ref s, num, 0f - num2, 0f - num, 0f - num2, num3);
		Side(ref s, 0f - num, 0f - num2, 0f - num, num2, num4);
		Side(ref s, 0f - num, num2, num, num2, _spokes - s);
		Build(centre);
	}

	private void Side(ref int s, float x0, float y0, float x1, float y1, int count)
	{
		int num = 0;
		while (num < count)
		{
			float num2 = (float)num / (float)count;
			Vector3 vector = _right * (x0 + (x1 - x0) * num2) + _forward * (y0 + (y1 - y0) * num2);
			float magnitude = vector.magnitude;
			_direction[s] = vector / magnitude;
			_spacing[s] = magnitude / (float)_rings;
			num++;
			s++;
		}
	}

	private void Disc(float extent)
	{
		_right = Vector3.right;
		_forward = Vector3.forward;
		for (int i = 0; i < _spokes; i++)
		{
			float f = (float)i * (float)Math.PI * 2f / (float)_spokes;
			_direction[i] = new Vector3(Mathf.Sin(f), 0f, Mathf.Cos(f));
			_spacing[i] = extent / (float)_rings;
		}
	}

	private void Build(Vector3 centre)
	{
		int worldMask = Scene.WorldMask;
		int num = _rings + 1;
		RaycastHit hitInfo;
		float num2 = (Physics.Raycast(centre + Vector3.up * 0.9f, Vector3.down, out hitInfo, 2.2f, worldMask, QueryTriggerInteraction.Ignore) ? (hitInfo.point.y - centre.y) : 0f);
		for (int i = 0; i < _spokes; i++)
		{
			Vector3 vector = _direction[i];
			float num3 = _spacing[i];
			int num4 = i * num;
			float num5 = float.MaxValue;
			float num6 = float.MaxValue;
			if (Physics.Raycast(centre + Vector3.up * (num2 + 0.5f), vector, out var hitInfo2, num3 * (float)_rings, worldMask, QueryTriggerInteraction.Ignore))
			{
				num5 = hitInfo2.distance;
				if (hitInfo2.normal.y < 0.5f)
				{
					num6 = hitInfo2.distance;
				}
			}
			float num7 = num2;
			float num8 = 1f;
			float num9 = 0f;
			bool flag = true;
			_height[num4] = num2;
			_light[num4] = 1f;
			_open[num4] = true;
			for (int j = 1; j <= _rings; j++)
			{
				float num10 = num3 * (float)(j - 1);
				float num11 = num3 * (float)j;
				int num12 = i * _rings + j - 1;
				_kind[num12] = 0;
				if (flag)
				{
					float num13 = -1f;
					bool flag2 = Math.Abs(num7 - num2) < 0.25f;
					if (!flag2 || !(num5 > num11))
					{
						RaycastHit hitInfo3;
						if (flag2 && num6 > num10 && num6 <= num11)
						{
							num13 = num6;
						}
						else if (Physics.Raycast(centre + vector * num10 + Vector3.up * (num7 + 0.5f), vector, out hitInfo3, num3, worldMask, QueryTriggerInteraction.Ignore) && hitInfo3.normal.y < 0.5f)
						{
							num13 = num10 + hitInfo3.distance;
						}
					}
					if (num13 >= 0f)
					{
						_kind[num12] = 2;
						_edge[num12] = Math.Max(num10, num13 - 0.02f);
						flag = false;
					}
				}
				float num14 = num7;
				RaycastHit hitInfo4;
				bool flag3 = Physics.Raycast(centre + vector * num11 + Vector3.up * (num7 + 0.9f), Vector3.down, out hitInfo4, 2.2f, worldMask, QueryTriggerInteraction.Ignore);
				if (flag3)
				{
					num14 = hitInfo4.point.y - centre.y;
					if (num14 > num7 + 0.5f && Physics.Raycast(hitInfo4.point + Vector3.down * 0.05f, Vector3.down, out var hitInfo5, num14 - num7 + 1.3f, worldMask, QueryTriggerInteraction.Ignore))
					{
						num14 = hitInfo5.point.y - centre.y;
					}
				}
				if (flag)
				{
					float num15 = num14 - num7;
					if (flag3 && Math.Abs(num15) > 0.06f)
					{
						float num16 = -1f;
						RaycastHit hitInfo7;
						if (num15 > 0f)
						{
							if (Physics.Raycast(centre + vector * num10 + Vector3.up * (num7 + 0.05f), vector, out var hitInfo6, num3, worldMask, QueryTriggerInteraction.Ignore) && hitInfo6.normal.y < 0.5f)
							{
								num16 = num10 + hitInfo6.distance - 0.02f;
							}
						}
						else if (Physics.Raycast(centre + vector * num11 + Vector3.up * (num14 + 0.05f), -vector, out hitInfo7, num3, worldMask, QueryTriggerInteraction.Ignore) && hitInfo7.normal.y < 0.5f)
						{
							num16 = num11 - hitInfo7.distance + 0.02f;
						}
						if (num16 >= 0f)
						{
							_kind[num12] = 1;
							_edge[num12] = Mathf.Clamp(num16, num10, num11);
							num9 += num15;
						}
					}
					num8 = ((!flag3) ? 0.5f : ((Math.Abs(num9) > 0.06f) ? 0.6f : 1f));
				}
				else if (!flag3 || Math.Abs(num14 - num7) > 0.2f)
				{
					num14 = num7;
				}
				num7 = num14;
				_height[num4 + j] = num7;
				_light[num4 + j] = num8;
				_open[num4 + j] = flag;
			}
		}
		FillShadows(centre, num, worldMask);
		Write(num2, num);
		Stitch();
		for (int k = 0; k < Vertices.Length; k++)
		{
			_vertices[k] = Vertices[k];
			_uvs[k] = Uvs[k];
			_drapes[k] = Drapes[k];
			_colours[k] = Colours[k];
		}
		for (int l = 0; l < Triangles.Length; l++)
		{
			_triangles[l] = Triangles[l];
		}
		Mesh.vertices = _vertices;
		Mesh.uv = _uvs;
		Mesh.uv2 = _drapes;
		Mesh.colors32 = _colours;
		Mesh.triangles = _triangles;
		Mesh.RecalculateBounds();
	}

	private void FillShadows(Vector3 centre, int samples, int mask)
	{
		for (int i = 1; i <= _rings; i++)
		{
			int num = -1;
			for (int j = 0; j < _spokes; j++)
			{
				if (num >= 0)
				{
					break;
				}
				if (_open[j * samples + i])
				{
					num = j;
				}
			}
			if (num < 0)
			{
				continue;
			}
			int num2 = 1;
			while (num2 < _spokes)
			{
				if (_open[(num + num2) % _spokes * samples + i])
				{
					num2++;
					continue;
				}
				int k;
				for (k = 0; num2 + k < _spokes && !_open[(num + num2 + k) % _spokes * samples + i]; k++)
				{
				}
				if (Run(i, (num + num2 - 1) % _spokes, k) <= 3f)
				{
					Fill(centre, samples, mask, i, (num + num2 - 1) % _spokes, k, 1);
					Fill(centre, samples, mask, i, (num + num2 + k) % _spokes, k, -1);
				}
				num2 += k;
			}
		}
	}

	private Vector3 Spot(int s, int k)
	{
		return _direction[s] * (_spacing[s] * (float)k);
	}

	private float Run(int k, int from, int steps)
	{
		float num = 0f;
		for (int i = 0; i < steps; i++)
		{
			num += (Spot((from + i + 1) % _spokes, k) - Spot((from + i) % _spokes, k)).magnitude;
		}
		return num;
	}

	private void Fill(Vector3 centre, int samples, int mask, int k, int from, int count, int way)
	{
		for (int i = 1; i <= count; i++)
		{
			int num = ((from + way) % _spokes + _spokes) % _spokes;
			int num2 = num * samples + k;
			if (_open[num2])
			{
				break;
			}
			float num3 = _height[from * samples + k];
			if (Math.Abs(_height[num2] - num3) > 0.5f)
			{
				break;
			}
			Vector3 vector = Vector3.up * (num3 + 0.5f);
			if (Physics.Linecast(centre + Spot(from, k) + vector, centre + Spot(num, k) + vector, mask, QueryTriggerInteraction.Ignore))
			{
				break;
			}
			_open[num2] = true;
			_light[num2] = _light[from * samples + k];
			from = num;
		}
	}

	private void Write(float baseY, int samples)
	{
		Vertices[0] = Vector3.up * (baseY + 0.03f);
		Uvs[0] = Vector2.zero;
		Drapes[0] = Vector2.zero;
		Colours[0] = new Color32(byte.MaxValue, byte.MaxValue, byte.MaxValue, byte.MaxValue);
		for (int i = 0; i < _spokes; i++)
		{
			int j = 0;
			_edges[i] = 0;
			for (int k = 1; k <= _rings; k++)
			{
				int num = i * samples + k - 1;
				int num2 = num + 1;
				int num3 = i * _rings + k - 1;
				if (_kind[num3] != 0)
				{
					_edgeAt[i * _rings + _edges[i]++] = j;
					if (_kind[num3] == 1)
					{
						float num4 = Math.Abs(_height[num2] - _height[num]);
						Put(i, j++, _edge[num3], _height[num], _light[num], _open[num], 0f, num4);
						Put(i, j++, _edge[num3], _height[num2], _light[num2], _open[num2], num4, num4);
					}
					else
					{
						Put(i, j++, _edge[num3], _height[num], _light[num], _open[num], 0f, 0f);
						Put(i, j++, _edge[num3], _height[num], _light[num], open: false, 0f, 0f);
					}
				}
				Put(i, j++, _spacing[i] * (float)k, _height[num2], _light[num2], _open[num2], 0f, 0f);
			}
			_used[i] = j;
			int num5 = 1 + _spokes * _slots + i;
			Vertices[num5] = Vertices[0];
			Uvs[num5] = Vector2.zero;
			Drapes[num5] = Vector2.zero;
			Colours[num5] = new Color32(byte.MaxValue, 0, byte.MaxValue, 0);
			_distance[num5] = 0f;
			for (; j < _slots; j++)
			{
				int num6 = 1 + i * _slots + j;
				Vertices[num6] = Vertices[0];
				Uvs[num6] = default(Vector2);
				Drapes[num6] = default(Vector2);
				Colours[num6] = new Color32
				{
					r = byte.MaxValue,
					b = byte.MaxValue
				};
				_distance[num6] = 0f;
			}
		}
	}

	private void Put(int spoke, int slot, float r, float y, float light, bool open, float up, float drop)
	{
		int num = 1 + spoke * _slots + slot;
		Vector3 vector = _direction[spoke];
		float num2 = vector.x * r;
		float num3 = vector.z * r;
		Vertices[num] = new Vector3
		{
			x = num2,
			y = y + 0.03f,
			z = num3
		};
		Uvs[num] = new Vector2
		{
			x = (num2 * _right.x + num3 * _right.z) / _radius,
			y = (num2 * _forward.x + num3 * _forward.z) / _radius
		};
		Drapes[num] = new Vector2
		{
			x = up,
			y = drop
		};
		Colours[num] = new Color32
		{
			r = byte.MaxValue,
			g = (byte)(open ? byte.MaxValue : 0),
			b = byte.MaxValue,
			a = (byte)Math.Round(light * 255f)
		};
		_distance[num] = r / _spacing[spoke];
	}

	private void Stitch()
	{
		int num = 0;
		for (int i = 0; i < _spokes; i++)
		{
			int num2 = (i + 1) % _spokes;
			Triangles[num++] = 0;
			Triangles[num++] = 1 + i * _slots;
			Triangles[num++] = 1 + num2 * _slots;
			int num3 = ((_edges[i] >= _edges[num2]) ? i : num2);
			int num4 = ((num3 == i) ? num2 : i);
			int num5 = _edges[num3] - _edges[num4];
			int num6 = 1 + num3 * _slots;
			int num7 = 1 + num4 * _slots;
			int lastA = num6 + _used[num3] - 1;
			int num8 = num7 + _used[num4] - 1;
			if (num5 > 1)
			{
				num = Zip(num, num6, lastA, num7, num8, 0.85f);
				continue;
			}
			int num9 = num6;
			int num10 = num7;
			for (int j = 0; j < _edges[num4]; j++)
			{
				int num11 = num6 + _edgeAt[num3 * _rings + j];
				int num12 = num7 + _edgeAt[num4 * _rings + j];
				if (num11 > num9 || num12 > num10)
				{
					num = Zip(num, num9, num11, num10, num12, 0.5f);
				}
				Triangles[num++] = num11;
				Triangles[num++] = num11 + 1;
				Triangles[num++] = num12;
				Triangles[num++] = num12;
				Triangles[num++] = num11 + 1;
				Triangles[num++] = num12 + 1;
				num9 = num11 + 1;
				num10 = num12 + 1;
			}
			if (num5 == 1)
			{
				int num13 = num6 + _edgeAt[num3 * _rings + _edges[num4]];
				int num14 = 1 + _spokes * _slots + i;
				Vertices[num14] = new Vector3
				{
					x = Vertices[num8].x,
					y = Vertices[num13 + 1].y,
					z = Vertices[num8].z
				};
				Uvs[num14] = Uvs[num8];
				Drapes[num14] = Drapes[num13 + 1];
				Colours[num14] = Colours[num13 + 1];
				_distance[num14] = _distance[num8];
				if (num13 > num9 || num8 > num10)
				{
					num = Zip(num, num9, num13, num10, num8, 0.5f);
				}
				Triangles[num++] = num13;
				Triangles[num++] = num13 + 1;
				Triangles[num++] = num8;
				Triangles[num++] = num8;
				Triangles[num++] = num13 + 1;
				Triangles[num++] = num14;
				num = Zip(num, num13 + 1, lastA, num14, num14, 0.5f);
			}
			else
			{
				num = Zip(num, num9, lastA, num10, num8, 0.5f);
			}
		}
		while (num < Triangles.Length)
		{
			Triangles[num++] = 0;
		}
	}

	private int Zip(int n, int a, int lastA, int b, int lastB, float steep)
	{
		while (a < lastA || b < lastB)
		{
			int num = ((b < lastB && (a >= lastA || !(_distance[a + 1] <= _distance[b + 1]))) ? (++b) : (++a));
			int num2 = ((num == a) ? (a - 1) : a);
			int num3 = ((num == b) ? (b - 1) : b);
			Vector3 vector = Vertices[num2];
			Vector3 vector2 = Vertices[num3];
			Vector3 vector3 = Vertices[num];
			float num4 = vector2.x - vector.x;
			float num5 = vector2.y - vector.y;
			float num6 = vector2.z - vector.z;
			float num7 = vector3.x - vector.x;
			float num8 = vector3.y - vector.y;
			float num9 = vector3.z - vector.z;
			float num10 = num5 * num9 - num6 * num8;
			float num11 = num6 * num7 - num4 * num9;
			float num12 = num4 * num8 - num5 * num7;
			if (!(Math.Abs(num11) < steep * MathF.Sqrt(num10 * num10 + num11 * num11 + num12 * num12)))
			{
				Triangles[n++] = num2;
				Triangles[n++] = num3;
				Triangles[n++] = num;
			}
		}
		return n;
	}
}
