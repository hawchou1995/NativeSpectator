using System;

namespace ForgeReplay;

internal static class EventKind
{
	internal const ushort EnemySpawn = 1;

	internal const ushort EnemyGone = 2;

	internal const ushort EnemyHurt = 3;

	internal const ushort EnemyLimb = 4;

	internal const ushort PlayerStatus = 10;

	internal const ushort Shot = 11;

	internal const ushort Melee = 12;

	internal const ushort PlayerHurt = 13;

	internal const ushort Revive = 14;

	internal const ushort Pack = 15;

	internal const ushort Door = 20;

	internal const ushort Scan = 21;

	internal const ushort Puzzle = 22;

	internal const ushort Wave = 23;

	internal const ushort Terminal = 24;

	internal const ushort Generator = 25;

	internal const ushort ItemSpawn = 26;

	internal const ushort ItemState = 27;

	internal const ushort Checkpoint = 28;

	internal const ushort Chat = 29;

	internal const ushort Interact = 30;

	internal const ushort Throw = 31;

	internal const ushort Sentry = 32;

	internal const ushort SentryShot = 33;

	internal const ushort Mine = 34;

	internal const ushort Explosion = 35;

	internal const ushort Tongue = 36;

	internal const ushort Projectile = 37;

	internal const ushort Scream = 38;

	internal const ushort Scout = 39;

	internal const ushort Noise = 40;

	internal const ushort Ping = 41;

	internal const ushort ResourceBox = 42;

	internal const ushort Reactor = 43;

	internal const ushort Environment = 44;

	internal const ushort Presence = 45;

	internal const ushort HostChanged = 46;

	internal const ushort GameLog = 47;

	internal const ushort WeaponSound = 48;

	internal const ushort EnemyAttack = 49;

	internal const ushort EnemyHit = 50;

	internal const ushort EnemyState = 51;

	internal const ushort Reload = 52;

	internal const ushort Wake = 53;

	internal const ushort PlayerMotion = 54;

	internal const ushort PlayerKit = 55;

	internal const ushort ReviveBy = 56;

	internal const ushort Supply = 57;

	internal const ushort Objective = 58;

	internal const ushort Disinfection = 59;

	internal const ushort Music = 60;

	internal const ushort Foam = 61;

	internal const ushort PlayerGun = 62;

	internal const ushort MeleeCharge = 63;

	internal const ushort Say = 64;

	internal const ushort WorldEvent = 65;

	internal const ushort ZoneLights = 66;

	internal const ushort Intel = 67;

	internal const ushort ObjectiveTimer = 68;

	internal const ushort EnemyMind = 69;

	internal const ushort EnemyBeat = 70;

	internal const ushort EnemyLook = 71;

	internal const ushort Thrown = 72;

	internal const ushort TerminalLine = 73;

	internal const ushort TerminalState = 74;

	internal const ushort TerminalInput = 75;

	internal const ushort WeakLock = 76;

	internal const ushort Bulkhead = 77;

	internal const ushort HsuActivator = 78;

	internal const ushort Portal = 79;

	internal const ushort GeneratorCluster = 80;

	internal const ushort FogTurbine = 81;

	internal const ushort Cluster = 82;

	internal const ushort Holopath = 83;

	internal const ushort ScanMove = 84;

	internal const ushort Spitter = 85;

	internal const ushort Boosters = 86;

	internal const ushort InteractHold = 87;

	internal const ushort PlayerPlace = 88;

	internal const ushort ReactorText = 89;

	internal const ushort EnemyHealth = 90;

	internal const ushort PlayerHealth = 91;

	internal const ushort WakeUp = 92;

	internal const ushort SentryAmmo = 93;

	internal const ushort ShownName = 94;

	internal const ushort ShownFx = 95;

	internal const ushort ShownSound = 96;

	internal const ushort ShownPose = 98;

	internal const ushort ShownModelState = 99;

	internal const ushort MeleeHit = 100;

	internal const ushort Note = 101;

	internal const ushort ShownHeld = 102;

	internal const ushort ShownLoop = 103;

	internal const ushort HostHit = 104;

	internal const ushort HostWake = 105;

	internal const ushort HostLink = 106;

	internal const ushort PlayerAim = 108;

	internal const ushort HostSupply = 109;

	internal const ushort HostPack = 110;

	internal const ushort HostHurt = 111;

	internal const ushort HostRay = 112;

	internal const ushort PlayerAnimLayer = 113;

	internal const ushort TrackedObject = 114;

	internal const ushort TrackedState = 115;

	internal static bool IsExtraState(ushort kind)
	{
		switch (kind)
		{
		case 62:
		case 63:
		case 66:
		case 68:
		case 69:
		case 71:
		case 72:
		case 74:
		case 76:
		case 77:
		case 78:
		case 79:
		case 80:
		case 81:
		case 82:
		case 83:
		case 84:
		case 85:
		case 86:
		case 87:
		case 88:
		case 89:
		case 92:
		case 93:
		case 94:
		case 98:
		case 99:
		case 102:
		case 103:
		case 108:
		case 113:
		case 114:
		case 115:
			return true;
		default:
			return false;
		}
	}

	internal static bool Ends(ushort kind, ReadOnlySpan<byte> payload)
	{
		if (kind != 61 && kind != 72 && kind != 98 && kind != 99 && kind != 32 && kind != 34 && kind != 102 && kind != 103)
		{
			return false;
		}
		int i = 0;
		int num = ((kind != 98) ? 1 : 3);
		for (int j = 0; j < num; j++)
		{
			for (; i < payload.Length && (payload[i] & 0x80u) != 0; i++)
			{
			}
			i++;
		}
		if (i >= payload.Length)
		{
			return false;
		}
		switch (kind)
		{
		case 32:
		case 34:
			return payload[i] != 0;
		case 103:
			return payload[i] == 0;
		case 102:
			return payload[i] == 4;
		default:
			return payload[i] == 2;
		}
	}
}
