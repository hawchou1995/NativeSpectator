using System;
using ForgeCore;
using ForgeVisual;
using UnityEngine;

namespace ForgeUI;

internal sealed class ScreenPanels
{
	private readonly ScreenPanelsSpec _spec;

	private readonly int _stateId;

	private readonly ScreenLayer.User _user = new ScreenLayer.User();

	private GameObject? _fade;

	private GameObject? _seams;

	private GameObject?[] _panel = Array.Empty<GameObject>();

	private Mesh?[] _mesh = Array.Empty<Mesh>();

	private Material?[] _material = Array.Empty<Material>();

	private Material? _fadeMaterial;

	private Material? _coreMaterial;

	private Material? _outlineMaterial;

	private float _fadeShown = -1f;

	private float _seamShown = -1f;

	private int _generation = -1;

	private bool _failed;

	private readonly Action _preempted;

	public string Id { get; }

	public int Priority { get; }

	public int PanelCount => _spec.Panels.Count;

	internal ScreenPanels(string id, ScreenPanelsSpec spec, int priority)
	{
		Id = id;
		_spec = spec;
		Priority = priority;
		_stateId = Shader.PropertyToID(spec.StateProperty);
		_preempted = delegate
		{
			Park();
			_user.Use(on: false);
		};
	}

	public bool Warm()
	{
		if (!Build())
		{
			return false;
		}
		Active(_fade, on: true);
		GameObject[] panel = _panel;
		for (int i = 0; i < panel.Length; i++)
		{
			Active(panel[i], on: true);
		}
		Active(_seams, on: true);
		ScreenLayer.RenderOnce();
		Park();
		return true;
	}

	public void Fade(float alpha)
	{
		if (Prepare())
		{
			SetAlpha(_fadeMaterial, ref _fadeShown, alpha);
			Active(_fade, _fadeShown > 0f);
			Changed();
		}
	}

	public void Panel(int index, bool on, Vector4 state, float plainAlpha)
	{
		if (!Prepare() || index < 0 || index >= _panel.Length)
		{
			return;
		}
		if (on)
		{
			if (_spec.Shader == null)
			{
				_material[index].color = new Color(0f, 0f, 0f, Mathf.Clamp01(plainAlpha));
			}
			else
			{
				_material[index].SetVector(_stateId, state);
			}
		}
		Active(_panel[index], on);
		Changed();
	}

	public void Seams(float alpha)
	{
		if (Prepare())
		{
			SetAlpha(_coreMaterial, ref _seamShown, alpha);
			_outlineMaterial.color = new Color(0f, 0f, 0f, _spec.OutlineAlpha * Mathf.Clamp01(alpha));
			Active(_seams, _seamShown > 0.003f);
			Changed();
		}
	}

	public void Hide()
	{
		Release();
		if (_generation == ScreenLayer.Generation)
		{
			Park();
			_user.Use(on: false);
		}
	}

	private void Park()
	{
		Active(_fade, on: false);
		GameObject[] panel = _panel;
		for (int i = 0; i < panel.Length; i++)
		{
			Active(panel[i], on: false);
		}
		Active(_seams, on: false);
		_fadeShown = (_seamShown = -1f);
	}

	private void Changed()
	{
		bool flag = _fade.activeSelf || _seams.activeSelf;
		GameObject[] panel = _panel;
		foreach (GameObject gameObject in panel)
		{
			flag |= gameObject.activeSelf;
		}
		if (!flag)
		{
			Release();
		}
		else if (!Claim())
		{
			Park();
			flag = false;
		}
		_user.Use(flag);
	}

	private bool Claim()
	{
		if (ScreenLayer.Arbiter.Request(this, Id, Priority, Frame.UnscaledTime, _preempted) == ScreenGrant.Waiting)
		{
			return false;
		}
		return true;
	}

	private void Release()
	{
		ScreenLayer.Arbiter.Release(this);
	}

	private bool Prepare()
	{
		return Build();
	}

	private bool Build()
	{
		if (_failed || !ScreenLayer.Ensure())
		{
			return false;
		}
		if (_generation == ScreenLayer.Generation)
		{
			return true;
		}
		try
		{
			BuildPieces();
		}
		catch (Exception ex)
		{
			_failed = true;
			Plugin.Error("ui-screen-overlay-could-not-be-built", "Screen overlay '" + Id + "' could not be built and is off: " + ex);
			return false;
		}
		return true;
	}

	private void BuildPieces()
	{
		Destroy();
		_user.Reset();
		Shader shader = Shaders.Find("Sprites/Default") ?? throw new InvalidOperationException("the game has no Sprites/Default shader");
		Color colour = new Color(0f, 0f, 0f, 1f);
		_fadeMaterial = ScreenLayer.Material(shader, colour, 4000);
		_fade = ScreenLayer.Piece("Fade", ScreenLayer.Quad, _fadeMaterial);
		_fade.transform.localScale = new Vector3(ScreenLayer.Aspect * 1.05f, 1.05f, 1f);
		int count = _spec.Panels.Count;
		_panel = new GameObject[count];
		_mesh = new Mesh[count];
		_material = new Material[count];
		for (int i = 0; i < count; i++)
		{
			_material[i] = ScreenLayer.Material(_spec.Shader ?? shader, colour, 4000);
			if (_spec.Shader != null)
			{
				foreach (var (name, value) in _spec.Colours)
				{
					_material[i].SetColor(name, value);
				}
			}
			_mesh[i] = Polygon(_spec.Panels[i], Id + ".Panel" + i);
			_panel[i] = ScreenLayer.Piece("Panel" + i, _mesh[i], _material[i]);
		}
		_coreMaterial = ScreenLayer.Material(shader, _spec.SeamColour, 4100);
		_outlineMaterial = ScreenLayer.Material(shader, new Color(0f, 0f, 0f, _spec.OutlineAlpha), 4099);
		_seams = ScreenLayer.Group("Seams");
		for (int j = 0; j < _spec.Seams.Count; j++)
		{
			float[] array = _spec.Seams[j];
			if (array == null || array.Length != 4)
			{
				throw new ArgumentException("seam " + j + " needs four numbers");
			}
			Strip(ScreenLayer.Piece("SeamOutline" + j, ScreenLayer.Quad, _outlineMaterial, _seams), array, _spec.OutlinePixels);
			Strip(ScreenLayer.Piece("SeamCore" + j, ScreenLayer.Quad, _coreMaterial, _seams), array, _spec.SeamPixels);
		}
		_generation = ScreenLayer.Generation;
		Park();
	}

	private static Mesh Polygon(float[] corners, string name)
	{
		if (corners == null || corners.Length < 6 || corners.Length % 2 != 0)
		{
			throw new ArgumentException("panel " + name + " needs at least three corners");
		}
		int num = corners.Length / 2;
		Mesh mesh = new Mesh
		{
			name = name,
			hideFlags = HideFlags.HideAndDontSave
		};
		Vector3[] array = new Vector3[num];
		for (int i = 0; i < num; i++)
		{
			array[i] = ScreenLayer.At(corners[i * 2], corners[i * 2 + 1]);
		}
		int[] array2 = new int[(num - 2) * 3];
		for (int j = 0; j < num - 2; j++)
		{
			array2[j * 3] = 0;
			array2[j * 3 + 1] = j + 1;
			array2[j * 3 + 2] = j + 2;
		}
		mesh.vertices = array;
		mesh.triangles = array2;
		mesh.RecalculateBounds();
		return mesh;
	}

	private static void Strip(GameObject piece, float[] s, float px)
	{
		Vector3 vector = ScreenLayer.At(s[0], s[1]);
		Vector3 vector2 = ScreenLayer.At(s[2], s[3]);
		Vector3 vector3 = vector2 - vector;
		Transform transform = piece.transform;
		transform.localPosition = (vector + vector2) * 0.5f + new Vector3(0f, 0f, 1f);
		transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(vector3.y, vector3.x) * 57.29578f);
		transform.localScale = new Vector3(vector3.magnitude + px / (float)ScreenLayer.Height, px / (float)ScreenLayer.Height, 1f);
	}

	private static void SetAlpha(Material material, ref float shown, float alpha)
	{
		alpha = Mathf.Clamp01(alpha);
		if (!(Math.Abs(alpha - shown) < 0.004f) || (!(alpha > 0f) && !(shown <= 0f)))
		{
			shown = alpha;
			Color color = material.color;
			material.color = new Color(color.r, color.g, color.b, alpha);
		}
	}

	private static void Active(GameObject go, bool on)
	{
		if (go != null && go.activeSelf != on)
		{
			go.SetActive(on);
		}
	}

	private void Destroy()
	{
		Mesh[] mesh = _mesh;
		foreach (Mesh mesh2 in mesh)
		{
			if (mesh2 != null && !mesh2.WasCollected)
			{
				UnityEngine.Object.Destroy(mesh2);
			}
		}
		Material[] material = _material;
		foreach (Material material2 in material)
		{
			if (material2 != null && !material2.WasCollected)
			{
				UnityEngine.Object.Destroy(material2);
			}
		}
		material = new Material[3] { _fadeMaterial, _coreMaterial, _outlineMaterial };
		foreach (Material material3 in material)
		{
			if (material3 != null && !material3.WasCollected)
			{
				UnityEngine.Object.Destroy(material3);
			}
		}
		_fade = (_seams = null);
		_fadeMaterial = (_coreMaterial = (_outlineMaterial = null));
	}
}
