using System;

namespace ForgeVisual;

public sealed class ChainState
{
	public const int MaxSteps = 24;

	public const double Gap = 0.25;

	public const double Jump = 0.5;

	public const double TurnJump = 0.7071067811865476;

	public const double G = 9.81;

	public const double BodyLimit = 10.0;

	public const double SwingDrag = 0.5;

	public const double MinPiece = 0.005;

	public const double MaxSpeed = 5.0;

	public const double BendRate = 120.0;

	public const double BendMax = 0.25;

	public const double BendDampMax = 0.5;

	public const double RestoreRate = 90.0;

	public const double RestoreMax = 0.5;

	public const double DampSlow = 0.04;

	public const double DampFast = 1.0;

	public const double SideStiffness = 0.5;

	public const double Smooth = 0.025;

	public const double CalmLength = 0.25;

	public const double CalmBend = 0.4;

	public const double CalmLimit = 0.85;

	public const double CalmCollide = 0.6;

	public const double CalmTether = 0.6;

	public const double LimitPull = 0.8;

	public const double LimitGive = 0.03;

	public const double LimitSnap = 0.002;

	public const double TetherPull = 0.4;

	public const double Settle = 0.1;

	public const double SleepTime = 0.3;

	public const double SleepBand = 0.002;

	public const double SleepRange = 0.05;

	public const double SleepAccel = 0.5;

	public const double SleepSpin = 0.25;

	public const double SleepMove = 0.01;

	public const double SleepTurn = 0.07;

	public const double WakeMargin = 1.5;

	private readonly int _n;

	private readonly int _iterations;

	private readonly int _passes;

	private readonly double _step;

	private readonly double _gravity;

	private readonly double _keep;

	private readonly double _swingDrag;

	private readonly double _bend;

	private readonly double _bendDamp;

	private readonly double _restore;

	private readonly double _carry;

	private readonly double _margin;

	private readonly double _jump;

	private readonly double _maxSpeed;

	private readonly double _bodyLimit;

	private readonly double _turnLimit;

	private readonly double _limitSnap;

	private readonly double _sleepBand;

	private readonly double _sleepRange;

	private readonly double _sleepAccel;

	private readonly double _sleepMove;

	private readonly bool _collide;

	private readonly bool _tethered;

	private readonly double[] _rootShare;

	private readonly double[] _tether;

	private readonly double[] _o;

	private readonly double[] _b;

	private readonly bool[] _touch;

	private readonly double[] _sleepAt = new double[7];

	private readonly double[] _calmAt = new double[7];

	private readonly double[] _calmRel;

	private readonly double[] _sleepRel;

	private readonly double[] _calmRq = new double[4];

	private readonly double[] _velLast = new double[3];

	private double _accel;

	private double _calmAccel;

	private double _calmSpin;

	private double _calmTurn;

	private double _calmMove;

	private double _wakeAccel;

	private double _wakeSpin;

	private readonly double[] _m = new double[3];

	private double[] _capSleep = Array.Empty<double>();

	private bool[] _capNear = Array.Empty<bool>();

	private double _settle;

	private double _calm;

	private bool _asleep;

	private readonly int[] _parent;

	private readonly int[] _side;

	private readonly int[] _rootOf;

	private readonly bool[] _rigid;

	private readonly bool[] _straight;

	private readonly bool[] _held;

	private readonly double[] _len;

	private readonly double[] _dir;

	private readonly double[] _w;

	private readonly double[] _bendK;

	private readonly double[] _bendD;

	private readonly double[] _radius;

	private readonly double[] _sideLen;

	private readonly double[] _cosLimit;

	private readonly double[] _sinLimit;

	private readonly int[] _limitKind;

	private readonly double[] _yawLimit;

	private readonly double[] _limitFrame;

	private readonly bool _limited;

	private const int OwnCone = 3;

	private readonly double[] _p;

	private readonly double[] _q;

	private readonly double[] _rm;

	private readonly double[] _shown;

	private double[] _box = Array.Empty<double>();

	private double[] _world = Array.Empty<double>();

	private int _boxes;

	private int _capsules;

	private double[] _cap = Array.Empty<double>();

	private double[] _capFrom = Array.Empty<double>();

	private double[] _capSub = Array.Empty<double>();

	private double[] _fit = Array.Empty<double>();

	private readonly double[] _cur = new double[7];

	private readonly double[] _from = new double[7];

	private readonly double[] _sub = new double[7];

	private readonly double[] _last = new double[7];

	private readonly double[] _t = new double[16];

	private readonly double[] _body = new double[12];

	private readonly double[] _rq = new double[4];

	private readonly double[] _fq = new double[4];

	private readonly double[] _bound = new double[4];

	private readonly bool _upright;

	private readonly double[] _vel = new double[12];

	private readonly double _follow;

	private double _time;

	private double _acc;

	private double _f;

	private bool _started;

	private bool _seeded;

	public double[] Nodes => _shown;

	public int Count => _n;

	public int Boxes => _boxes;

	public double[] Anchor => _cur;

	public int Capsules
	{
		get
		{
			return _capsules;
		}
		set
		{
			_capsules = Math.Max(value, 0);
			if (_cap.Length < _capsules * 7)
			{
				Array.Resize(ref _cap, _capsules * 7);
				Array.Resize(ref _capFrom, _capsules * 7);
				Array.Resize(ref _capSub, _capsules * 7);
				Array.Resize(ref _capSleep, _capsules * 7);
				Array.Resize(ref _capNear, _capsules);
				int num = _fit.Length;
				Array.Resize(ref _fit, _capsules);
				Array.Fill(_fit, double.NaN, num, _capsules - num);
			}
		}
	}

	public bool Asleep => _asleep;

	public ChainState(ChainShape shape, ChainSpec spec)
	{
		_n = shape.Count;
		if (_n < 2 || shape.Parent[0] != -1)
		{
			throw new ArgumentException("a chain needs a root first and a node below it");
		}
		_step = spec.Step;
		_iterations = Math.Max(spec.Iterations, 1);
		_passes = Math.Max(spec.LengthPasses, 1);
		double weight = spec.Weight;
		double damping = spec.Damping;
		double stiffness = spec.Stiffness;
		_parent = shape.Parent.ToArray();
		_len = shape.Length.ToArray();
		_dir = shape.Dir.ToArray();
		_rigid = shape.Rigid.ToArray();
		_side = shape.Side.ToArray();
		_w = new double[_n];
		_bendK = new double[_n];
		_bendD = new double[_n];
		_radius = new double[_n];
		_cosLimit = new double[_n];
		_sinLimit = new double[_n];
		_limitKind = new int[_n];
		_yawLimit = new double[_n];
		_limitFrame = new double[_n * 6];
		_straight = new bool[_n];
		_held = new bool[_n];
		_p = new double[_n * 3];
		_shown = new double[_n * 3];
		_q = new double[_n * 3];
		_rm = new double[_n * 3];
		_o = new double[_n * 3];
		_b = new double[_n * 3];
		_touch = new bool[_n];
		_rootShare = new double[_n];
		_tether = new double[_n];
		_rootOf = new int[_n];
		double[] array = new double[_n];
		double num = 0.0;
		for (int i = 0; i < _n; i++)
		{
			int num2 = _parent[i];
			if (num2 >= i)
			{
				throw new ArgumentException("a parent comes before its node");
			}
			_rootOf[i] = ((num2 < 0) ? i : _rootOf[num2]);
			if (num2 >= 0)
			{
				array[i] = array[num2] + _len[i];
				num = Math.Max(num, array[i]);
				_straight[i] = _parent[num2] >= 0 && _dir[i * 3] == _dir[num2 * 3] && _dir[i * 3 + 1] == _dir[num2 * 3 + 1] && _dir[i * 3 + 2] == _dir[num2 * 3 + 2];
			}
		}
		double scale = spec.Scale;
		if (!(scale > 0.0))
		{
			throw new ArgumentException("a chain's scale must be above 0");
		}
		_gravity = 9.81 * scale * spec.Gravity * _step * _step;
		_jump = 0.5 * scale;
		_maxSpeed = 5.0 * scale;
		_bodyLimit = 10.0 * scale;
		_swingDrag = 0.5 / (num * weight);
		double num3 = Math.Min(0.04 * Math.Pow(25.0, damping) / weight, 1.0);
		_keep = Math.Exp(-2.0 * num3 * Math.Sqrt(9.81 * scale / num) * _step);
		double num4 = 120.0 * stiffness * stiffness * _step;
		_bend = Math.Min(num4 * num4 / weight, 0.25);
		_bendDamp = Math.Min(2.0 * num4 * stiffness * stiffness / weight, 0.5);
		double num5 = 90.0 * spec.Restore * _step;
		_restore = Math.Min(num5 * num5 / weight, 0.5);
		_carry = 1.0 - spec.Inertia;
		_follow = 1.0 - Math.Exp((0.0 - _step) / 0.025);
		_upright = spec.Upright;
		Array.Copy(shape.BoundTurn, _bound, 4);
		_collide = spec.Collide;
		_margin = spec.Radius * scale * 2.0;
		_turnLimit = Math.Max(spec.TurnLimit, 0.0) * Math.PI / 180.0;
		_tethered = spec.Tether > 0.0;
		_limitSnap = 0.002 * scale;
		_sleepBand = 0.002 * scale;
		_sleepRange = 0.05 * scale;
		_sleepAccel = 0.5 * scale;
		_sleepMove = 0.01 * scale;
		_calmRel = new double[_n * 3];
		_sleepRel = new double[_n * 3];
		double num6 = Math.Clamp(spec.RootFollow, 0.0, 1.0);
		for (int j = 0; j < _n; j++)
		{
			if (_parent[j] < 0)
			{
				continue;
			}
			double num7 = array[j] / num;
			_rootShare[j] = num6 * (1.0 - num7 * num7);
			_tether[j] = Math.Max(spec.Tether, 0.0) * array[j];
			_w[j] = 1.0 / shape.Mass[j];
			_bendK[j] = _bend * shape.Bend[j];
			_bendD[j] = _bendDamp * shape.Bend[j];
			_radius[j] = ((shape.Radius[j] < 0.0) ? spec.Radius : shape.Radius[j]) * scale;
			ChainLimit chainLimit = shape.Limit[j] ?? ChainLimit.Cone((spec.AngleLimit > 0.0) ? spec.AngleLimit : 180.0);
			double num8 = Math.Min(chainLimit.Angle, 180.0);
			_cosLimit[j] = -2.0;
			_limitKind[j] = -1;
			bool num9;
			if (chainLimit.Kind != 0)
			{
				if (chainLimit.Kind != ChainLimitKind.Spherical || !(num8 >= 180.0))
				{
					goto IL_08e2;
				}
				num9 = chainLimit.Yaw >= 90.0;
			}
			else
			{
				num9 = num8 >= 180.0;
			}
			if (num9)
			{
				continue;
			}
			goto IL_08e2;
			IL_08e2:
			_limited = true;
			_held[j] = num8 == 0.0 && (chainLimit.Kind != ChainLimitKind.Spherical || chainLimit.Yaw == 0.0);
			_cosLimit[j] = Math.Cos(num8 * Math.PI / 180.0);
			_sinLimit[j] = Math.Sin(num8 * Math.PI / 180.0);
			_yawLimit[j] = Math.Min(chainLimit.Yaw, 90.0) * Math.PI / 180.0;
			if (chainLimit.Kind == ChainLimitKind.Cone && chainLimit.OwnCentre)
			{
				_limitKind[j] = 3;
				continue;
			}
			_limitKind[j] = (int)chainLimit.Kind;
			double num10 = (chainLimit.OwnCentre ? _dir[j * 3] : chainLimit.CentreX);
			double num11 = (chainLimit.OwnCentre ? _dir[j * 3 + 1] : chainLimit.CentreY);
			double num12 = (chainLimit.OwnCentre ? _dir[j * 3 + 2] : chainLimit.CentreZ);
			double num13 = Math.Sqrt(num10 * num10 + num11 * num11 + num12 * num12);
			num10 /= num13;
			num11 /= num13;
			num12 /= num13;
			double axisX = chainLimit.AxisX;
			double axisY = chainLimit.AxisY;
			double axisZ = chainLimit.AxisZ;
			double num14 = axisX * num10 + axisY * num11 + axisZ * num12;
			axisX -= num10 * num14;
			axisY -= num11 * num14;
			axisZ -= num12 * num14;
			double num15 = Math.Sqrt(axisX * axisX + axisY * axisY + axisZ * axisZ);
			if (num15 < 1E-09)
			{
				if (chainLimit.Kind != 0)
				{
					throw new ArgumentException("a hinge or spherical limit's axis lies along its centre");
				}
				axisX = ((Math.Abs(num10) < 0.9) ? 1 : 0);
				axisY = 1.0 - axisX;
				axisZ = 0.0;
				num14 = axisX * num10 + axisY * num11;
				axisX -= num10 * num14;
				axisY -= num11 * num14;
				axisZ -= num12 * num14;
				num15 = Math.Sqrt(axisX * axisX + axisY * axisY + axisZ * axisZ);
			}
			int num16 = j * 6;
			_limitFrame[num16] = num10;
			_limitFrame[num16 + 1] = num11;
			_limitFrame[num16 + 2] = num12;
			_limitFrame[num16 + 3] = axisX / num15;
			_limitFrame[num16 + 4] = axisY / num15;
			_limitFrame[num16 + 5] = axisZ / num15;
		}
		_sideLen = new double[_side.Length / 2];
		double[] array2 = new double[_n * 3];
		for (int k = 0; k < _n; k++)
		{
			int num17 = k * 3;
			int num18 = _parent[k] * 3;
			for (int l = 0; l < 3; l++)
			{
				array2[num17 + l] = ((num18 < 0) ? _dir[num17 + l] : (array2[num18 + l] + _dir[num17 + l] * _len[k]));
			}
		}
		for (int m = 0; m < _sideLen.Length; m++)
		{
			int num19 = _side[m * 2] * 3;
			int num20 = _side[m * 2 + 1] * 3;
			double num21 = array2[num20] - array2[num19];
			double num22 = array2[num20 + 1] - array2[num19 + 1];
			double num23 = array2[num20 + 2] - array2[num19 + 2];
			_sideLen[m] = Math.Sqrt(num21 * num21 + num22 * num22 + num23 * num23);
		}
	}

	public void AddBox(double[] anchor, double[] body, double[] min, double[] max)
	{
		int num = _boxes * 15;
		if (_box.Length < num + 15)
		{
			Array.Resize(ref _box, num + 15);
			Array.Resize(ref _world, num + 15);
		}
		Pose(anchor, _sub);
		double num2 = (min[0] + max[0]) / 2.0;
		double num3 = (min[1] + max[1]) / 2.0;
		double num4 = (min[2] + max[2]) / 2.0;
		double vx = body[0] * num2 + body[4] * num3 + body[8] * num4 + body[12] - _sub[0];
		double vy = body[1] * num2 + body[5] * num3 + body[9] * num4 + body[13] - _sub[1];
		double vz = body[2] * num2 + body[6] * num3 + body[10] * num4 + body[14] - _sub[2];
		Rotate(0.0 - _sub[3], 0.0 - _sub[4], 0.0 - _sub[5], _sub[6], vx, vy, vz, _box, num);
		for (int i = 0; i < 3; i++)
		{
			double num5 = body[i * 4];
			double num6 = body[i * 4 + 1];
			double num7 = body[i * 4 + 2];
			double num8 = Math.Sqrt(num5 * num5 + num6 * num6 + num7 * num7);
			_box[num + 12 + i] = (max[i] - min[i]) / 2.0 * num8;
			if (num8 > 0.0)
			{
				num5 /= num8;
				num6 /= num8;
				num7 /= num8;
			}
			Rotate(0.0 - _sub[3], 0.0 - _sub[4], 0.0 - _sub[5], _sub[6], num5, num6, num7, _box, num + 3 + i * 3);
		}
		int num9 = -1;
		double num10 = double.MaxValue;
		for (int j = 0; j < 3; j++)
		{
			double value = 0.0 - (_box[num] * _box[num + 3 + j * 3] + _box[num + 1] * _box[num + 4 + j * 3] + _box[num + 2] * _box[num + 5 + j * 3]);
			double num11 = _box[num + 12 + j] - Math.Abs(value);
			if (num11 <= 0.0)
			{
				_boxes++;
				return;
			}
			if (num11 < num10)
			{
				num10 = num11;
				num9 = j;
			}
		}
		int num12 = num9;
		double num13 = 0.0 - (_box[num] * _box[num + 3 + num12 * 3] + _box[num + 1] * _box[num + 4 + num12 * 3] + _box[num + 2] * _box[num + 5 + num12 * 3]);
		double num14 = _box[num + 12 + num12];
		double num15 = ((num13 >= 0.0) ? (0.0 - num14) : (num13 + _margin));
		double num16 = ((num13 >= 0.0) ? (num13 - _margin) : num14);
		if (!(num16 <= num15))
		{
			double num17 = (num15 + num16) / 2.0;
			_box[num] += _box[num + 3 + num12 * 3] * num17;
			_box[num + 1] += _box[num + 4 + num12 * 3] * num17;
			_box[num + 2] += _box[num + 5 + num12 * 3] * num17;
			_box[num + 12 + num12] = (num16 - num15) / 2.0;
			_boxes++;
		}
	}

	public void SetCapsule(int i, double ax, double ay, double az, double bx, double by, double bz, double radius)
	{
		int num = i * 7;
		_cap[num] = ax;
		_cap[num + 1] = ay;
		_cap[num + 2] = az;
		_cap[num + 3] = bx;
		_cap[num + 4] = by;
		_cap[num + 5] = bz;
		_cap[num + 6] = (double.IsNaN(_fit[i]) ? radius : Math.Min(radius, _fit[i]));
	}

	public void Rest(double[] anchor)
	{
		Pose(anchor, _cur);
		RestTurn(_cur);
		for (int i = 0; i < _n; i++)
		{
			int num = i * 3;
			int num2 = _parent[i] * 3;
			if (num2 < 0)
			{
				Rotate(_cur[3], _cur[4], _cur[5], _cur[6], _dir[num], _dir[num + 1], _dir[num + 2], _t, 0);
				_p[num] = (_q[num] = _cur[0] + _t[0]);
				_p[num + 1] = (_q[num + 1] = _cur[1] + _t[1]);
				_p[num + 2] = (_q[num + 2] = _cur[2] + _t[2]);
			}
			else
			{
				double[] array = TurnOf(i);
				Rotate(array[0], array[1], array[2], array[3], _dir[num], _dir[num + 1], _dir[num + 2], _t, 0);
				_p[num] = (_q[num] = _p[num2] + _t[0] * _len[i]);
				_p[num + 1] = (_q[num + 1] = _p[num2 + 1] + _t[1] * _len[i]);
				_p[num + 2] = (_q[num + 2] = _p[num2 + 2] + _t[2] * _len[i]);
			}
		}
		Array.Copy(_cur, _from, 7);
		Array.Copy(_cur, _last, 7);
		Fit();
		Array.Copy(_cap, _capFrom, _capsules * 7);
		Array.Fill(_body, double.NaN);
		_seeded = false;
		_acc = 0.0;
		_started = true;
		_settle = 0.0;
		_calm = 0.0;
		_asleep = false;
		Array.Copy(_p, _shown, _p.Length);
	}

	public void Restart()
	{
		_started = false;
	}

	public double Strayed()
	{
		RestTurn(_cur);
		double[] array = new double[_n * 3];
		double num = 0.0;
		for (int i = 0; i < _n; i++)
		{
			int num2 = i * 3;
			int num3 = _parent[i] * 3;
			if (num3 < 0)
			{
				Rotate(_cur[3], _cur[4], _cur[5], _cur[6], _dir[num2], _dir[num2 + 1], _dir[num2 + 2], _t, 0);
				array[num2] = _cur[0] + _t[0];
				array[num2 + 1] = _cur[1] + _t[1];
				array[num2 + 2] = _cur[2] + _t[2];
				continue;
			}
			double[] array2 = TurnOf(i);
			Rotate(array2[0], array2[1], array2[2], array2[3], _dir[num2], _dir[num2 + 1], _dir[num2 + 2], _t, 0);
			array[num2] = array[num3] + _t[0] * _len[i];
			array[num2 + 1] = array[num3 + 1] + _t[1] * _len[i];
			array[num2 + 2] = array[num3 + 2] + _t[2] * _len[i];
			double num4 = _shown[num2] - array[num2];
			double num5 = _shown[num2 + 1] - array[num2 + 1];
			double num6 = _shown[num2 + 2] - array[num2 + 2];
			num = Math.Max(num, Math.Sqrt(num4 * num4 + num5 * num5 + num6 * num6));
		}
		return num;
	}

	public (double Radius, double Fit) CapsuleState(int c)
	{
		return (Radius: _cap[c * 7 + 6], Fit: _fit[c]);
	}

	public void Update(double time, double[] anchor, double[] body)
	{
		double[] body2 = _body;
		Pose(anchor, _cur);
		double num = time - _time;
		double num2 = _cur[0] - _from[0];
		double num3 = _cur[1] - _from[1];
		double num4 = _cur[2] - _from[2];
		double num5 = body[0] - body2[0];
		double num6 = body[1] - body2[1];
		double num7 = body[2] - body2[2];
		double num8 = Math.Abs(_cur[3] * _from[3] + _cur[4] * _from[4] + _cur[5] * _from[5] + _cur[6] * _from[6]);
		if (!_started || num > 0.25 || num < 0.0 || !(num2 * num2 + num3 * num3 + num4 * num4 <= _jump * _jump) || !(num5 * num5 + num6 * num6 + num7 * num7 <= _jump * _jump) || num8 < 0.7071067811865476)
		{
			_time = time;
			Rest(anchor);
			for (int i = 0; i < 12; i++)
			{
				body2[i] = body[i % 3];
			}
			return;
		}
		body2[3] = body[0];
		body2[4] = body[1];
		body2[5] = body[2];
		_time = time;
		_acc += num;
		int num9 = (int)Math.Floor(_acc / _step);
		_acc -= (double)num9 * _step;
		int num10 = Math.Max(0, num9 - 24);
		for (int j = Math.Max(num10, 1); j <= num9; j++)
		{
			double num11 = (_f = 1.0 - (_acc + (double)(num9 - j) * _step) / num);
			_sub[0] = _from[0] + (_cur[0] - _from[0]) * num11;
			_sub[1] = _from[1] + (_cur[1] - _from[1]) * num11;
			_sub[2] = _from[2] + (_cur[2] - _from[2]) * num11;
			Slerp(_from, _cur, num11, _sub);
			for (int k = 0; k < 3; k++)
			{
				body2[6 + k] = body2[k] + (body2[3 + k] - body2[k]) * num11;
			}
			if (j == num10)
			{
				if (_asleep)
				{
					Sleeping();
				}
				else
				{
					Follow();
				}
			}
			else
			{
				Track();
				if (_asleep && !Woken())
				{
					Sleeping();
				}
				else
				{
					Substep();
				}
			}
			Array.Copy(_sub, _last, 7);
			body2[9] = body2[6];
			body2[10] = body2[7];
			body2[11] = body2[8];
		}
		Array.Copy(_cur, _from, 7);
		Array.Copy(_cap, _capFrom, _capsules * 7);
		body2[0] = body2[3];
		body2[1] = body2[4];
		body2[2] = body2[5];
		Show();
	}

	private void Show()
	{
		double num = _last[3];
		double num2 = _last[4];
		double num3 = _last[5];
		double num4 = _last[6];
		double num5 = _cur[3];
		double num6 = _cur[4];
		double num7 = _cur[5];
		double num8 = _cur[6];
		double x = num8 * (0.0 - num) + num5 * num4 + num6 * (0.0 - num3) - num7 * (0.0 - num2);
		double y = num8 * (0.0 - num2) - num5 * (0.0 - num3) + num6 * num4 + num7 * (0.0 - num);
		double z = num8 * (0.0 - num3) + num5 * (0.0 - num2) - num6 * (0.0 - num) + num7 * num4;
		double w = num8 * num4 - num5 * (0.0 - num) - num6 * (0.0 - num2) - num7 * (0.0 - num3);
		for (int i = 0; i < _n * 3; i += 3)
		{
			Rotate(x, y, z, w, _p[i] - _last[0], _p[i + 1] - _last[1], _p[i + 2] - _last[2], _t, 0);
			_shown[i] = _cur[0] + _t[0];
			_shown[i + 1] = _cur[1] + _t[1];
			_shown[i + 2] = _cur[2] + _t[2];
		}
	}

	private bool Woken()
	{
		RestTurn(_sub);
		bool flag = _accel > _wakeAccel || Turn(_last, _sub) > _wakeSpin * _step || Turn(_sleepAt, _sub) > 0.10500000000000001 || Away(_sleepAt) > _sleepRange;
		for (int i = 0; i < _capsules * 7; i += 7)
		{
			if (flag)
			{
				break;
			}
			double num = (_capNear[i / 7] ? _sleepBand : _sleepMove);
			for (int j = 0; j < 6; j += 3)
			{
				if (flag)
				{
					break;
				}
				InChain(_cap, i + j);
				double num2 = _t[0] - _capSleep[i + j];
				double num3 = _t[1] - _capSleep[i + j + 1];
				double num4 = _t[2] - _capSleep[i + j + 2];
				flag = num2 * num2 + num3 * num3 + num4 * num4 > num * num;
			}
		}
		if (_collide && !flag)
		{
			for (int k = 0; k < _capsules * 7; k++)
			{
				_capSub[k] = _capFrom[k] + (_cap[k] - _capFrom[k]) * _f;
			}
			for (int l = 0; l < _capsules; l++)
			{
				if (flag)
				{
					break;
				}
				flag = Inside(l * 7, _sleepBand);
			}
		}
		if (!flag)
		{
			return false;
		}
		_asleep = false;
		_calm = 0.0;
		return true;
	}

	private void Sleeping()
	{
		RestTurn(_sub);
		for (int i = 0; i < _n; i++)
		{
			int num = i * 3;
			if (_parent[i] < 0)
			{
				RootAt(num);
				_p[num] = (_q[num] = _t[0]);
				_p[num + 1] = (_q[num + 1] = _t[1]);
				_p[num + 2] = (_q[num + 2] = _t[2]);
				continue;
			}
			int num2 = _rootOf[i] * 3;
			double[] array = TurnOf(_rootOf[i]);
			Rotate(array[0], array[1], array[2], array[3], _sleepRel[num2], _sleepRel[num2 + 1], _sleepRel[num2 + 2], _t, 0);
			double num3 = _p[num2] - _t[0];
			double num4 = _p[num2 + 1] - _t[1];
			double num5 = _p[num2 + 2] - _t[2];
			array = TurnOf(i);
			Rotate(array[0], array[1], array[2], array[3], _sleepRel[num], _sleepRel[num + 1], _sleepRel[num + 2], _t, 0);
			_q[num] = _p[num];
			_q[num + 1] = _p[num + 1];
			_q[num + 2] = _p[num + 2];
			_p[num] = num3 + _t[0];
			_p[num + 1] = num4 + _t[1];
			_p[num + 2] = num5 + _t[2];
		}
	}

	private void InChain(int i, int o)
	{
		double[] array = TurnOf(i);
		Rotate(0.0 - array[0], 0.0 - array[1], 0.0 - array[2], array[3], _p[o] - _sub[0], _p[o + 1] - _sub[1], _p[o + 2] - _sub[2], _t, 0);
	}

	private double Away(double[] a)
	{
		return Math.Sqrt((_sub[0] - a[0]) * (_sub[0] - a[0]) + (_sub[1] - a[1]) * (_sub[1] - a[1]) + (_sub[2] - a[2]) * (_sub[2] - a[2]));
	}

	private static double Turn(double[] a, double[] b)
	{
		return Turn(a, 3, b, 3);
	}

	private static double Turn(double[] a, int i, double[] b, int j)
	{
		return 2.0 * Math.Acos(Math.Min(Math.Abs(a[i] * b[j] + a[i + 1] * b[j + 1] + a[i + 2] * b[j + 2] + a[i + 3] * b[j + 3]), 1.0));
	}

	private void InChain(double[] x, int o)
	{
		Rotate(0.0 - _rq[0], 0.0 - _rq[1], 0.0 - _rq[2], _rq[3], x[o] - _sub[0], x[o + 1] - _sub[1], x[o + 2] - _sub[2], _t, 0);
	}

	private void Track()
	{
		double[] body = _body;
		double[] vel = _vel;
		double num = _sub[0] - _last[0];
		double num2 = _sub[1] - _last[1];
		double num3 = _sub[2] - _last[2];
		double num4 = body[6] - body[9];
		double num5 = body[7] - body[10];
		double num6 = body[8] - body[11];
		double num7 = (_seeded ? _follow : 1.0);
		_velLast[0] = vel[0];
		_velLast[1] = vel[1];
		_velLast[2] = vel[2];
		vel[6] += (num / _step - vel[6]) * num7;
		vel[7] += (num2 / _step - vel[7]) * num7;
		vel[8] += (num3 / _step - vel[8]) * num7;
		vel[9] += (num4 / _step - vel[9]) * num7;
		vel[10] += (num5 / _step - vel[10]) * num7;
		vel[11] += (num6 / _step - vel[11]) * num7;
		for (int i = 0; i < 6; i++)
		{
			vel[i] += (vel[i + 6] - vel[i]) * num7;
		}
		double num8 = vel[0] - _velLast[0];
		double num9 = vel[1] - _velLast[1];
		double num10 = vel[2] - _velLast[2];
		_accel = (_seeded ? (Math.Sqrt(num8 * num8 + num9 * num9 + num10 * num10) / _step) : 0.0);
		_seeded = true;
	}

	private void RootAt(int o)
	{
		Rotate(_sub[3], _sub[4], _sub[5], _sub[6], _dir[o], _dir[o + 1], _dir[o + 2], _t, 0);
		_t[0] += _sub[0];
		_t[1] += _sub[1];
		_t[2] += _sub[2];
	}

	private void Follow()
	{
		double num = _last[3];
		double num2 = _last[4];
		double num3 = _last[5];
		double num4 = _last[6];
		double num5 = _sub[3];
		double num6 = _sub[4];
		double num7 = _sub[5];
		double num8 = _sub[6];
		double dx = num8 * (0.0 - num) + num5 * num4 + num6 * (0.0 - num3) - num7 * (0.0 - num2);
		double dy = num8 * (0.0 - num2) - num5 * (0.0 - num3) + num6 * num4 + num7 * (0.0 - num);
		double dz = num8 * (0.0 - num3) + num5 * (0.0 - num2) - num6 * (0.0 - num) + num7 * num4;
		double dw = num8 * num4 - num5 * (0.0 - num) - num6 * (0.0 - num2) - num7 * (0.0 - num3);
		for (int i = 0; i < _n; i++)
		{
			int num9 = i * 3;
			if (_parent[i] < 0)
			{
				RootAt(num9);
				_p[num9] = (_q[num9] = _t[0]);
				_p[num9 + 1] = (_q[num9 + 1] = _t[1]);
				_p[num9 + 2] = (_q[num9 + 2] = _t[2]);
			}
			else
			{
				Carried(_p, num9, dx, dy, dz, dw);
				Carried(_q, num9, dx, dy, dz, dw);
			}
		}
	}

	private void Substep()
	{
		double[] vel = _vel;
		double num = _sub[0] - _last[0];
		double num2 = _sub[1] - _last[1];
		double num3 = _sub[2] - _last[2];
		double num4 = _carry;
		double num5 = Math.Sqrt(vel[3] * vel[3] + vel[4] * vel[4] + vel[5] * vel[5]);
		if (num5 > _bodyLimit)
		{
			num4 += (1.0 - num4) * (1.0 - _bodyLimit / num5);
		}
		double num6 = (vel[3] * num4 - vel[0]) * _step + num;
		double num7 = (vel[4] * num4 - vel[1]) * _step + num2;
		double num8 = (vel[5] * num4 - vel[2]) * _step + num3;
		double settle = _settle;
		_settle = Math.Min(_settle + _step / 0.1, 1.0);
		num6 = num + (num6 - num) * settle;
		num7 = num2 + (num7 - num2) * settle;
		num8 = num3 + (num8 - num3) * settle;
		double num9 = num - num6;
		double num10 = num2 - num7;
		double num11 = num3 - num8;
		_m[0] = num9;
		_m[1] = num10;
		_m[2] = num11;
		double num12 = _maxSpeed * _step;
		double num13 = _last[3];
		double num14 = _last[4];
		double num15 = _last[5];
		double num16 = _last[6];
		double num17 = _sub[3];
		double num18 = _sub[4];
		double num19 = _sub[5];
		double num20 = _sub[6];
		double num21 = num20 * (0.0 - num13) + num17 * num16 + num18 * (0.0 - num15) - num19 * (0.0 - num14);
		double num22 = num20 * (0.0 - num14) - num17 * (0.0 - num15) + num18 * num16 + num19 * (0.0 - num13);
		double num23 = num20 * (0.0 - num15) + num17 * (0.0 - num14) - num18 * (0.0 - num13) + num19 * num16;
		double num24 = num20 * num16 - num17 * (0.0 - num13) - num18 * (0.0 - num14) - num19 * (0.0 - num15);
		if (num24 < 0.0)
		{
			num21 = 0.0 - num21;
			num22 = 0.0 - num22;
			num23 = 0.0 - num23;
			num24 = 0.0 - num24;
		}
		double num25 = 2.0 * Math.Acos(Math.Min(num24, 1.0));
		double num26 = ((_turnLimit > 0.0 && num25 > _turnLimit * _step) ? (1.0 - _turnLimit * _step / num25) : 0.0);
		num26 = 1.0 - (1.0 - num26) * settle;
		for (int i = 0; i < _n; i++)
		{
			int num27 = i * 3;
			if (_parent[i] < 0)
			{
				RootAt(num27);
				_rm[num27] = _t[0] - _p[num27] - num6;
				_rm[num27 + 1] = _t[1] - _p[num27 + 1] - num7;
				_rm[num27 + 2] = _t[2] - _p[num27 + 2] - num8;
				_p[num27] = (_q[num27] = _t[0]);
				_p[num27 + 1] = (_q[num27 + 1] = _t[1]);
				_p[num27 + 2] = (_q[num27 + 2] = _t[2]);
				continue;
			}
			_o[num27] = _p[num27];
			_o[num27 + 1] = _p[num27 + 1];
			_o[num27 + 2] = _p[num27 + 2];
			double num28 = num26 + (1.0 - num26) * _rootShare[i];
			if (num28 > 0.0 && num25 > 1E-12)
			{
				double num29 = num21 * num28;
				double num30 = num22 * num28;
				double num31 = num23 * num28;
				double num32 = 1.0 - num28 + num24 * num28;
				double num33 = Math.Sqrt(num29 * num29 + num30 * num30 + num31 * num31 + num32 * num32);
				num29 /= num33;
				num30 /= num33;
				num31 /= num33;
				num32 /= num33;
				TurnAbout(_p, num27, num29, num30, num31, num32);
				TurnAbout(_q, num27, num29, num30, num31, num32);
			}
			double num34 = _p[num27] - _q[num27] - num9;
			double num35 = _p[num27 + 1] - _q[num27 + 1] - num10;
			double num36 = _p[num27 + 2] - _q[num27 + 2] - num11;
			double num37 = Math.Sqrt(num34 * num34 + num35 * num35 + num36 * num36);
			double num38 = _keep * Math.Exp((0.0 - _swingDrag) * num37) * (1.0 - num26);
			num34 *= num38;
			num35 *= num38;
			num36 *= num38;
			num37 *= num38;
			if (num37 > num12)
			{
				double num39 = num12 / num37;
				num34 *= num39;
				num35 *= num39;
				num36 *= num39;
			}
			_p[num27] += num6;
			_p[num27 + 1] += num7;
			_p[num27 + 2] += num8;
			_q[num27] = _p[num27];
			_q[num27 + 1] = _p[num27 + 1];
			_q[num27 + 2] = _p[num27 + 2];
			_p[num27] += num9 + num34;
			_p[num27 + 1] += num10 + num35 - _gravity;
			_p[num27 + 2] += num11 + num36;
		}
		Array.Clear(_touch, 0, _n);
		for (int j = 0; j < _boxes; j++)
		{
			int num40 = j * 15;
			Rotate(_sub[3], _sub[4], _sub[5], _sub[6], _box[num40], _box[num40 + 1], _box[num40 + 2], _world, num40);
			_world[num40] += _sub[0];
			_world[num40 + 1] += _sub[1];
			_world[num40 + 2] += _sub[2];
			for (int k = 0; k < 3; k++)
			{
				Rotate(_sub[3], _sub[4], _sub[5], _sub[6], _box[num40 + 3 + k * 3], _box[num40 + 4 + k * 3], _box[num40 + 5 + k * 3], _world, num40 + 3 + k * 3);
			}
			_world[num40 + 12] = _box[num40 + 12];
			_world[num40 + 13] = _box[num40 + 13];
			_world[num40 + 14] = _box[num40 + 14];
		}
		for (int l = 0; l < _capsules * 7; l++)
		{
			_capSub[l] = _capFrom[l] + (_cap[l] - _capFrom[l]) * _f;
		}
		if (_bend > 0.0 || _restore > 0.0 || _limited || _tethered)
		{
			RestTurn(_sub);
		}
		if (_bend > 0.0 || _restore > 0.0)
		{
			Bend(num9, num10, num11);
		}
		for (int m = 0; m < _iterations; m++)
		{
			if (_limited)
			{
				Limits();
			}
			for (int n = 0; n < _passes; n++)
			{
				for (int num41 = 0; num41 < _n; num41++)
				{
					if (_parent[num41] >= 0)
					{
						Hold(_parent[num41] * 3, num41 * 3, _len[num41], _w[_parent[num41]], _w[num41], 1.0);
					}
				}
			}
			for (int num42 = 0; num42 < _sideLen.Length; num42++)
			{
				Hold(_side[num42 * 2] * 3, _side[num42 * 2 + 1] * 3, _sideLen[num42], _w[_side[num42 * 2]], _w[_side[num42 * 2 + 1]], 0.5);
			}
			if (_limited)
			{
				Limits();
			}
			if (_collide)
			{
				for (int num43 = 0; num43 < _boxes; num43++)
				{
					PushOutOfBox(num43 * 15);
				}
				for (int num44 = 0; num44 < _capsules; num44++)
				{
					PushOutOfCapsule(num44 * 7);
				}
			}
		}
		if (_tethered)
		{
			Tether();
		}
		for (int num45 = 0; num45 < _n; num45++)
		{
			if (_parent[num45] >= 0)
			{
				int num46 = num45 * 3;
				int num47 = _parent[num45] * 3;
				double num48 = _len[num45];
				double num49 = _p[num46] - _p[num47];
				double num50 = _p[num46 + 1] - _p[num47 + 1];
				double num51 = _p[num46 + 2] - _p[num47 + 2];
				double num52 = Math.Sqrt(num49 * num49 + num50 * num50 + num51 * num51);
				if (!(num52 < 1E-09) && (!(num52 <= num48) || _rigid[num45]))
				{
					double num53 = num48 / num52;
					Move(num46, _p[num47] + num49 * num53 - _p[num46], _p[num47 + 1] + num50 * num53 - _p[num46 + 1], _p[num47 + 2] + num51 * num53 - _p[num46 + 2], 0.25);
				}
			}
		}
		if (_collide)
		{
			for (int num54 = 0; num54 < _capsules; num54++)
			{
				PushOutOfCapsule(num54 * 7);
			}
		}
		Rested(num25);
	}

	private void Rested(double turn)
	{
		if (_settle < 1.0)
		{
			_calm = 0.0;
			return;
		}
		RestTurn(_sub);
		if (_calm == 0.0)
		{
			for (int i = 0; i < _n; i++)
			{
				if (_parent[i] >= 0)
				{
					InChain(i, i * 3);
					_calmRel[i * 3] = _t[0];
					_calmRel[i * 3 + 1] = _t[1];
					_calmRel[i * 3 + 2] = _t[2];
				}
			}
			_calm = _step;
			_calmAccel = _accel;
			_calmSpin = turn / _step;
			_calmTurn = (_calmMove = 0.0);
			Array.Copy(_sub, _calmAt, 7);
			Array.Copy(_rq, _calmRq, 4);
			return;
		}
		double num = Away(_calmAt);
		if (num > _sleepRange || Turn(_calmAt, _sub) > 0.07)
		{
			_calm = 0.0;
			return;
		}
		_calmMove = Math.Max(_calmMove, num);
		_calmTurn = Math.Max(_calmTurn, Turn(_calmRq, 0, _rq, 0));
		for (int j = 0; j < _n; j++)
		{
			if (_parent[j] >= 0)
			{
				int num2 = j * 3;
				InChain(j, num2);
				double num3 = _t[0] - _calmRel[num2];
				double num4 = _t[1] - _calmRel[num2 + 1];
				double num5 = _t[2] - _calmRel[num2 + 2];
				double num6 = Math.Sqrt(_calmRel[num2] * _calmRel[num2] + _calmRel[num2 + 1] * _calmRel[num2 + 1] + _calmRel[num2 + 2] * _calmRel[num2 + 2]);
				double num7 = _sleepBand + _calmMove + _calmTurn * num6;
				if (num3 * num3 + num4 * num4 + num5 * num5 > num7 * num7)
				{
					_calm = 0.0;
					return;
				}
			}
		}
		_calm += _step;
		_calmAccel = Math.Max(_calmAccel, _accel);
		_calmSpin = Math.Max(_calmSpin, turn / _step);
		if (_calm < 0.3)
		{
			return;
		}
		_asleep = true;
		_wakeAccel = Math.Max(_sleepAccel, 1.5 * _calmAccel);
		_wakeSpin = Math.Max(0.25, 1.5 * _calmSpin);
		Array.Copy(_p, _q, _n * 3);
		Array.Copy(_sub, _sleepAt, 7);
		for (int k = 0; k < _n; k++)
		{
			InChain(k, k * 3);
			_sleepRel[k * 3] = _t[0];
			_sleepRel[k * 3 + 1] = _t[1];
			_sleepRel[k * 3 + 2] = _t[2];
		}
		for (int l = 0; l < _capsules * 7; l += 7)
		{
			for (int m = 0; m < 6; m += 3)
			{
				InChain(_cap, l + m);
				_capSleep[l + m] = _t[0];
				_capSleep[l + m + 1] = _t[1];
				_capSleep[l + m + 2] = _t[2];
			}
			_capNear[l / 7] = _collide && Inside(l, 0.0 - _sleepBand);
		}
	}

	private void Tether()
	{
		for (int i = 0; i < _n; i++)
		{
			int num = i * 3;
			int num2 = _parent[i] * 3;
			if (num2 < 0)
			{
				_b[num] = _p[num];
				_b[num + 1] = _p[num + 1];
				_b[num + 2] = _p[num + 2];
				continue;
			}
			double[] array = TurnOf(i);
			Rotate(array[0], array[1], array[2], array[3], _dir[num], _dir[num + 1], _dir[num + 2], _t, 0);
			_b[num] = _b[num2] + _t[0] * _len[i];
			_b[num + 1] = _b[num2 + 1] + _t[1] * _len[i];
			_b[num + 2] = _b[num2 + 2] + _t[2] * _len[i];
			if (!_touch[i])
			{
				double num3 = _p[num] - _sub[0];
				double num4 = _p[num + 2] - _sub[2];
				double num5 = _b[num] - _sub[0];
				double num6 = _b[num + 2] - _sub[2];
				double num7 = Math.Sqrt(num3 * num3 + num4 * num4);
				double num8 = Math.Max(num7 - Math.Sqrt(num5 * num5 + num6 * num6), 0.0);
				double num9 = Math.Max(_p[num + 1] - _b[num + 1], 0.0);
				double num10 = Math.Sqrt(num8 * num8 + num9 * num9);
				double num11 = num10 - _tether[i];
				if (!(num11 <= 0.0))
				{
					double num12 = num11 * 0.4 / num10;
					double num13 = ((num7 > 1E-09) ? ((0.0 - num8) * num12 / num7) : 0.0);
					Move(num, num3 * num13, (0.0 - num9) * num12, num4 * num13, 0.6);
				}
			}
		}
	}

	private void Move(int o, double x, double y, double z, double calm)
	{
		double num = x * x + y * y + z * z;
		if (calm > 0.0 && num > 1E-24)
		{
			double num2 = Math.Sqrt(num);
			double value = (0.0 - ((_p[o] - _q[o] - _m[0]) * x + (_p[o + 1] - _q[o + 1] - _m[1]) * y + (_p[o + 2] - _q[o + 2] - _m[2]) * z)) / num2;
			double num3 = calm * (num2 - Math.Clamp(value, 0.0, num2)) / num2;
			_q[o] += x * num3;
			_q[o + 1] += y * num3;
			_q[o + 2] += z * num3;
		}
		_p[o] += x;
		_p[o + 1] += y;
		_p[o + 2] += z;
	}

	private void TurnAbout(double[] x, int o, double hx, double hy, double hz, double hw)
	{
		Rotate(hx, hy, hz, hw, x[o] - _last[0], x[o + 1] - _last[1], x[o + 2] - _last[2], _t, 0);
		x[o] = _last[0] + _t[0];
		x[o + 1] = _last[1] + _t[1];
		x[o + 2] = _last[2] + _t[2];
	}

	private bool Aim(int i, int a, int o, int g, out double tx, out double ty, out double tz)
	{
		if (g < 0)
		{
			double[] array = TurnOf(i);
			Rotate(array[0], array[1], array[2], array[3], _dir[o], _dir[o + 1], _dir[o + 2], _t, 0);
			tx = _t[0];
			ty = _t[1];
			tz = _t[2];
			return true;
		}
		tx = _p[a] - _p[g];
		ty = _p[a + 1] - _p[g + 1];
		tz = _p[a + 2] - _p[g + 2];
		double num = Math.Sqrt(tx * tx + ty * ty + tz * tz);
		if (num < 1E-09)
		{
			return false;
		}
		tx /= num;
		ty /= num;
		tz /= num;
		if (!_straight[i])
		{
			TurnedLike(a, o, ref tx, ref ty, ref tz);
		}
		return true;
	}

	private void Bend(double mx, double my, double mz)
	{
		for (int i = 0; i < _n; i++)
		{
			int num = _parent[i];
			if (num < 0)
			{
				continue;
			}
			int num2 = i * 3;
			int num3 = _parent[num];
			num *= 3;
			if (num3 >= 0)
			{
				num3 *= 3;
			}
			if (Aim(i, num, num2, num3, out var tx, out var ty, out var tz))
			{
				double[] array = TurnOf(i);
				double num4 = _len[i];
				double num5 = _bendK[i];
				double num6 = _bendD[i];
				if (num5 > 0.0 || num6 > 0.0)
				{
					double num7 = ((num3 < 0) ? _rm[num] : (_p[num] - _q[num]));
					double num8 = ((num3 < 0) ? (_rm[num + 1] - _gravity) : (_p[num + 1] - _q[num + 1]));
					double num9 = ((num3 < 0) ? _rm[num + 2] : (_p[num + 2] - _q[num + 2]));
					Share(num, num2, (_p[num] + tx * num4 - _p[num2]) * num5 - (_p[num2] - _q[num2] - num7) * num6, (_p[num + 1] + ty * num4 - _p[num2 + 1]) * num5 - (_p[num2 + 1] - _q[num2 + 1] - num8) * num6, (_p[num + 2] + tz * num4 - _p[num2 + 2]) * num5 - (_p[num2 + 2] - _q[num2 + 2] - num9) * num6, 0.4);
				}
				if (_restore > 0.0 && num3 >= 0)
				{
					Rotate(array[0], array[1], array[2], array[3], _dir[num2], _dir[num2 + 1], _dir[num2 + 2], _t, 0);
					Share(num, num2, (_p[num] + _t[0] * num4 - _p[num2]) * _restore, (_p[num + 1] + _t[1] * num4 - _p[num2 + 1]) * _restore, (_p[num + 2] + _t[2] * num4 - _p[num2 + 2]) * _restore, 0.0);
				}
			}
		}
	}

	private void Limits()
	{
		for (int i = 0; i < _n; i++)
		{
			int num = _parent[i];
			if (num < 0 || _limitKind[i] < 0)
			{
				continue;
			}
			int o = i * 3;
			int num2 = _parent[num];
			num *= 3;
			if (num2 >= 0)
			{
				num2 *= 3;
			}
			if (_limitKind[i] == 3)
			{
				if (Aim(i, num, o, num2, out var tx, out var ty, out var tz))
				{
					Limit(num, o, _cosLimit[i], _sinLimit[i], tx, ty, tz);
				}
			}
			else
			{
				Shaped(i, num, o, num2);
			}
		}
	}

	private void RestTurn(double[] pose)
	{
		double num = pose[3];
		double num2 = pose[4];
		double num3 = pose[5];
		double num4 = pose[6];
		_fq[0] = num;
		_fq[1] = num2;
		_fq[2] = num3;
		_fq[3] = num4;
		if (_upright)
		{
			double num5 = 0.0 - _bound[0];
			double num6 = 0.0 - _bound[1];
			double num7 = 0.0 - _bound[2];
			double num8 = _bound[3];
			double num9 = num4 * num6 + num2 * num8 + num3 * num5 - num * num7;
			double num10 = num4 * num8 - num * num5 - num2 * num6 - num3 * num7;
			double num11 = Math.Sqrt(num9 * num9 + num10 * num10);
			if (num11 < 1E-09)
			{
				num9 = 0.0;
				num10 = 1.0;
			}
			else
			{
				num9 /= num11;
				num10 /= num11;
			}
			double num12 = _bound[0];
			double num13 = _bound[1];
			double num14 = _bound[2];
			double num15 = _bound[3];
			num = num10 * num12 + num9 * num14;
			num2 = num10 * num13 + num9 * num15;
			num3 = num10 * num14 - num9 * num12;
			num4 = num10 * num15 - num9 * num13;
		}
		_rq[0] = num;
		_rq[1] = num2;
		_rq[2] = num3;
		_rq[3] = num4;
	}

	private double[] TurnOf(int i)
	{
		if (!_held[i])
		{
			return _rq;
		}
		return _fq;
	}

	private void Share(int a, int o, double x, double y, double z, double calm)
	{
		double num = _w[o / 3];
		double num2 = _w[a / 3];
		double num3 = num / (num + num2);
		double num4 = num2 / (num + num2);
		Move(o, x * num3, y * num3, z * num3, calm);
		if (num4 > 0.0)
		{
			Move(a, (0.0 - x) * num4, (0.0 - y) * num4, (0.0 - z) * num4, calm);
		}
	}

	private void TurnedLike(int a, int o, ref double tx, ref double ty, ref double tz)
	{
		double[] array = TurnOf(o / 3);
		Rotate(array[0], array[1], array[2], array[3], _dir[a], _dir[a + 1], _dir[a + 2], _t, 3);
		Rotate(array[0], array[1], array[2], array[3], _dir[o], _dir[o + 1], _dir[o + 2], _t, 6);
		double vx = _t[6];
		double vy = _t[7];
		double vz = _t[8];
		if (Arc(_t[3], _t[4], _t[5], tx, ty, tz, ref vx, ref vy, ref vz))
		{
			tx = vx;
			ty = vy;
			tz = vz;
		}
	}

	private static bool Arc(double rx, double ry, double rz, double tx, double ty, double tz, ref double vx, ref double vy, ref double vz)
	{
		double num = rx * tx + ry * ty + rz * tz;
		if (num < -0.999999)
		{
			return false;
		}
		double num2 = ry * tz - rz * ty;
		double num3 = rz * tx - rx * tz;
		double num4 = rx * ty - ry * tx;
		double num5 = (num2 * vx + num3 * vy + num4 * vz) / (1.0 + num);
		double num6 = vx * num + (num3 * vz - num4 * vy) + num2 * num5;
		double num7 = vy * num + (num4 * vx - num2 * vz) + num3 * num5;
		double num8 = vz * num + (num2 * vy - num3 * vx) + num4 * num5;
		vx = num6;
		vy = num7;
		vz = num8;
		return true;
	}

	private void Shaped(int i, int a, int o, int g)
	{
		double num = _p[o] - _p[a];
		double num2 = _p[o + 1] - _p[a + 1];
		double num3 = _p[o + 2] - _p[a + 2];
		double num4 = Math.Sqrt(num * num + num2 * num2 + num3 * num3);
		if (num4 < 1E-09)
		{
			return;
		}
		num /= num4;
		num2 /= num4;
		num3 /= num4;
		int num5 = i * 6;
		double[] array = TurnOf(i);
		Rotate(array[0], array[1], array[2], array[3], _limitFrame[num5], _limitFrame[num5 + 1], _limitFrame[num5 + 2], _t, 9);
		Rotate(array[0], array[1], array[2], array[3], _limitFrame[num5 + 3], _limitFrame[num5 + 4], _limitFrame[num5 + 5], _t, 12);
		double vx = _t[9];
		double vy = _t[10];
		double vz = _t[11];
		double vx2 = _t[12];
		double vy2 = _t[13];
		double vz2 = _t[14];
		if (g >= 0)
		{
			double num6 = _p[a] - _p[g];
			double num7 = _p[a + 1] - _p[g + 1];
			double num8 = _p[a + 2] - _p[g + 2];
			double num9 = Math.Sqrt(num6 * num6 + num7 * num7 + num8 * num8);
			if (num9 > 1E-09)
			{
				Rotate(array[0], array[1], array[2], array[3], _dir[a], _dir[a + 1], _dir[a + 2], _t, 3);
				if (Arc(_t[3], _t[4], _t[5], num6 / num9, num7 / num9, num8 / num9, ref vx, ref vy, ref vz))
				{
					Arc(_t[3], _t[4], _t[5], num6 / num9, num7 / num9, num8 / num9, ref vx2, ref vy2, ref vz2);
				}
			}
		}
		double num10 = vy2 * vz - vz2 * vy;
		double num11 = vz2 * vx - vx2 * vz;
		double num12 = vx2 * vy - vy2 * vx;
		double num13 = num * vx2 + num2 * vy2 + num3 * vz2;
		double num14 = num * vx + num2 * vy + num3 * vz;
		double num15 = num * num10 + num2 * num11 + num3 * num12;
		double num16 = _cosLimit[i];
		double num17 = _sinLimit[i];
		switch ((ChainLimitKind)_limitKind[i])
		{
		case ChainLimitKind.Cone:
		{
			if (num14 >= num16)
			{
				return;
			}
			double num19 = Math.Sqrt(num13 * num13 + num15 * num15);
			if (num19 < 1E-09)
			{
				num13 = 0.0;
				num15 = 1.0;
				num19 = 1.0;
			}
			num13 = num13 / num19 * num17;
			num15 = num15 / num19 * num17;
			num14 = num16;
			break;
		}
		case ChainLimitKind.Hinge:
		{
			double num20 = Math.Sqrt(num14 * num14 + num15 * num15);
			if (num20 < 1E-09)
			{
				num14 = 1.0;
				num15 = 0.0;
			}
			else
			{
				num14 /= num20;
				num15 /= num20;
			}
			num13 = 0.0;
			if (num14 < num16)
			{
				num14 = num16;
				num15 = ((num15 < 0.0) ? (0.0 - num17) : num17);
			}
			break;
		}
		default:
		{
			double value = ((num14 * num14 + num15 * num15 < 1E-18) ? 0.0 : Math.Atan2(num15, num14));
			double value2 = Math.Asin(Math.Clamp(num13, -1.0, 1.0));
			double num18 = Math.Acos(num16);
			if (Math.Abs(value) <= num18 && Math.Abs(value2) <= _yawLimit[i])
			{
				return;
			}
			value = Math.Clamp(value, 0.0 - num18, num18);
			value2 = Math.Clamp(value2, 0.0 - _yawLimit[i], _yawLimit[i]);
			num13 = Math.Sin(value2);
			num14 = Math.Cos(value2) * Math.Cos(value);
			num15 = Math.Cos(value2) * Math.Sin(value);
			break;
		}
		}
		Pull(a, o, num4, num, num2, num3, vx2 * num13 + vx * num14 + num10 * num15, vy2 * num13 + vy * num14 + num11 * num15, vz2 * num13 + vz * num14 + num12 * num15);
	}

	private void Limit(int a, int o, double cos, double sin, double tx, double ty, double tz)
	{
		double num = _p[o] - _p[a];
		double num2 = _p[o + 1] - _p[a + 1];
		double num3 = _p[o + 2] - _p[a + 2];
		double num4 = Math.Sqrt(num * num + num2 * num2 + num3 * num3);
		if (num4 < 1E-09)
		{
			return;
		}
		double num5 = (num * tx + num2 * ty + num3 * tz) / num4;
		if (num5 >= cos)
		{
			return;
		}
		double num6 = num / num4 - tx * num5;
		double num7 = num2 / num4 - ty * num5;
		double num8 = num3 / num4 - tz * num5;
		double num9 = Math.Sqrt(num6 * num6 + num7 * num7 + num8 * num8);
		if (num9 < 1E-09)
		{
			num6 = ty;
			num7 = 0.0 - tx;
			num8 = 0.0;
			num9 = Math.Sqrt(num6 * num6 + num7 * num7);
			if (num9 < 1E-09)
			{
				num6 = 1.0;
				num9 = 1.0;
			}
		}
		num6 /= num9;
		num7 /= num9;
		num8 /= num9;
		Pull(a, o, num4, num / num4, num2 / num4, num3 / num4, tx * cos + num6 * sin, ty * cos + num7 * sin, tz * cos + num8 * sin);
	}

	private void Pull(int a, int o, double len, double ux, double uy, double uz, double lx, double ly, double lz)
	{
		double num = Math.Clamp(ux * lx + uy * ly + uz * lz, -1.0, 1.0);
		double num2 = ux - lx * num;
		double num3 = uy - ly * num;
		double num4 = uz - lz * num;
		double num5 = Math.Sqrt(num2 * num2 + num3 * num3 + num4 * num4);
		double num6 = ((num5 < 1E-09) ? 0.0 : Math.Min(Math.Max(Math.Acos(num) - _limitSnap / len, 0.0) * 0.19999999999999996, 0.03));
		double num7 = ((num5 < 1E-09) ? 0.0 : (Math.Sin(num6) / num5));
		double num8 = Math.Cos(num6);
		Share(a, o, _p[a] + (lx * num8 + num2 * num7) * len - _p[o], _p[a + 1] + (ly * num8 + num3 * num7) * len - _p[o + 1], _p[a + 2] + (lz * num8 + num4 * num7) * len - _p[o + 2], 0.85);
	}

	private void Hold(int a, int b, double rest, double wa, double wb, double stiffness)
	{
		double num = _p[b] - _p[a];
		double num2 = _p[b + 1] - _p[a + 1];
		double num3 = _p[b + 2] - _p[a + 2];
		double num4 = Math.Sqrt(num * num + num2 * num2 + num3 * num3);
		double num5 = wa + wb;
		if (!(num4 < 1E-09) && !(num5 <= 0.0))
		{
			double num6 = (num4 - rest) / (num4 * num5);
			if (stiffness != 1.0)
			{
				num6 *= stiffness;
			}
			if (wa > 0.0)
			{
				Move(a, num * num6 * wa, num2 * num6 * wa, num3 * num6 * wa, 0.25);
			}
			Move(b, (0.0 - num) * num6 * wb, (0.0 - num2) * num6 * wb, (0.0 - num3) * num6 * wb, 0.25);
		}
	}

	private void PushOutOfBox(int o)
	{
		for (int i = 0; i < _n; i++)
		{
			if (_parent[i] < 0)
			{
				continue;
			}
			int num = i * 3;
			double num2 = _radius[i];
			double num3 = _p[num] - _world[o];
			double num4 = _p[num + 1] - _world[o + 1];
			double num5 = _p[num + 2] - _world[o + 2];
			int num6 = -1;
			double num7 = double.MaxValue;
			double num8 = 0.0;
			for (int j = 0; j < 3; j++)
			{
				double num9 = num3 * _world[o + 3 + j * 3] + num4 * _world[o + 4 + j * 3] + num5 * _world[o + 5 + j * 3];
				double num10 = _world[o + 12 + j] + num2;
				double num11 = num10 - Math.Abs(num9);
				if (num11 <= 0.0)
				{
					num6 = -1;
					break;
				}
				if (num11 < num7)
				{
					num7 = num11;
					num6 = j;
					num8 = ((num9 >= 0.0) ? num10 : (0.0 - num10)) - num9;
				}
			}
			if (num6 >= 0)
			{
				_touch[i] = true;
				Move(num, _world[o + 3 + num6 * 3] * num8, _world[o + 4 + num6 * 3] * num8, _world[o + 5 + num6 * 3] * num8, 0.6);
			}
		}
	}

	private void Fit()
	{
		for (int i = 0; i < _capsules; i++)
		{
			if (!double.IsNaN(_fit[i]))
			{
				continue;
			}
			int num = i * 7;
			double num2 = _cap[num];
			double num3 = _cap[num + 1];
			double num4 = _cap[num + 2];
			double num5 = _cap[num + 3] - num2;
			double num6 = _cap[num + 4] - num3;
			double num7 = _cap[num + 5] - num4;
			double num8 = num5 * num5 + num6 * num6 + num7 * num7;
			double num9 = double.MaxValue;
			for (int j = 0; j < _n; j++)
			{
				if (_parent[j] >= 0)
				{
					int num10 = j * 3;
					double num11 = _p[num10] - num2;
					double num12 = _p[num10 + 1] - num3;
					double num13 = _p[num10 + 2] - num4;
					double num14 = ((num8 > 1E-18) ? Math.Clamp((num11 * num5 + num12 * num6 + num13 * num7) / num8, 0.0, 1.0) : 0.0);
					double num15 = num11 - num5 * num14;
					double num16 = num12 - num6 * num14;
					double num17 = num13 - num7 * num14;
					num9 = Math.Min(num9, Math.Sqrt(num15 * num15 + num16 * num16 + num17 * num17) - _radius[j]);
				}
			}
			_fit[i] = num9;
			_cap[num + 6] = Math.Min(_cap[num + 6], num9);
		}
	}

	private bool Inside(int o, double depth)
	{
		double num = _capSub[o];
		double num2 = _capSub[o + 1];
		double num3 = _capSub[o + 2];
		double num4 = _capSub[o + 3] - num;
		double num5 = _capSub[o + 4] - num2;
		double num6 = _capSub[o + 5] - num3;
		double num7 = num4 * num4 + num5 * num5 + num6 * num6;
		for (int i = 0; i < _n; i++)
		{
			if (_parent[i] >= 0)
			{
				int num8 = i * 3;
				double num9 = _p[num8] - num;
				double num10 = _p[num8 + 1] - num2;
				double num11 = _p[num8 + 2] - num3;
				double num12 = ((num7 > 1E-18) ? Math.Clamp((num9 * num4 + num10 * num5 + num11 * num6) / num7, 0.0, 1.0) : 0.0);
				double num13 = num9 - num4 * num12;
				double num14 = num10 - num5 * num12;
				double num15 = num11 - num6 * num12;
				double num16 = _capSub[o + 6] + _radius[i] - depth;
				if (num16 > 0.0 && num13 * num13 + num14 * num14 + num15 * num15 < num16 * num16)
				{
					return true;
				}
			}
		}
		return false;
	}

	private void PushOutOfCapsule(int o)
	{
		double num = _capSub[o];
		double num2 = _capSub[o + 1];
		double num3 = _capSub[o + 2];
		double num4 = _capSub[o + 3] - num;
		double num5 = _capSub[o + 4] - num2;
		double num6 = _capSub[o + 5] - num3;
		double num7 = num4 * num4 + num5 * num5 + num6 * num6;
		for (int i = 0; i < _n; i++)
		{
			if (_parent[i] >= 0)
			{
				int num8 = i * 3;
				double num9 = _p[num8] - num;
				double num10 = _p[num8 + 1] - num2;
				double num11 = _p[num8 + 2] - num3;
				double num12 = ((num7 > 1E-18) ? Math.Clamp((num9 * num4 + num10 * num5 + num11 * num6) / num7, 0.0, 1.0) : 0.0);
				double num13 = num9 - num4 * num12;
				double num14 = num10 - num5 * num12;
				double num15 = num11 - num6 * num12;
				double num16 = num13 * num13 + num14 * num14 + num15 * num15;
				double num17 = _capSub[o + 6] + _radius[i];
				if (!(num17 <= 0.0) && !(num16 >= num17 * num17) && !(num16 < 1E-18))
				{
					double num18 = Math.Sqrt(num16);
					double num19 = (num17 - num18) / num18;
					_touch[i] = true;
					Move(num8, num13 * num19, num14 * num19, num15 * num19, 0.6);
				}
			}
		}
	}

	private void Carried(double[] x, int o, double dx, double dy, double dz, double dw)
	{
		Rotate(dx, dy, dz, dw, x[o] - _last[0], x[o + 1] - _last[1], x[o + 2] - _last[2], _t, 0);
		x[o] = _sub[0] + _t[0];
		x[o + 1] = _sub[1] + _t[1];
		x[o + 2] = _sub[2] + _t[2];
	}

	public static void Pose(double[] m, double[] pose)
	{
		pose[0] = m[12];
		pose[1] = m[13];
		pose[2] = m[14];
		double num = Math.Sqrt(m[0] * m[0] + m[1] * m[1] + m[2] * m[2]);
		double num2 = Math.Sqrt(m[4] * m[4] + m[5] * m[5] + m[6] * m[6]);
		double num3 = Math.Sqrt(m[8] * m[8] + m[9] * m[9] + m[10] * m[10]);
		double num4 = m[0] / num;
		double num5 = m[1] / num;
		double num6 = m[2] / num;
		double num7 = m[4] / num2;
		double num8 = m[5] / num2;
		double num9 = m[6] / num2;
		double num10 = m[8] / num3;
		double num11 = m[9] / num3;
		double num12 = m[10] / num3;
		double num13 = num4 + num8 + num12;
		double num15;
		double num16;
		double num17;
		double num18;
		if (num13 > 0.0)
		{
			double num14 = 0.5 / Math.Sqrt(num13 + 1.0);
			num15 = 0.25 / num14;
			num16 = (num9 - num11) * num14;
			num17 = (num10 - num6) * num14;
			num18 = (num5 - num7) * num14;
		}
		else if (num4 > num8 && num4 > num12)
		{
			double num19 = 2.0 * Math.Sqrt(1.0 + num4 - num8 - num12);
			num15 = (num9 - num11) / num19;
			num16 = 0.25 * num19;
			num17 = (num7 + num5) / num19;
			num18 = (num10 + num6) / num19;
		}
		else if (num8 > num12)
		{
			double num20 = 2.0 * Math.Sqrt(1.0 + num8 - num4 - num12);
			num15 = (num10 - num6) / num20;
			num16 = (num7 + num5) / num20;
			num17 = 0.25 * num20;
			num18 = (num11 + num9) / num20;
		}
		else
		{
			double num21 = 2.0 * Math.Sqrt(1.0 + num12 - num4 - num8);
			num15 = (num5 - num7) / num21;
			num16 = (num10 + num6) / num21;
			num17 = (num11 + num9) / num21;
			num18 = 0.25 * num21;
		}
		double num22 = Math.Sqrt(num16 * num16 + num17 * num17 + num18 * num18 + num15 * num15);
		pose[3] = num16 / num22;
		pose[4] = num17 / num22;
		pose[5] = num18 / num22;
		pose[6] = num15 / num22;
	}

	public static void Rotate(double x, double y, double z, double w, double vx, double vy, double vz, double[] o, int at)
	{
		double num = y * vz - z * vy;
		double num2 = z * vx - x * vz;
		double num3 = x * vy - y * vx;
		double num4 = y * num3 - z * num2;
		double num5 = z * num - x * num3;
		double num6 = x * num2 - y * num;
		o[at] = vx + 2.0 * (w * num + num4);
		o[at + 1] = vy + 2.0 * (w * num2 + num5);
		o[at + 2] = vz + 2.0 * (w * num3 + num6);
	}

	private static void Slerp(double[] a, double[] b, double f, double[] o)
	{
		double num = b[3];
		double num2 = b[4];
		double num3 = b[5];
		double num4 = b[6];
		double num5 = a[3] * num + a[4] * num2 + a[5] * num3 + a[6] * num4;
		if (num5 < 0.0)
		{
			num5 = 0.0 - num5;
			num = 0.0 - num;
			num2 = 0.0 - num2;
			num3 = 0.0 - num3;
			num4 = 0.0 - num4;
		}
		double num6;
		double num7;
		if (num5 > 0.9995)
		{
			num6 = 1.0 - f;
			num7 = f;
		}
		else
		{
			double num8 = Math.Acos(num5);
			double num9 = Math.Sin(num8);
			num6 = Math.Sin((1.0 - f) * num8) / num9;
			num7 = Math.Sin(f * num8) / num9;
		}
		double num10 = a[3] * num6 + num * num7;
		double num11 = a[4] * num6 + num2 * num7;
		double num12 = a[5] * num6 + num3 * num7;
		double num13 = a[6] * num6 + num4 * num7;
		double num14 = Math.Sqrt(num10 * num10 + num11 * num11 + num12 * num12 + num13 * num13);
		o[3] = num10 / num14;
		o[4] = num11 / num14;
		o[5] = num12 / num14;
		o[6] = num13 / num14;
	}
}
