using ForgeCore;

namespace ForgeUI;

public sealed class HudBanner
{
	public string Id { get; }

	public int Priority { get; }

	public bool IsShowing => BannerView.Queue.Current?.Owner == this;

	internal HudBanner(string id, int priority)
	{
		Id = id;
		Priority = priority;
	}

	public void Show(UIText text, NoticeTone tone = NoticeTone.Info, float seconds = 2.5f, UIText? sub = null)
	{
		UITexts texts = UIKit.TextsOf(Id);
		BannerView.Request(this, (text ?? UIText.Empty).In(texts), tone, seconds, (sub ?? UIText.Empty).In(texts));
	}

	public void Hide()
	{
		BannerView.Queue.Hide(this, Frame.GameTime);
	}

	public void Remove()
	{
		BannerView.Unregister(this);
	}
}
