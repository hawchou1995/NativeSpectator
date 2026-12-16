namespace ForgeVisual;

public sealed class ChainSpec
{
	public double Stiffness { get; set; } = 0.25;

	public double Restore { get; set; }

	public double Damping { get; set; } = 0.3;

	public double Weight { get; set; } = 1.0;

	public double Gravity { get; set; } = 1.0;

	public double Inertia { get; set; } = 0.15;

	public double Radius { get; set; } = 0.001;

	public double AngleLimit { get; set; }

	public bool Upright { get; set; }

	public bool Collide { get; set; } = true;

	public double Scale { get; set; } = 1.0;

	public double Step { get; set; } = 1.0 / 240.0;

	public int Iterations { get; set; } = 6;

	public int LengthPasses { get; set; } = 4;

	public double TurnLimit { get; set; }

	public double RootFollow { get; set; }

	public double Tether { get; set; }

	public static ChainSpec Charm()
	{
		return new ChainSpec();
	}

	public static ChainSpec LongHair()
	{
		return new ChainSpec
		{
			Stiffness = 0.5,
			Restore = 0.5,
			Damping = 0.6,
			Inertia = 0.2,
			Radius = 0.015,
			AngleLimit = 30.0,
			Step = 1.0 / 120.0,
			Iterations = 2,
			LengthPasses = 1,
			TurnLimit = 360.0,
			RootFollow = 0.5,
			Tether = 0.9
		};
	}

	public static ChainSpec ShortHair()
	{
		return new ChainSpec
		{
			Stiffness = 0.75,
			Restore = 0.85,
			Damping = 0.75,
			Inertia = 0.15,
			Radius = 0.012,
			AngleLimit = 18.0,
			Step = 1.0 / 120.0,
			Iterations = 2,
			LengthPasses = 1,
			TurnLimit = 360.0,
			RootFollow = 0.6,
			Tether = 0.5
		};
	}

	public static ChainSpec Skirt()
	{
		return new ChainSpec
		{
			Stiffness = 0.3,
			Restore = 0.4,
			Damping = 0.6,
			Inertia = 0.2,
			Radius = 0.02,
			AngleLimit = 45.0,
			Upright = true,
			Step = 1.0 / 120.0,
			Iterations = 2,
			LengthPasses = 1,
			TurnLimit = 200.0,
			RootFollow = 0.5,
			Tether = 0.45
		};
	}

	public static ChainSpec Tail()
	{
		return new ChainSpec
		{
			Stiffness = 0.3,
			Restore = 0.2,
			Damping = 0.8,
			Inertia = 0.25,
			Radius = 0.01,
			AngleLimit = 45.0,
			Upright = true,
			Step = 1.0 / 120.0,
			Iterations = 2,
			LengthPasses = 1,
			TurnLimit = 360.0,
			RootFollow = 0.4,
			Tether = 0.5
		};
	}
}
