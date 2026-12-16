using System;

namespace ForgeUI;

[Flags]
public enum GameHudPart
{
	None = 0,
	Vitals = 1,
	WeaponList = 2,
	Objectives = 4,
	Crosshair = 8,
	Interaction = 0x10,
	NavMarkers = 0x20,
	Chat = 0x40,
	Subtitles = 0x80,
	Teammates = 0x100,
	Compass = 0x200,
	CrosshairFeedback = 0x400,
	ScreenFlash = 0x800,
	GlassShatter = 0x1000,
	GlassReflection = 0x2000,
	Stamina = 0x4000,
	Watermark = 0x8000,
	GlassCurve = 0x10000,
	All = 0x1FFFF
}
