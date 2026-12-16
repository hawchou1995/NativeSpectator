using System.Collections.Generic;

namespace ForgeUI;

public abstract class PickerSource
{
	private readonly string[] _allTab = new string[1] { "" };

	public virtual string SlotsHeader => UIKit.Kit.Text("picker.slots");

	public abstract int SlotCount { get; }

	public virtual PickerLayout Layout => PickerLayout.Rows;

	public virtual bool NumberSlots => true;

	public virtual IReadOnlyList<UIControl>? Settings => null;

	public virtual PickerInfo SettingsInfo => new PickerInfo();

	public virtual IReadOnlyList<string> Tabs
	{
		get
		{
			_allTab[0] = UIKit.Kit.Text("picker.all");
			return _allTab;
		}
	}

	public virtual PickerCard? ClearCard => new PickerCard
	{
		Title = UIKit.Kit.Text("picker.clear")
	};

	public abstract PickerCard SlotCard(int slot, bool chosen);

	public virtual PickerPanel? Panel(int slot, int entry)
	{
		return null;
	}

	public virtual string? PickScheme(int slot, int scheme)
	{
		return null;
	}

	public abstract IReadOnlyList<PickerCard> Entries(int tab);

	public virtual IReadOnlyList<PickerCard> Entries(int slot, int tab)
	{
		return Entries(tab);
	}

	public virtual IReadOnlyList<UIControl>? Controls(int slot, int tab)
	{
		return null;
	}

	public virtual PickerInfo Info(int slot, int tab, int entry)
	{
		IReadOnlyList<PickerCard> readOnlyList = Entries(slot, tab);
		PickerCard pickerCard = ((entry >= 0 && entry < readOnlyList.Count) ? readOnlyList[entry] : ((entry < 0) ? SlotCard(slot, chosen: true) : null));
		if (pickerCard != null)
		{
			return new PickerInfo
			{
				Title = pickerCard.Title,
				Subtitle = pickerCard.Subtitle,
				Accent = pickerCard.Accent,
				Icon = pickerCard.Icon,
				Swatch = pickerCard.Swatch
			};
		}
		return new PickerInfo();
	}

	public abstract string? Pick(int slot, int tab, int entry);

	public virtual int FirstSlot()
	{
		return 0;
	}

	public virtual int SlotAfterPick(int slot)
	{
		return slot;
	}

	public virtual void Clicked(PickerClick click)
	{
	}

	public virtual void Shown(int slot, int tab, int firstEntry, int lastEntry, int firstSlot, int lastSlot)
	{
	}

	public virtual void Closed()
	{
	}
}
