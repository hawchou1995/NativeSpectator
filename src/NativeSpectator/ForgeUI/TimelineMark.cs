using UnityEngine;

namespace ForgeUI;

public readonly record struct TimelineMark(uint TimeMs, Color Colour, string Label, int Lane = 0, TimelineShape Shape = TimelineShape.Tick);
