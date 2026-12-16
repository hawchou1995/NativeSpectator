namespace ForgeUI;

internal readonly struct ClipTransform
{
	private readonly float _00;

	private readonly float _01;

	private readonly float _02;

	private readonly float _03;

	private readonly float _10;

	private readonly float _11;

	private readonly float _12;

	private readonly float _13;

	private readonly float _20;

	private readonly float _21;

	private readonly float _22;

	private readonly float _23;

	private readonly float _30;

	private readonly float _31;

	private readonly float _32;

	private readonly float _33;

	public ClipTransform(float m00, float m01, float m02, float m03, float m10, float m11, float m12, float m13, float m20, float m21, float m22, float m23, float m30, float m31, float m32, float m33)
	{
		_00 = m00;
		_01 = m01;
		_02 = m02;
		_03 = m03;
		_10 = m10;
		_11 = m11;
		_12 = m12;
		_13 = m13;
		_20 = m20;
		_21 = m21;
		_22 = m22;
		_23 = m23;
		_30 = m30;
		_31 = m31;
		_32 = m32;
		_33 = m33;
	}

	public static ClipTransform Combine(in ClipTransform view, in ClipTransform projection)
	{
		ClipTransform clipTransform = projection;
		ClipTransform clipTransform2 = view;
		return new ClipTransform(Dot(clipTransform._00, clipTransform._01, clipTransform._02, clipTransform._03, clipTransform2._00, clipTransform2._10, clipTransform2._20, clipTransform2._30), Dot(clipTransform._00, clipTransform._01, clipTransform._02, clipTransform._03, clipTransform2._01, clipTransform2._11, clipTransform2._21, clipTransform2._31), Dot(clipTransform._00, clipTransform._01, clipTransform._02, clipTransform._03, clipTransform2._02, clipTransform2._12, clipTransform2._22, clipTransform2._32), Dot(clipTransform._00, clipTransform._01, clipTransform._02, clipTransform._03, clipTransform2._03, clipTransform2._13, clipTransform2._23, clipTransform2._33), Dot(clipTransform._10, clipTransform._11, clipTransform._12, clipTransform._13, clipTransform2._00, clipTransform2._10, clipTransform2._20, clipTransform2._30), Dot(clipTransform._10, clipTransform._11, clipTransform._12, clipTransform._13, clipTransform2._01, clipTransform2._11, clipTransform2._21, clipTransform2._31), Dot(clipTransform._10, clipTransform._11, clipTransform._12, clipTransform._13, clipTransform2._02, clipTransform2._12, clipTransform2._22, clipTransform2._32), Dot(clipTransform._10, clipTransform._11, clipTransform._12, clipTransform._13, clipTransform2._03, clipTransform2._13, clipTransform2._23, clipTransform2._33), Dot(clipTransform._20, clipTransform._21, clipTransform._22, clipTransform._23, clipTransform2._00, clipTransform2._10, clipTransform2._20, clipTransform2._30), Dot(clipTransform._20, clipTransform._21, clipTransform._22, clipTransform._23, clipTransform2._01, clipTransform2._11, clipTransform2._21, clipTransform2._31), Dot(clipTransform._20, clipTransform._21, clipTransform._22, clipTransform._23, clipTransform2._02, clipTransform2._12, clipTransform2._22, clipTransform2._32), Dot(clipTransform._20, clipTransform._21, clipTransform._22, clipTransform._23, clipTransform2._03, clipTransform2._13, clipTransform2._23, clipTransform2._33), Dot(clipTransform._30, clipTransform._31, clipTransform._32, clipTransform._33, clipTransform2._00, clipTransform2._10, clipTransform2._20, clipTransform2._30), Dot(clipTransform._30, clipTransform._31, clipTransform._32, clipTransform._33, clipTransform2._01, clipTransform2._11, clipTransform2._21, clipTransform2._31), Dot(clipTransform._30, clipTransform._31, clipTransform._32, clipTransform._33, clipTransform2._02, clipTransform2._12, clipTransform2._22, clipTransform2._32), Dot(clipTransform._30, clipTransform._31, clipTransform._32, clipTransform._33, clipTransform2._03, clipTransform2._13, clipTransform2._23, clipTransform2._33));
		static float Dot(float a0, float a1, float a2, float a3, float b0, float b1, float b2, float b3)
		{
			return a0 * b0 + a1 * b1 + a2 * b2 + a3 * b3;
		}
	}

	public bool ToViewport(float x, float y, float z, out float viewportX, out float viewportY)
	{
		float num = _30 * x + _31 * y + _32 * z + _33;
		viewportX = (viewportY = 0f);
		if (num <= 0.0001f)
		{
			return false;
		}
		viewportX = ((_00 * x + _01 * y + _02 * z + _03) / num + 1f) * 0.5f;
		viewportY = ((_10 * x + _11 * y + _12 * z + _13) / num + 1f) * 0.5f;
		return true;
	}

	public bool ToViewportBehind(float x, float y, float z, out float viewportX, out float viewportY)
	{
		float num = _30 * x + _31 * y + _32 * z + _33;
		viewportX = (viewportY = 0f);
		if (num >= -0.0001f)
		{
			return false;
		}
		viewportX = ((_00 * x + _01 * y + _02 * z + _03) / num + 1f) * 0.5f;
		viewportY = ((_10 * x + _11 * y + _12 * z + _13) / num + 1f) * 0.5f;
		return true;
	}
}
