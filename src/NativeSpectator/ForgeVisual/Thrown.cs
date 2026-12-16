using UnityEngine;

namespace ForgeVisual;

public readonly struct Thrown
{
	private readonly Vector3 _origin;

	private readonly Vector3 _velocity;

	private readonly Vector3 _axis;

	private readonly Quaternion _rotation;

	private readonly float _spin;

	private readonly float _gravity;

	public float FlightSeconds { get; }

	public Thrown(Vector3 origin, Quaternion rotation, Vector3 velocity, Vector3 spinAxis, float spinDegrees, float groundY, float gravity = 9.81f)
	{
		_origin = origin;
		_rotation = rotation;
		_velocity = velocity;
		_spin = spinDegrees;
		_gravity = Mathf.Max(0.01f, gravity);
		_axis = ((spinAxis.sqrMagnitude > 1E-08f) ? spinAxis.normalized : Vector3.up);
		float b = origin.y - groundY;
		float f = velocity.y * velocity.y + 2f * _gravity * Mathf.Max(0f, b);
		FlightSeconds = (velocity.y + Mathf.Sqrt(f)) / _gravity;
	}

	public static Vector3 Arc(Vector3 from, Vector3 to, float apex, float progress)
	{
		return At(from, to - from + Vector3.up * (4f * apex), 8f * apex, Mathf.Clamp01(progress));
	}

	private static Vector3 At(Vector3 origin, Vector3 velocity, float gravity, float t)
	{
		return origin + velocity * t + Vector3.down * (0.5f * gravity * t * t);
	}

	public void Pose(float seconds, out Vector3 position, out Quaternion rotation)
	{
		float num = Mathf.Clamp(seconds, 0f, FlightSeconds);
		position = At(_origin, _velocity, _gravity, num);
		rotation = Quaternion.AngleAxis(_spin * num, _axis) * _rotation;
	}
}
