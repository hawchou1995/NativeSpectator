using System;
using ForgeCore;
using HarmonyLib;
using Player;

namespace ForgeUI;

public sealed class GameVitals
{
	[PatchGroup(PatchGroup.Vitals)]
	[HarmonyPatch(typeof(PlayerGuiLayer), "UpdateHealth")]
	private static class HealthShown
	{
		private static void Postfix(bool meleeBuffActive)
		{
			UIKit.Vitals.MeleeBuff = meleeBuffActive;
		}
	}

	private int _frame = -1;

	private float _health;

	private float _infection;

	private float _heartPulse;

	private float _heartLevel;

	private int _heartRate;

	private bool _alive;

	private bool _downed;

	private bool _lowStamina;

	private PlayerHold _held;

	public int HeartRate
	{
		get
		{
			Read();
			return _heartRate;
		}
	}

	public float HeartPulse
	{
		get
		{
			Read();
			return _heartPulse;
		}
	}

	public float HeartLevel
	{
		get
		{
			Read();
			return _heartLevel;
		}
	}

	public bool LowStamina
	{
		get
		{
			Read();
			return _lowStamina;
		}
	}

	public float Health
	{
		get
		{
			Read();
			return _health;
		}
	}

	public float Infection
	{
		get
		{
			Read();
			return _infection;
		}
	}

	public bool Alive
	{
		get
		{
			Read();
			return _alive;
		}
	}

	public bool Downed
	{
		get
		{
			Read();
			return _downed;
		}
	}

	public PlayerHold Held
	{
		get
		{
			Read();
			return _held;
		}
	}

	public bool MeleeBuff { get; private set; }

	internal GameVitals()
	{
	}

	private void Read()
	{
		if (_frame == Frame.Count)
		{
			return;
		}
		_frame = Frame.Count;
		_health = (_infection = (_heartPulse = (_heartLevel = 0f)));
		_heartRate = 0;
		_alive = (_downed = (_lowStamina = false));
		_held = PlayerHold.None;
		try
		{
			PlayerAgent local = Players.Local;
			if (!(local == null) && !local.WasCollected)
			{
				PUI_LocalPlayerStatus pUI_LocalPlayerStatus = GuiManager.PlayerLayer?.m_playerStatus;
				if (pUI_LocalPlayerStatus != null && !pUI_LocalPlayerStatus.WasCollected)
				{
					float currentBPM = pUI_LocalPlayerStatus.m_currentBPM;
					_heartRate = HeartBeat.Shown(pUI_LocalPlayerStatus.m_randomizedBPM, currentBPM);
					_heartPulse = HeartBeat.Pulse(pUI_LocalPlayerStatus.m_BPMpulseWaveRadians);
					_heartLevel = HeartBeat.Level(currentBPM, pUI_LocalPlayerStatus.m_BPMMin, pUI_LocalPlayerStatus.m_BPMMax);
					_lowStamina = pUI_LocalPlayerStatus.m_staminaWarningLooping;
				}
				Dam_PlayerDamageBase damage = local.Damage;
				if (damage != null)
				{
					_health = ((damage.HealthMax > 0f) ? Ease.Clamp01(damage.Health / damage.HealthMax) : 0f);
					_infection = Ease.Clamp01(damage.Infection);
				}
				_alive = local.Alive;
				_downed = GameTeammates.IsDowned(local);
				_held = GameTeammates.HoldOf(local);
			}
		}
		catch (Exception ex)
		{
			Plugin.Error("ui-reading-local-players-health-failed", "Reading the local player's health failed: " + ex);
		}
	}
}
