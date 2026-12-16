using UnityEngine;

namespace ForgeUI;

public readonly record struct TimelineSpan(uint FromMs, uint ToMs, Color Colour);
