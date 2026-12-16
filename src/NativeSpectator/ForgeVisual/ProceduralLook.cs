using System;
using UnityEngine;

namespace ForgeVisual;

public sealed class ProceduralLook
{
	private readonly float[] _values = new float[8];

	private readonly Color[] _colours = new Color[4];

	private float _scale = 1f;

	private float _rotation;

	private float _spin;

	private float _intensity = 1f;

	public ProceduralProgram Program { get; private set; }

	public int Version { get; private set; }

	public float Scale
	{
		get
		{
			return _scale;
		}
		set
		{
			Change(ref _scale, Procedural.Catalog.Transform[0].Clamp(value));
		}
	}

	public float Rotation
	{
		get
		{
			return _rotation;
		}
		set
		{
			Change(ref _rotation, Procedural.Catalog.Transform[1].Clamp(value));
		}
	}

	public float Spin
	{
		get
		{
			return _spin;
		}
		set
		{
			Change(ref _spin, Procedural.Catalog.Transform[2].Clamp(value));
		}
	}

	public float Intensity
	{
		get
		{
			return _intensity;
		}
		set
		{
			Change(ref _intensity, Procedural.Catalog.Transform[3].Clamp(value));
		}
	}

	public ProceduralLook(ProceduralProgram program)
	{
		Use(program);
	}

	public void Use(ProceduralProgram program)
	{
		Program = program ?? throw new ArgumentNullException("program");
		Array.Clear(_values, 0, _values.Length);
		foreach (ProceduralParam param in program.Params)
		{
			_values[param.Index] = param.Default;
		}
		for (int i = 0; i < _colours.Length; i++)
		{
			_colours[i] = Color.clear;
		}
		foreach (ProceduralColour colour in program.Colours)
		{
			_colours[colour.Index] = new Color(colour.Default[0], colour.Default[1], colour.Default[2], colour.Default[3]);
		}
		Version++;
	}

	public float Get(int index)
	{
		return _values[Checked(index, Program.Params.Count, "number")];
	}

	public void Set(int index, float value)
	{
		float num = Program.Params[Checked(index, Program.Params.Count, "number")].Clamp(value);
		if (_values[index] != num)
		{
			_values[index] = num;
			Version++;
		}
	}

	public Color Colour(int slot)
	{
		return _colours[Checked(slot, Program.Colours.Count, "colour")];
	}

	public void SetColour(int slot, Color colour)
	{
		if (!(_colours[Checked(slot, Program.Colours.Count, "colour")] == colour))
		{
			_colours[slot] = colour;
			Version++;
		}
	}

	private void Change(ref float field, float value)
	{
		if (field != value)
		{
			field = value;
			Version++;
		}
	}

	private static int Checked(int index, int count, string what)
	{
		if (index < 0 || index >= count)
		{
			throw new ArgumentOutOfRangeException("index", index, "the program has " + count + " " + what + ((count == 1) ? "" : "s"));
		}
		return index;
	}

	public void Apply(Material material, float time)
	{
		material.SetInt(Procedural.ProgramId, Program.Index);
		material.SetVector(Procedural.P0, new Vector4(_values[0], _values[1], _values[2], _values[3]));
		material.SetVector(Procedural.P1, new Vector4(_values[4], _values[5], _values[6], _values[7]));
		for (int i = 0; i < _colours.Length; i++)
		{
			material.SetColor(Procedural.ColourIds[i], _colours[i]);
		}
		material.SetVector(Procedural.Xf, new Vector4(_scale, _rotation * ((float)Math.PI / 180f), _spin * ((float)Math.PI / 180f), _intensity));
		material.SetFloat(Procedural.TimeId, time);
	}
}
