using System;
using Enemies;
using ForgeCore;
using UnityEngine;

namespace ForgeUI;

public sealed class HudBearingArc : HudWidget
{
	private readonly BearingContacts _contacts;

	private HudCanvas? _canvas;

	private string? _rearSource;

	private int _rearCount = -1;

	private string _rearShown = "";

	private float _autoRadius;

	private float _autoEvery;

	private float _autoAt;

	internal override UIKitFont DefaultFont => UIKitFont.Tech;

	public float Radius { get; set; } = 300f;

	public float Span { get; set; } = 360f;

	public int Ticks { get; set; } = 4;

	public bool Ring { get; set; }

	public float Tail { get; set; } = 12f;

	public bool HideInView { get; set; }

	public Color HuntingColour { get; set; } = UIKitColors.Faded(UIKitColors.Red, 0.95f);

	public Color AwakeColour { get; set; } = UIKitColors.Faded(UIKitColors.Amber, 0.8f);

	public Color SleepColour { get; set; } = UIKitColors.Faded(UIKitColors.Teal, 0.45f);

	public Color TickColour { get; set; } = UIKitColors.Faded(UIKitColors.Cockpit, 0.16f);

	public Sprite? RearIcon { get; set; }

	public UIText RearText { get; set; } = UIText.Empty;

	public int RearMin { get; set; } = 2;

	public float RearArc { get; set; } = 40f;

	public float RearOffset { get; set; } = 332f;

	public bool Compass { get; set; }

	public bool CompassTeammates { get; set; } = true;

	public float CompassOffset { get; set; } = 30f;

	public Color BeaconColour { get; set; } = UIKitColors.Faded(UIKitColors.Orange, 0.95f);

	internal HudBearingArc(int capacity)
	{
		_contacts = new BearingContacts(capacity);
	}

	public void Begin()
	{
		_contacts.Begin();
	}

	public void AutoEnemies(float radius, float interval = 0.25f)
	{
		_autoRadius = Math.Max(1f, radius);
		_autoEvery = Math.Max(0.05f, interval);
		_autoAt = 0f;
	}

	public void StopAuto()
	{
		_autoRadius = 0f;
	}

	private void ScanEnemies(float now)
	{
		Camera camera = HudScreen.WorldCamera();
		if (camera == null)
		{
			return;
		}
		_autoAt = now + _autoEvery;
		_contacts.Begin();
		Vector3 position = camera.transform.position;
		float num = _autoRadius * _autoRadius;
		ReadOnlySpan<EnemyAgent> live = ForgeCore.Enemies.Live;
		for (int i = 0; i < live.Length; i++)
		{
			EnemyAgent enemyAgent = live[i];
			if (enemyAgent == null)
			{
				continue;
			}
			EnemyAlert enemyAlert = ForgeCore.Enemies.Alert(enemyAgent);
			if (enemyAlert == EnemyAlert.Off)
			{
				continue;
			}
			Vector3 position2 = enemyAgent.Position;
			float sqrMagnitude = (position2 - position).sqrMagnitude;
			if (!(sqrMagnitude > num))
			{
				float num2 = UIKit.Bearing(position2);
				if (!float.IsNaN(num2) && !_contacts.Add(num2, 1f - MathF.Sqrt(sqrMagnitude) / _autoRadius, enemyAlert))
				{
					break;
				}
			}
		}
	}

	public bool Add(float azimuth, float strength, EnemyAlert state)
	{
		return _contacts.Add(azimuth, strength, state);
	}

	internal override void Build(HudElement hud)
	{
		_canvas = new HudCanvas(hud);
	}

	internal override void Tick(HudElement hud, float now, float dt)
	{
		if (_canvas == null || !_canvas.Begin())
		{
			return;
		}
		if (_autoRadius > 0f && now >= _autoAt)
		{
			ScanEnemies(now);
		}
		float unit = _canvas.Unit;
		float num = Radius * unit;
		float num2 = Math.Clamp(Span, 10f, 360f);
		int num3 = Math.Max(0, Ticks);
		for (int i = 0; i < num3; i++)
		{
			float azimuth = ((num2 >= 360f) ? ((float)i * 360f / (float)num3) : ((0f - num2) / 2f + (float)i * num2 / (float)Math.Max(1, num3 - 1)));
			var (x, y, _) = Bearing.ArcPoint(azimuth, num - 5f * unit, num2);
			var (x2, y2, _) = Bearing.ArcPoint(azimuth, num + 5f * unit, num2);
			_canvas.Line(x, y, x2, y2, 1.4f * unit, TickColour);
		}
		if (Ring)
		{
			for (int j = 0; j < 72; j++)
			{
				var (x3, y3, _) = Bearing.ArcPoint((0f - num2) / 2f + num2 * (float)j / 72f, num, num2);
				var (x4, y4, _) = Bearing.ArcPoint((0f - num2) / 2f + num2 * (float)(j + 1) / 72f, num, num2);
				_canvas.Line(x3, y3, x4, y4, unit, UIKitColors.Faded(TickColour, 0.6f));
			}
		}
		float num4 = (HideInView ? ViewHalfAngle() : (-1f));
		for (int k = 0; k < _contacts.Count; k++)
		{
			float num5 = _contacts.Azimuth(k);
			if (num4 > 0f && Bearing.InView(num5, num4))
			{
				continue;
			}
			float num6 = _contacts.Strength(k);
			EnemyAlert enemyAlert = _contacts.State(k);
			Color colour = enemyAlert switch
			{
				EnemyAlert.Hunting => HuntingColour,
				EnemyAlert.Awake => AwakeColour,
				_ => SleepColour,
			};
			(float X, float Y, bool Inside) tuple5 = Bearing.ArcPoint(num5, num, num2);
			var (x5, y5, _) = tuple5;
			if (!tuple5.Inside)
			{
				colour = UIKitColors.Faded(colour, 0.6f);
			}
			float num7 = (4f + 4f * num6) * unit;
			_canvas.Sprite(UIKitSprites.Pixel, x5, y5, num7, num7, colour, 45f + num5);
			if (Tail > 0f && (int)enemyAlert >= 2)
			{
				Color colour2 = UIKitColors.Faded(colour, 0.5f);
				for (int l = -1; l <= 1; l += 2)
				{
					var (x6, y6, _) = Bearing.ArcPoint(num5 + (float)l * 2.5f, num, num2);
					var (num8, num9, _) = Bearing.ArcPoint(num5 + (float)l * (2.5f + Tail / 2f), num, num2);
					var (x7, y7, _) = Bearing.ArcPoint(num5 + (float)l * (2.5f + Tail), num, num2);
					_canvas.Line(x6, y6, num8, num9, 1.4f * unit, colour2);
					_canvas.Line(num8, num9, x7, y7, 1.4f * unit, UIKitColors.Faded(colour2, 0.4f));
				}
			}
		}
		if (Compass)
		{
			DrawCompass(num + CompassOffset * unit, num2, unit);
		}
		string text = Show(RearText);
		if (RearIcon != null || text.Length > 0)
		{
			int num10 = _contacts.Behind(EnemyAlert.Hunting, RearArc);
			if (num10 >= Math.Max(1, RearMin))
			{
				float y8 = (0f - RearOffset) * unit;
				Color colour3 = UIKitColors.Faded(UIKitColors.Red, 0.95f);
				if (RearIcon != null)
				{
					_canvas.Icon(RearIcon, 0f, y8, 40f * unit, 40f * unit, colour3);
				}
				if (text.Length > 0)
				{
					if ((object)text != _rearSource || num10 != _rearCount)
					{
						_rearSource = text;
						_rearCount = num10;
						_rearShown = text.Replace("{0}", NumberText.Count(num10));
					}
					if (RearIcon != null)
					{
						_canvas.Text(_rearShown, 28f * unit, y8, 14f, colour3, HudAlign.Left, bold: true);
					}
					else
					{
						_canvas.Text(_rearShown, 0f, y8, 14f, colour3, HudAlign.Centre, bold: true);
					}
				}
			}
		}
		_canvas.End();
	}

	private void DrawCompass(float radius, float span, float u)
	{
		GameCompass compass = UIKit.Compass;
		Color colour = UIKitColors.Faded(UIKitColors.Plate, 0.55f);
		Color color = UIKitColors.Faded(UIKitColors.Cockpit, 0.9f);
		for (int i = 0; i < compass.Count; i++)
		{
			CompassPoint compassPoint = compass.Get(i);
			if (float.IsFinite(compassPoint.Azimuth) && CompassPoints.Shown(compassPoint.Kind, CompassTeammates))
			{
				var (num, num2, flag) = Bearing.ArcPoint(compassPoint.Azimuth, radius, span);
				Color color2;
				if (compassPoint.PlayerColour || compassPoint.Mod)
				{
					color2 = new Color(compassPoint.R, compassPoint.G, compassPoint.B, 0.95f);
				}
				else
				{
					CompassPointKind kind = compassPoint.Kind;
					bool flag2 = (uint)((int)kind - 14) <= (uint)CompassPointKind.Enemy;
					color2 = (flag2 ? BeaconColour : color);
				}
				Color colour2 = color2;
				if (!flag)
				{
					colour2 = UIKitColors.Faded(colour2, 0.6f);
				}
				bool flag3 = compassPoint.Kind == CompassPointKind.Teammate;
				float num3 = (flag3 ? 5.5f : 7f) * u;
				_canvas.Plate(num, num2, 2f * num3 + 7f * u, 2f * num3 + 7f * u, 3f * u, colour);
				ReadOnlySpan<float> readOnlySpan = CompassPoints.Glyph(compassPoint.Kind);
				for (int j = 0; j + 3 < readOnlySpan.Length; j += 4)
				{
					_canvas.Line(num + readOnlySpan[j] * num3, num2 + readOnlySpan[j + 1] * num3, num + readOnlySpan[j + 2] * num3, num2 + readOnlySpan[j + 3] * num3, 1.6f * u, colour2);
				}
				float num4 = num2 - num3 - 5f * u;
				if (!flag3)
				{
					_canvas.Text(NumberText.Meters((int)MathF.Round(compassPoint.Distance)), num, num4 - 7f * u, 11f, UIKitColors.Faded(colour2, 0.85f), HudAlign.Centre);
				}
			}
		}
	}

	private static float ViewHalfAngle()
	{
		Camera camera = HudScreen.WorldCamera();
		if (camera == null)
		{
			return 0f;
		}
		return Bearing.HalfHorizontalFov(camera.fieldOfView, camera.aspect);
	}
}
