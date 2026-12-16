using System;
using System.Collections.Generic;
using Il2CppSystem;
using Player;
using RootMotion.FinalIK;
using UnityEngine;

namespace ForgeVisual;

internal sealed class IkPause
{
	internal static readonly IkPause None = new IkPause(System.Array.Empty<Behaviour>(), System.Array.Empty<bool[]>(), null);

	private static readonly int[] Spine = new int[5] { 7, 8, 9, 18, 19 };

	private readonly Behaviour[] _solvers;

	private readonly bool[][] _moves;

	private readonly bool[] _were;

	private readonly bool[] _holdJoints = new bool[50];

	private readonly PlayerSyncIK? _sync;

	private bool _syncWas;

	private bool _heldLeft;

	private bool _heldRight;

	private bool _heldAim;

	private float _left;

	private float _right;

	private float _aim;

	private float _look;

	private bool _held;

	private IkPause(Behaviour[] solvers, bool[][] moves, PlayerSyncIK? sync)
	{
		_solvers = solvers;
		_moves = moves;
		_were = new bool[solvers.Length];
		_sync = sync;
	}

	internal static IkPause Of(PlayerAgent agent, Transform?[]? bones)
	{
		Behaviour[] array = Solvers(agent);
		bool[][] array2 = new bool[array.Length][];
		for (int i = 0; i < array.Length; i++)
		{
			bool[] array3 = (array2[i] = new bool[50]);
			if (bones == null)
			{
				System.Array.Fill(array3, value: true);
				continue;
			}
			LimbIK limbIK = array[i].TryCast<LimbIK>();
			if (limbIK != null && limbIK.solver != null)
			{
				IKSolverTrigonometric.TrigonometricBone[] array4 = new IKSolverTrigonometric.TrigonometricBone[3]
				{
					limbIK.solver.bone1,
					limbIK.solver.bone2,
					limbIK.solver.bone3
				};
				foreach (IKSolverTrigonometric.TrigonometricBone trigonometricBone in array4)
				{
					for (int k = 0; k < 50; k++)
					{
						if (trigonometricBone?.transform != null && bones[k] != null && trigonometricBone.transform.Pointer == bones[k].Pointer)
						{
							array3[k] = true;
						}
					}
				}
				if (array3[11] || array3[12] || array3[13])
				{
					array3[10] = true;
				}
				if (array3[15] || array3[16] || array3[17])
				{
					array3[14] = true;
				}
				continue;
			}
			string name = array[i].GetIl2CppType().Name;
			if ((name == "AimIK" || name == "LookAtIK") ? true : false)
			{
				int[] spine = Spine;
				foreach (int num in spine)
				{
					array3[num] = true;
				}
			}
			else
			{
				for (int l = 0; l < 50; l++)
				{
					array3[l] = true;
				}
			}
		}
		PlayerSyncIK syncIK = agent.SyncIK;
		return new IkPause(array, array2, (syncIK != null && !syncIK.WasCollected) ? syncIK : null);
	}

	internal static Behaviour[] Solvers(PlayerAgent agent)
	{
		List<Behaviour> found = new List<Behaviour>();
		HashSet<System.IntPtr> seen = new HashSet<System.IntPtr>();
		Scan(agent);
		Scan(agent.AnimatorBody);
		Scan(agent.SyncIK);
		return found.ToArray();
		void Scan(Component? root)
		{
			if (root == null || root.WasCollected)
			{
				return;
			}
			foreach (MonoBehaviour componentsInChild in root.GetComponentsInChildren<MonoBehaviour>(includeInactive: true))
			{
				Il2CppSystem.Type il2CppType = componentsInChild.GetIl2CppType();
				if (((il2CppType.Namespace ?? "").StartsWith("RootMotion.FinalIK", System.StringComparison.Ordinal) || il2CppType.Name == "PlayerSyncIK") && seen.Add(componentsInChild.Pointer))
				{
					found.Add(componentsInChild);
				}
			}
		}
	}

	internal void Hold(float[] covered)
	{
		if (_held && SameJoints(covered))
		{
			return;
		}
		Release();
		_held = true;
		for (int i = 0; i < _holdJoints.Length; i++)
		{
			_holdJoints[i] = covered[i] > 0f;
		}
		bool flag = covered[0] > 0f;
		for (int j = 0; j < _solvers.Length; j++)
		{
			Behaviour behaviour = _solvers[j];
			_were[j] = false;
			if (!(behaviour == null) && !behaviour.WasCollected && behaviour.enabled && !((_sync != null && behaviour.Pointer == _sync.Pointer) ? (!flag) : (!Touches(_moves[j], covered))))
			{
				_were[j] = true;
				behaviour.enabled = false;
			}
		}
		if (!(_sync == null) && !_sync.WasCollected)
		{
			_syncWas = flag && _sync.IsEnabled();
			if (_syncWas)
			{
				_sync.Disable();
			}
			_heldLeft = Any(covered, 10, 13);
			_heldRight = Any(covered, 14, 17);
			_heldAim = Touches(Spine, covered);
			if (_heldLeft)
			{
				_left = _sync.m_leftArmWeightTarget;
				_sync.SetLeftArmWeight(0f);
			}
			if (_heldRight)
			{
				_right = _sync.m_rightArmSolver?.IKPositionWeight ?? 0f;
				_sync.SetRightArmWeight(0f);
			}
			if (_heldAim)
			{
				_aim = _sync.m_aimWeightTarget;
				_look = _sync.m_lookWeightTarget;
				_sync.SetAimWeight(0f);
				_sync.SetLookWeight(0f);
			}
		}
	}

	internal bool Moves(int joint)
	{
		for (int i = 0; i < _solvers.Length; i++)
		{
			if (_moves[i][joint] && _solvers[i] != null && !_solvers[i].WasCollected && _solvers[i].enabled)
			{
				return true;
			}
		}
		return false;
	}

	private bool SameJoints(float[] covered)
	{
		for (int i = 0; i < _holdJoints.Length; i++)
		{
			if (_holdJoints[i] != covered[i] > 0f)
			{
				return false;
			}
		}
		return true;
	}

	internal void Release()
	{
		if (!_held)
		{
			return;
		}
		_held = false;
		for (int i = 0; i < _solvers.Length; i++)
		{
			if (_were[i] && _solvers[i] != null && !_solvers[i].WasCollected)
			{
				_solvers[i].enabled = true;
			}
		}
		if (!(_sync == null) && !_sync.WasCollected)
		{
			if (_heldLeft)
			{
				_sync.SetLeftArmWeight(_left);
			}
			if (_heldRight)
			{
				_sync.SetRightArmWeight(_right);
			}
			if (_heldAim)
			{
				_sync.SetAimWeight(_aim);
				_sync.SetLookWeight(_look);
			}
			if (_syncWas)
			{
				_sync.Enable();
			}
			_syncWas = (_heldLeft = (_heldRight = (_heldAim = false)));
		}
	}

	private static bool Touches(bool[] moves, float[] covered)
	{
		for (int i = 0; i < moves.Length; i++)
		{
			if (moves[i] && covered[i] > 0f)
			{
				return true;
			}
		}
		return false;
	}

	private static bool Touches(int[] joints, float[] covered)
	{
		foreach (int num in joints)
		{
			if (covered[num] > 0f)
			{
				return true;
			}
		}
		return false;
	}

	private static bool Any(float[] covered, int from, int to)
	{
		for (int i = from; i <= to; i++)
		{
			if (covered[i] > 0f)
			{
				return true;
			}
		}
		return false;
	}
}
