namespace ForgeUI;

public static class HudRegions
{
	public const float Gap = 12f;

	public const float VitalsGap = 8f;

	public const float BuildLabel = 30f;

	public const float BannerRise = 150f;

	public const float NoticesDrop = 150f;

	public static (int X, int Y) Flow(HudRegion region)
	{
		return region switch
		{
			HudRegion.WeaponList => (X: -1, Y: -1),
			HudRegion.Vitals => (X: 0, Y: 1),
			HudRegion.TopCenter => (X: 0, Y: -1),
			HudRegion.Notices => (X: 1, Y: -1),
			HudRegion.RightColumn => (X: -1, Y: -1),
			HudRegion.BottomLeft => (X: 1, Y: 1),
			HudRegion.BottomRight => (X: -1, Y: 1),
			HudRegion.TopRight => (X: -1, Y: -1),
			HudRegion.TopLeft => (X: 1, Y: -1),
			_ => (X: 0, Y: 0),
		};
	}

	internal static RegionFrame? Frame(HudRegion region, in HudScene scene)
	{
		HudBox screen = scene.Screen;
		float margin = scene.Margin;
		float x = (screen.Left + screen.Right) / 2f;
		float num = (screen.Bottom + screen.Top) / 2f;
		float num2 = screen.Height / 2f;
		var (flowX, flowY) = Flow(region);
		switch (region)
		{
		case HudRegion.WeaponList:
		{
			HudBox? vitals = scene.WeaponList;
			if (vitals.HasValue)
			{
				HudBox valueOrDefault2 = vitals.GetValueOrDefault();
				return new RegionFrame(valueOrDefault2.Right + scene.OffsetX, valueOrDefault2.Bottom - 12f + scene.OffsetY, flowX, flowY, screen.Bottom + margin);
			}
			return null;
		}
		case HudRegion.Vitals:
		{
			HudBox? vitals = scene.Vitals;
			if (vitals.HasValue)
			{
				HudBox valueOrDefault = vitals.GetValueOrDefault();
				return new RegionFrame(scene.BarCentre + scene.OffsetX, valueOrDefault.Top + 8f + scene.OffsetY, flowX, flowY, num);
			}
			return null;
		}
		case HudRegion.CenterBanner:
			return new RegionFrame(x, num + 150f, flowX, flowY, num + 150f);
		case HudRegion.TopCenter:
			return new RegionFrame(x, screen.Top - margin, flowX, flowY, num + 150f + 70f);
		case HudRegion.Notices:
			return new RegionFrame(screen.Left + margin, screen.Top - margin - 150f, flowX, flowY, num);
		case HudRegion.RightColumn:
			return new RegionFrame(screen.Right - margin, num + 0.25f * num2, flowX, flowY, num - 0.45f * num2);
		case HudRegion.BottomLeft:
			return new RegionFrame(screen.Left + margin, screen.Bottom + margin, flowX, flowY, num - 0.1f * num2);
		case HudRegion.BottomRight:
			return new RegionFrame(screen.Right - margin, screen.Bottom + margin + 30f, flowX, flowY, num + 0.5f * num2);
		case HudRegion.TopRight:
			return new RegionFrame(screen.Right - margin, screen.Top - margin, flowX, flowY, num + 220f);
		case HudRegion.TopLeft:
			return new RegionFrame(screen.Left + margin, screen.Top - margin, flowX, flowY, num + 220f);
		default:
			return new RegionFrame(x, num, 0, 0, num);
		}
	}

	public static HudBox Box(float x, float y, int fx, int fy, float width, float height)
	{
		float num = ((fx < 0) ? (x - width) : ((fx > 0) ? x : (x - width / 2f)));
		float num2 = ((fy < 0) ? (y - height) : ((fy > 0) ? y : (y - height / 2f)));
		return new HudBox(num, num2, num + width, num2 + height);
	}

	public static (float X, float Y) Root(HudBox box, int fx, int fy)
	{
		return (X: (fx < 0) ? box.Right : ((fx > 0) ? box.Left : ((box.Left + box.Right) / 2f)), Y: (fy < 0) ? box.Top : ((fy > 0) ? box.Bottom : ((box.Bottom + box.Top) / 2f)));
	}
}
