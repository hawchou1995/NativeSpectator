using UnityEngine;

namespace ForgeVisual;

public struct SpriteSpawn
{
	public SpriteSheet Sheet;

	public SpriteFace Face;

	public FxBlend Blend;

	public Vector3 Position;

	public Vector3 Velocity;

	public Vector3 Normal;

	public float Life;

	public float Size0;

	public float Size1;

	public Color Colour0;

	public Color Colour1;

	public float Delay;

	public float Drag;

	public float Gravity;

	public float Spin;

	public float Rotation;

	public int Cell;

	public bool Flip;

	public float FlipFps;

	public int FlipFrames;

	public float FlipPhase;

	public float Aspect;

	public float Stretch;

	public float Hold;

	public float FadeIn;

	public int Priority;

	public SpriteEnd? OnEnd;

	public float EndScale;

	public static SpriteSpawn Of(SpriteSheet sheet, SpriteFace face, Vector3 position, float life, float size0, float size1, Color colour0, Color colour1)
	{
		SpriteSpawn result = default(SpriteSpawn);
		result.Sheet = sheet;
		result.Face = face;
		result.Blend = sheet.Blend;
		result.Position = position;
		result.Normal = Vector3.up;
		result.Life = life;
		result.Size0 = size0;
		result.Size1 = size1;
		result.Colour0 = colour0;
		result.Colour1 = colour1;
		result.Rotation = float.NaN;
		result.Cell = -1;
		result.Aspect = 1f;
		result.FadeIn = 0.06f;
		result.EndScale = 1f;
		return result;
	}
}
