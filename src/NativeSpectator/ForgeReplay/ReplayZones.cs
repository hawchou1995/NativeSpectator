using System;
using HawReplayUI;

namespace ForgeReplay;

internal readonly record struct ReplayZones(HudBox Work, HudBox Bottom, HudBox Mission, HudBox Tabs, HudBox Corner, HudBox Cards, HudBox Hints, HudBox Views, HudBox Middle)
{
	private const float SideShare = 0.26f;

	private const float SideMin = 420f;

	private const float SideMax = 760f;

	internal static ReplayZones Of(HudBox screen, float margin, float bar, float row, float gap, float cardWidth, float tabsWidth)
	{
		float num = screen.Left + margin;
		float num2 = screen.Right - margin;
		HudBox bottom = new HudBox(num, screen.Bottom + margin, num2, screen.Bottom + bar);
		HudBox work = new HudBox(num, bottom.Top + gap, num2, screen.Top - margin);
		float num3 = Math.Clamp(work.Width * 0.26f, Math.Min(420f, work.Width / 3f), 760f);
		HudBox corner = new HudBox(num2 - num3, work.Top - row, num2, work.Top);
		HudBox hints = new HudBox(num2 - num3, work.Bottom + row + gap, num2, work.Bottom + 2f * row + gap);
		HudBox cards = new HudBox(num2 - Math.Min(cardWidth, num3), hints.Top + gap, num2, corner.Bottom - gap);
		HudBox tabs = new HudBox(num, work.Bottom, num + Math.Min(tabsWidth, num3), work.Bottom + row);
		HudBox mission = new HudBox(num, tabs.Top + gap, num + num3, work.Top);
		HudBox views = new HudBox(tabs.Right + gap, work.Bottom, num2, work.Bottom + row);
		return new ReplayZones(Middle: new HudBox(mission.Right + gap, views.Top + gap, corner.Left - gap, work.Top), Work: work, Bottom: bottom, Mission: mission, Tabs: tabs, Corner: corner, Cards: cards, Hints: hints, Views: views);
	}

	internal HudBox Panels(float top, float gap)
	{
		return new HudBox(Work.Left, Tabs.Top + gap, Cards.Left - gap, top);
	}
}
