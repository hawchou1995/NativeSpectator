using System;

namespace ForgeAudio;

[Flags]
public enum WeaponAction
{
	ReloadStart = 1,
	ReloadDone = 2,
	DryFire = 4
}
