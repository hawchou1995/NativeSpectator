using System;
using System.Collections.Generic;

namespace ForgeReplay;

internal static class BodyStates
{
	internal const int FullBody = 1;

	internal const int AimOffset = 4;

	internal const int UpperBody = 5;

	internal const int Additive = 6;

	internal const int LeftHand = 7;

	internal const int RightHand = 8;

	internal const int Layers = 9;

	internal const int FullWeight = 10;

	internal static readonly int[] Recorded;

	internal const int FadeMs = 100;

	internal const int DeadMs = 2500;

	internal const int ReviveMs = 2300;

	internal const int EquipGunMs = 950;

	internal const int EquipMeleeMs = 720;

	internal const int ThrowMs = 520;

	internal const int SwingMs = 650;

	internal const int ReleaseMs = 600;

	internal const int ShoveMs = 600;

	internal const int RecoilMs = 320;

	private static readonly (int Hash, string Name)[] Seen;

	private static readonly (int Hash, string Name)[] NotSeen;

	private static readonly Dictionary<int, string> Names;

	private static readonly Dictionary<string, int> Hashes;

	private static readonly string[] Families;

	internal const int RifleFamily = 0;

	internal static int Dead => Of("Dead");

	internal static int DeadIdle => Of("Dead_idle");

	internal static int Revive => Of("Revive");

	internal static int UpperRest => Of("Spear_Idle");

	internal static int Empty => Of("empty");

	internal static int Recoil => Of("Rifle_Recoil");

	internal static ulong Key(int slot, int layer)
	{
		return (ulong)(slot * 16 + layer);
	}

	internal static int InteractMs(int type)
	{
		switch (type)
		{
		case 1:
			return 1200;
		case 2:
		case 3:
			return 750;
		case 4:
			return 1650;
		default:
			return 1500;
		}
	}

	static BodyStates()
	{
		Recorded = new int[6] { 1, 4, 5, 6, 7, 8 };
		Seen = new(int, string)[130]
		{
			(-1822188247, "AmmoPack_idle"),
			(-920457963, "ClimbLadder"),
			(-1503198266, "ClimbLadderEnterBottom"),
			(-789000283, "ClimbLadderExitBottom"),
			(-352530914, "ClimbLadderExitTop"),
			(-1674048173, "ConsumablePack_Give"),
			(803981446, "ConsumablePack_Take"),
			(1035492301, "Consumable_Throw"),
			(1115759447, "Consumable_Throw_Charge"),
			(993993995, "Consumable_Throw_Charge_Idle"),
			(1293411866, "Dead"),
			(83611764, "Dead_idle"),
			(1901610868, "DefaultGrip"),
			(483441810, "Default_Movement"),
			(-1013317996, "DefoggerBig"),
			(-654811613, "Delivery_Bio_Tracker_1"),
			(700449694, "Delivery_Mine_Deployer_Direct_1"),
			(1594429564, "DisinfectionPack_idle"),
			(1032512850, "ElevatorHangIdle"),
			(1691821118, "EquipGeneric"),
			(819898422, "EquipKnife"),
			(-438472853, "EquipPrimary"),
			(1834056835, "EquipSecondary"),
			(-145735571, "EquipSledgehammer"),
			(352370365, "EquipSpear"),
			(-620049206, "EquipTool"),
			(1330988760, "FogRepeller"),
			(1741028529, "Fogrepeller_Throw"),
			(-928877594, "Fogrepeller_Throw_Charge"),
			(653427573, "Fogrepeller_Throw_Charge_Idle"),
			(-218021073, "Front_AutoShotgun_3_idle"),
			(-741382112, "Front_AutoShotgun_3_reload"),
			(1848035194, "Front_Machinegun_2_Animation_idle"),
			(-19522769, "Front_Machinegun_2_Animation_reload"),
			(534356912, "Front_Precision_2"),
			(1760124887, "Front_Precision_2_reload"),
			(397869626, "Front_Precision_3_Player_Idle"),
			(-442426492, "Front_Precision_3_Player_Reload"),
			(-1916873227, "Front_Revolver_2_Idle"),
			(-1317794437, "Front_Revolver_2_Reload"),
			(703862305, "Front_Rifle_1"),
			(-1325578341, "Front_Rifle_2"),
			(164621234, "Front_Rifle_2_reload"),
			(-1282331115, "Front_Rifle_3_idle"),
			(736282458, "Front_Rifle_3_reload_animation"),
			(-939384965, "Front_Shotgun_3"),
			(-1906472768, "Front_Shotgun_3_reload"),
			(1558948067, "Generator_Cell"),
			(1159820392, "GlueGrenade"),
			(-1213043458, "Knife_Charge_Left_Idle"),
			(1919317008, "Knife_Charge_Left_Release"),
			(-1463093082, "Knife_Charge_Left_Start"),
			(-2010534627, "Knife_Charge_Left_Start_Crouch"),
			(-1986326628, "Knife_Idle"),
			(-1761847882, "Knife_Idle_crouch"),
			(-564965284, "Knife_JumpLand"),
			(-1667255307, "Knife_JumpMidAir"),
			(1977237811, "Knife_JumpStart"),
			(-736558964, "Knife_Movement"),
			(-1322186900, "Knife_Stand_Shove"),
			(-1298775011, "Knife_SwingLeft"),
			(1436456992, "LockMelter"),
			(2038832366, "MediPack_idle"),
			(-1072057000, "Melee_JumpLand"),
			(680754764, "Melee_JumpMidAir"),
			(1923731407, "Melee_JumpStart"),
			(-900471416, "Melee_Movement"),
			(-1444512546, "Pickup_High"),
			(425517724, "Pickup_Low"),
			(-897945869, "Pickup_Mid"),
			(1342985417, "PistolAimOffset"),
			(-1670623806, "Pistol_JumpLand"),
			(1647296621, "Pistol_JumpStart"),
			(-1775887086, "Pistol_Movement"),
			(638613553, "Pistol_TurnL"),
			(-601930414, "Pistol_TurnR"),
			(726268102, "Player_Reviving_End_Crouch_A"),
			(1252081396, "Player_Reviving_Loop_Crouch_A"),
			(1717050679, "Player_Reviving_Start_Crouch_A"),
			(747021347, "Point_Forward"),
			(-323374038, "Revive"),
			(1044074034, "Rifle1_Reload"),
			(933186518, "RifleAimOffset"),
			(-67153187, "Rifle_JumpLand"),
			(1342791295, "Rifle_JumpMidAir"),
			(-280994169, "Rifle_JumpStart"),
			(-239795699, "Rifle_Movement"),
			(562291691, "Rifle_Recoil"),
			(-1461739520, "Rifle_TurnL"),
			(1389403491, "Rifle_TurnR"),
			(1685361460, "SMG_Front_3_Idle"),
			(-64297445, "SMG_Front_3_Reload"),
			(2037490572, "SMG_Front_4_Idle"),
			(-152047870, "SMG_Front_4_Reload"),
			(-881856248, "Short_Shotgun_2_Player_Idle"),
			(744829067, "Short_Shotgun_2_Player_Reload"),
			(-1346223135, "Shotgun_front_2_idle"),
			(-1479046558, "Shotgun_front_2_reloadPump"),
			(902343739, "SledgeHammer_fp_arms"),
			(-716001131, "Sledgehammer_Charge_Left_Idle"),
			(-1151125288, "Sledgehammer_Charge_Left_Release"),
			(1925750954, "Sledgehammer_Charge_Left_Start"),
			(1494636819, "Sledgehammer_Crouch_Shove"),
			(591244724, "Sledgehammer_Idle"),
			(-473234945, "Sledgehammer_Idle_crouch"),
			(-1006218459, "Sledgehammer_Stand_Shove"),
			(760775911, "Sledgehammer_SwingLeft"),
			(1772682815, "Spear_Charge_Left_Idle"),
			(1545509211, "Spear_Charge_Left_Release"),
			(995717778, "Spear_Charge_Left_Release_Crouch"),
			(1148653586, "Spear_Charge_Left_Start"),
			(-755339932, "Spear_Charge_Left_Start_Crouch"),
			(1429950081, "Spear_Idle"),
			(1213524166, "Spear_Idle_crouch"),
			(739908351, "Spear_JumpLand"),
			(989329963, "Spear_JumpStart"),
			(642796079, "Spear_Movement"),
			(-38011131, "Spear_SwingLeft"),
			(-593336433, "Spear_SwingLeft_crouch"),
			(1662624979, "Stock_Pistol_1"),
			(122605288, "Stock_Pistol_1_reload"),
			(-1959085039, "Stock_Precision_2"),
			(-634392596, "TerminalConsole_Idle"),
			(611019729, "Tool_Grip_2"),
			(85000065, "Tools_Grip_1"),
			(2022056779, "Turret_Base_1"),
			(1757887940, "empty"),
			(1592261978, "fps_hands_idle"),
			(-2073717886, "fps_shoulder_pose"),
			(564600263, "hackingtool_idle")
		};
		NotSeen = new(int, string)[6]
		{
			(937380992, "Consumable_Mine_Use"),
			(379251778, "Default_JumpLand"),
			(-1979073724, "Default_JumpMidAir"),
			(-1893878292, "Default_JumpStart"),
			(274414215, "Pistol_JumpMidAir"),
			(-1883503080, "Spear_JumpMidAir")
		};
		Names = new Dictionary<int, string>();
		Hashes = new Dictionary<string, int>();
		Families = new string[6] { "Rifle", "Pistol", "Melee", "Default", "Knife", "Spear" };
		(int, string)[][] array = new(int, string)[2][] { Seen, NotSeen };
		foreach ((int, string)[] array2 in array)
		{
			for (int j = 0; j < array2.Length; j++)
			{
				var (num, text) = array2[j];
				Names[num] = text;
				Hashes[text] = num;
			}
		}
	}

	internal static string? Name(int hash)
	{
		if (!Names.TryGetValue(hash, out string value))
		{
			return null;
		}
		return value;
	}

	private static int Of(string name)
	{
		return Hashes[name];
	}

	private static string Family(int family)
	{
		return Families[((uint)family < (uint)Families.Length) ? family : 0];
	}

	internal static int FullBodyState(int family, int locomotion, bool jumped = false)
	{
		return locomotion switch
		{
			3 => Of(Family(family) + "_JumpStart"),
			4 => Of(Family(family) + (jumped ? "_JumpStart" : "_JumpMidAir")),
			5 => Of(Family(family) + "_JumpLand"),
			7 => Of("Dead"),
			8 => Of("ClimbLadder"),
			9 => Of("TerminalConsole_Idle"),
			15 => Of("ElevatorHangIdle"),
			_ => Of(Family(family) + "_Movement"),
		};
	}

	internal static (int State, int Weight) Aim(int family)
	{
		return family switch
		{
			0 => (State: Of("RifleAimOffset"), Weight: 10),
			1 => (State: Of("PistolAimOffset"), Weight: 10),
			_ => (State: Of("RifleAimOffset"), Weight: 0),
		};
	}

	internal static int EquipState(int slot)
	{
		return slot switch
		{
			1 => Of("EquipPrimary"),
			2 => Of("EquipSecondary"),
			3 => Of("EquipTool"),
			10 => 0,
			_ => Of("EquipGeneric"),
		};
	}

	internal static string MeleePrefix(string idleName)
	{
		if (!idleName.EndsWith("_Idle", StringComparison.Ordinal))
		{
			return idleName;
		}
		return idleName.Substring(0, idleName.Length - 5);
	}

	internal static string MeleeEquip(string idleName)
	{
		return "Equip" + MeleePrefix(idleName);
	}

	internal static string MeleeShove(string idleName, bool crouched)
	{
		return MeleePrefix(idleName) + (crouched ? "_Crouch_Shove" : "_Stand_Shove");
	}

	internal static int InteractState(int type)
	{
		return type switch
		{
			0 => Of("Consumable_Mine_Use"),
			1 => Of("Pickup_Low"),
			2 => Of("Pickup_Mid"),
			3 => Of("Pickup_High"),
			4 => Of("Point_Forward"),
			5 => Of("ConsumablePack_Give"),
			6 => Of("ConsumablePack_Take"),
			_ => 0,
		};
	}

	internal static int ThrowState(int status)
	{
		return status switch
		{
			1 => Of("Consumable_Throw_Charge"),
			2 => Of("Consumable_Throw"),
			_ => 0,
		};
	}
}
