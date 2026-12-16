using UnityEngine;

namespace ForgeVisual;

internal sealed class SpriteParticle
{
	internal Transform T;

	internal MeshRenderer R;

	internal MeshFilter F;

	internal bool Live;

	internal bool Shown;

	internal bool Attached;

	internal bool Drawn;

	internal SpriteSheet Sheet;

	internal SpriteFace Face;

	internal Vector3 Pos;

	internal Vector3 Vel;

	internal Vector3 Normal;

	internal float Drag;

	internal float Gravity;

	internal float Spin;

	internal float Rot;

	internal float Born;

	internal float Last;

	internal float Life;

	internal float T0;

	internal float FlipFps;

	internal float Size0;

	internal float Size1;

	internal float Aspect;

	internal float Stretch;

	internal float Hold;

	internal float FadeIn;

	internal float Cut;

	internal float EndScale;

	internal int FlipCount;

	internal int Cell;

	internal Color C0;

	internal Color C1;

	internal SpriteEnd? OnEnd;

	internal Vector3 PlacedAt;

	internal float PlacedTurn;

	internal float PlacedSize;

	internal Color Tint;
}
