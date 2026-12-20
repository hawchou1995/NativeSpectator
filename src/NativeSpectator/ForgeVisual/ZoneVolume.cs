using System;
using System.Collections.Generic;
using ForgeCore;
using UnityEngine;

namespace ForgeVisual;

public sealed class ZoneVolume : IDisposable
{
	private readonly record struct Point(float X, float Y, float Z, float Spine = 0f);

	public const float LineWidth = 0.04f;

	public const float GlowCeiling = 4f;

	public const float SensorBodyShare = 0.25f;

	private static readonly int OpacityId = Shader.PropertyToID("_Opacity");

	private static readonly int GlowId = Shader.PropertyToID("_Glow");

	private static readonly int PulseId = Shader.PropertyToID("_Pulse");

	private static bool _shaderTried;

	private static Shader? _shader;

	private readonly ZoneShape _shape;

	private readonly GameObject _root;

	private readonly GameObject _body;

	private readonly Transform _rootTransform;

	private readonly Transform _bodyTransform;

	private readonly GameObject? _discObject;

	private readonly Material? _material;

	private readonly Material? _discMaterial;

	private readonly ZoneMesh? _volume;

	private readonly ZoneMesh? _disc;

	private readonly List<(LineRenderer Line, Point[] Points)> _lines = new List<(LineRenderer, Point[])>();

	private readonly bool _sensor;

	private Vector3 _position;

	private Quaternion _rotation;

	private bool _poseKnown;

	private bool _shown;

	private float _x = float.NaN;

	private float _y;

	private float _z;

	public Transform Root => _rootTransform;

	private ZoneVolume(string name, ZoneShape shape, ZoneLook? look)
	{
		_shape = shape;
		_root = new GameObject(name);
		try
		{
			_body = new GameObject("appearance");
			_body.transform.SetParent(_root.transform, worldPositionStays: false);
			_rootTransform = _root.transform;
			_bodyTransform = _body.transform;
			if (look.HasValue)
			{
				ZoneLook valueOrDefault = look.GetValueOrDefault();
				_material = new Material(LoadShader())
				{
					name = "ForgeVisual zone appearance",
					color = new Color(valueOrDefault.Red, valueOrDefault.Green, valueOrDefault.Blue, 1f)
				};
				float num = Math.Clamp(valueOrDefault.Opacity, 0f, 1f);
				_material.SetFloat(OpacityId, num);
				_material.SetFloat(GlowId, Math.Clamp(valueOrDefault.Glow, 0f, 4f));
				_material.SetFloat(PulseId, 1f);
				_sensor = valueOrDefault.Style == ZoneStyle.Sensor;
				if (valueOrDefault.Style == ZoneStyle.Outline)
				{
					BuildLines();
				}
				else
				{
					_volume = ZoneMesh.Create(shape);
					_body.AddComponent<MeshFilter>().sharedMesh = _volume.Mesh;
					if (_sensor)
					{
						_discMaterial = _material;
						_material = new Material(_discMaterial)
						{
							name = "ForgeVisual zone body"
						};
						_material.SetFloat(OpacityId, num * 0.25f);
					}
					_body.AddComponent<MeshRenderer>().sharedMaterial = _material;
					if (_sensor)
					{
						_disc = ZoneMesh.Create(shape, disc: true);
						_discObject = new GameObject("ground disc");
						_discObject.transform.SetParent(_root.transform, worldPositionStays: false);
						_discObject.transform.localPosition = new Vector3(0f, 0.01f, 0f);
						_discObject.AddComponent<MeshFilter>().sharedMesh = _disc.Mesh;
						_discObject.AddComponent<MeshRenderer>().sharedMaterial = _discMaterial;
					}
				}
			}
			_body.SetActive(value: false);
			_discObject?.SetActive(value: false);
		}
		catch
		{
			_volume?.Dispose();
			_disc?.Dispose();
			if (_material != null)
			{
				UnityEngine.Object.Destroy(_material);
			}
			if (_discMaterial != null)
			{
				UnityEngine.Object.Destroy(_discMaterial);
			}
			UnityEngine.Object.Destroy(_root);
			throw;
		}
	}

	public static ZoneVolume Create(string name, ZoneShape shape, ZoneLook? look)
	{
		return new ZoneVolume(name, shape, look);
	}

	public void SetPose(Vector3 position, Quaternion rotation)
	{
		if (!Gone())
		{
			if (!_poseKnown || !Same(_position, position))
			{
				_rootTransform.position = position;
				_position = position;
			}
			if (!_poseKnown || !Same(_rotation, rotation))
			{
				_bodyTransform.rotation = rotation;
				_rotation = rotation;
			}
			_poseKnown = true;
		}
	}

	public void SetShown(bool shown)
	{
		if (_shown != shown)
		{
			_body.SetActive(shown);
			_discObject?.SetActive(shown);
			_shown = shown;
		}
	}

	public void Resize(float sizeX, float sizeY, float sizeZ)
	{
		if (_x == sizeX && _y == sizeY && _z == sizeZ)
		{
			return;
		}
		_x = sizeX;
		_y = sizeY;
		_z = sizeZ;
		_volume?.Resize(sizeX, sizeY, sizeZ);
		_disc?.Resize(sizeX, sizeY, sizeZ);
		ZoneShape shape = _shape;
		bool flag = ((shape == ZoneShape.Sphere || shape == ZoneShape.Capsule) ? true : false);
		float num = (flag ? sizeX : sizeY);
		float num2 = ((_shape == ZoneShape.Box) ? sizeZ : sizeX);
		float num3 = ((_shape == ZoneShape.Capsule) ? Math.Max((sizeY - sizeX) / 2f, 0f) : 0f);
		for (int i = 0; i < _lines.Count; i++)
		{
			(LineRenderer Line, Point[] Points) tuple = _lines[i];
			LineRenderer item = tuple.Line;
			Point[] item2 = tuple.Points;
			for (int j = 0; j < item2.Length; j++)
			{
				Point point = item2[j];
				item.SetPosition(j, new Vector3(point.X * sizeX, point.Y * num + point.Spine * num3, point.Z * num2));
			}
		}
	}

	public void Pulse(double seconds)
	{
		if (_sensor && !(_material == null) && !(_discMaterial == null))
		{
			float value = (float)(0.75 + 0.25 * Math.Sin(seconds * Math.PI * 2.0));
			_material.SetFloat(PulseId, value);
			_discMaterial.SetFloat(PulseId, value);
		}
	}

	public void Dispose()
	{
		UnityEngine.Object.Destroy(_root);
		_volume?.Dispose();
		_disc?.Dispose();
		if (_material != null)
		{
			UnityEngine.Object.Destroy(_material);
		}
		if (_discMaterial != null)
		{
			UnityEngine.Object.Destroy(_discMaterial);
		}
	}

	private bool Gone()
	{
		if (!(_root == null) && !_root.WasCollected && !(_rootTransform == null) && !_rootTransform.WasCollected && !(_bodyTransform == null))
		{
			return _bodyTransform.WasCollected;
		}
		return true;
	}

	private void BuildLines()
	{
		if (_shape == ZoneShape.Box)
		{
			float[] array = new float[2] { -0.5f, 0.5f };
			foreach (float y in array)
			{
				Line(new Point[4]
				{
					new Point(-0.5f, y, -0.5f),
					new Point(0.5f, y, -0.5f),
					new Point(0.5f, y, 0.5f),
					new Point(-0.5f, y, 0.5f)
				});
			}
			array = new float[2] { -0.5f, 0.5f };
			foreach (float x in array)
			{
				float[] array2 = new float[2] { -0.5f, 0.5f };
				foreach (float z in array2)
				{
					Line(new Point[2]
					{
						new Point(x, -0.5f, z),
						new Point(x, 0.5f, z)
					}, closed: false);
				}
			}
		}
		else if (_shape == ZoneShape.Cylinder)
		{
			Circle(0, -0.5f);
			Circle(0, 0.5f);
			for (int k = 0; k < 4; k++)
			{
				float x2 = (float)k * (float)Math.PI / 2f;
				float x3 = MathF.Cos(x2) / 2f;
				float z2 = MathF.Sin(x2) / 2f;
				Line(new Point[2]
				{
					new Point(x3, -0.5f, z2),
					new Point(x3, 0.5f, z2)
				}, closed: false);
			}
		}
		else if (_shape == ZoneShape.Capsule)
		{
			Circle(0, 0f, 1f);
			Circle(0, 0f, -1f);
			Circle(1);
			Circle(2);
		}
		else
		{
			Circle(0);
			Circle(1);
			Circle(2);
		}
		void Circle(int plane, float height = 0f, float spine = 0f)
		{
			Point[] array3 = new Point[48];
			for (int l = 0; l < array3.Length; l++)
			{
				float x4 = (float)l * (float)Math.PI * 2f / (float)array3.Length;
				float num = MathF.Cos(x4) / 2f;
				float num2 = MathF.Sin(x4) / 2f;
				array3[l] = plane switch
				{
					1 => new Point(num, num2, 0f),
					0 => new Point(num, height, num2, spine),
					_ => new Point(0f, num2, num),
				};
				if (_shape == ZoneShape.Capsule && plane != 0)
				{
					array3[l] = array3[l]with
					{
						Spine = ((num2 >= 0f) ? 1 : (-1))
					};
				}
			}
			Line(array3);
		}
		void Line(Point[] points, bool closed = true)
		{
			GameObject gameObject = new GameObject("outline");
			gameObject.transform.SetParent(_body.transform, worldPositionStays: false);
			LineRenderer lineRenderer = gameObject.AddComponent<LineRenderer>();
			lineRenderer.useWorldSpace = false;
			lineRenderer.loop = closed;
			lineRenderer.sharedMaterial = _material;
			Color startColor = (lineRenderer.endColor = new Color(1f, 1f, 1f, 1f));
			lineRenderer.startColor = startColor;
			float startWidth = (lineRenderer.endWidth = 0.04f);
			lineRenderer.startWidth = startWidth;
			lineRenderer.positionCount = points.Length;
			_lines.Add((lineRenderer, points));
		}
	}

	private static Shader LoadShader()
	{
		if (_shader != null && !_shader.WasCollected)
		{
			return _shader;
		}
		if (_shaderTried)
		{
			throw new InvalidOperationException("ForgeVisual's zone shader could not be loaded earlier.");
		}
		_shaderTried = true;
		AssetBundle bundle = Assets.LoadBytes("HawChow.NativeSpectator.Core", "forgevisual-zone-shader", ZoneShaderBytes.Read()) ?? throw new InvalidOperationException("ForgeVisual's zone shader bundle cannot be loaded.");
		Shader? obj = Assets.Get<Shader>("HawChow.NativeSpectator.Core", bundle, "Assets/TriggerZone.shader") ?? throw new InvalidOperationException("ForgeVisual's zone shader asset is missing.");
		if (!obj.isSupported)
		{
			throw new InvalidOperationException("ForgeVisual's zone shader is not supported on this device.");
		}
		_shader = obj;
		return obj;
	}

	private static bool Same(Vector3 a, Vector3 b)
	{
		if (a.x == b.x && a.y == b.y)
		{
			return a.z == b.z;
		}
		return false;
	}

	private static bool Same(Quaternion a, Quaternion b)
	{
		if (a.x == b.x && a.y == b.y && a.z == b.z)
		{
			return a.w == b.w;
		}
		return false;
	}
}
