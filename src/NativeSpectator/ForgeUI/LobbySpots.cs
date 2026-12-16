using System;

namespace ForgeUI;

internal readonly struct LobbySpots
{
	internal int Rows { get; }

	internal int StripRows { get; }

	internal float Length { get; }

	internal float X { get; }

	internal float Y { get; }

	internal float StepY { get; }

	internal float Scale { get; }

	internal float Squash { get; }

	internal LobbySpots(int rows, float length, float x, float y, float stepY, float scale, float squash = 1f, int reserved = 0)
	{
		StripRows = Math.Min(reserved, rows);
		Rows = rows - StripRows;
		Length = length;
		X = x;
		Y = y;
		StepY = stepY;
		Scale = scale;
		Squash = squash;
	}

	internal (float X, float Y) At(int row, float offset)
	{
		return (X: X + offset * Scale, Y: Y + StepY * (float)row);
	}
}
