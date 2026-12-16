using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace ForgeVisual;

public sealed class ProceduralPainter : IDisposable
{
	private readonly Material _material;

	private readonly CommandBuffer _buffer;

	private int _applied = -1;

	private Vector3 _view = Vector3.forward;

	private bool _viewDirty = true;

	public RenderTexture Target { get; }

	public ProceduralLook Look { get; }

	public Vector3 ViewDirection
	{
		get
		{
			return _view;
		}
		set
		{
			if (value != _view)
			{
				_view = value;
				_viewDirty = true;
			}
		}
	}

	public bool Disposed { get; private set; }

	internal ProceduralPainter(Mesh mesh, int submesh, RenderTexture target, ProceduralLook look, Material material, string label, bool clear)
	{
		Target = target;
		Look = look;
		_material = material;
		_buffer = new CommandBuffer
		{
			name = "ForgeVisual procedural " + label
		};
		_buffer.SetRenderTarget(new RenderTargetIdentifier(target));
		if (clear)
		{
			_buffer.ClearRenderTarget(clearDepth: false, clearColor: true, Color.clear);
		}
		_buffer.DrawMesh(mesh, Matrix4x4.identity, material, submesh, 0);
	}

	public void Paint(float time)
	{
		if (Disposed)
		{
			throw new ObjectDisposedException("ProceduralPainter");
		}
		if (_applied != Look.Version)
		{
			Look.Apply(_material, time);
			_applied = Look.Version;
		}
		else
		{
			_material.SetFloat(Procedural.TimeId, time);
		}
		if (_viewDirty)
		{
			_material.SetVector(Procedural.View, new Vector4(_view.x, _view.y, _view.z, 0f));
			_viewDirty = false;
		}
		RenderTexture active = RenderTexture.active;
		try
		{
			Graphics.ExecuteCommandBuffer(_buffer);
		}
		finally
		{
			RenderTexture.active = active;
		}
	}

	public void Dispose()
	{
		if (!Disposed)
		{
			Disposed = true;
			_buffer.Release();
			if (_material != null)
			{
				UnityEngine.Object.Destroy(_material);
			}
		}
	}
}
