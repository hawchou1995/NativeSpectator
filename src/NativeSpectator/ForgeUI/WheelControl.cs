using System;

namespace ForgeUI;

internal sealed class WheelControl
{
	private readonly Func<int, int> _count;

	private readonly Func<int, int, bool> _usable;

	public const int MaxSlots = 8;

	public float DeadZone { get; set; } = 0.35f;

	public int Pages { get; set; } = 1;

	public bool IsOpen { get; private set; }

	public int Page { get; set; }

	public int Hovered { get; private set; } = -1;

	public int ChosenPage { get; private set; } = -1;

	public int ChosenSlot { get; private set; } = -1;

	public int Count
	{
		get
		{
			if (Pages <= 0)
			{
				return 0;
			}
			return Math.Clamp(_count(Page), 0, 8);
		}
	}

	public WheelControl(Func<int, int> count, Func<int, int, bool> usable)
	{
		_count = count ?? throw new ArgumentNullException("count");
		_usable = usable ?? throw new ArgumentNullException("usable");
	}

	public WheelStep Step(in WheelInput input)
	{
		if (!IsOpen)
		{
			if (!input.Open || input.Lost)
			{
				return WheelStep.None;
			}
			IsOpen = true;
			Page = ((Pages > 0) ? ((Page % Pages + Pages) % Pages) : 0);
			Hovered = -1;
			return WheelStep.Opened;
		}
		if (input.Lost || input.Cancel)
		{
			return Close();
		}
		if (input.Scroll != 0 && Pages > 1)
		{
			Page = ((Page + input.Scroll) % Pages + Pages) % Pages;
		}
		int count = Count;
		Hovered = WheelMath.Slot(input.X, input.Y, count, DeadZone);
		int number = input.Number;
		if (number >= 1 && number <= 8)
		{
			int num = input.Number - 1;
			if (num < count && _usable(Page, num))
			{
				return Choose(num);
			}
		}
		if (input.Click && Hovered >= 0 && _usable(Page, Hovered))
		{
			return Choose(Hovered);
		}
		if (input.End)
		{
			if (Hovered < 0 || !_usable(Page, Hovered))
			{
				return Close();
			}
			return Choose(Hovered);
		}
		return WheelStep.None;
	}

	public WheelStep Close()
	{
		if (!IsOpen)
		{
			return WheelStep.None;
		}
		IsOpen = false;
		Hovered = -1;
		return WheelStep.Closed;
	}

	private WheelStep Choose(int slot)
	{
		ChosenPage = Page;
		ChosenSlot = slot;
		IsOpen = false;
		return WheelStep.Chosen;
	}
}
