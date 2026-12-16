using ForgeCore;

namespace ForgeUI;

public sealed class HudNotices
{
	public string Id { get; }

	internal HudNotices(string id)
	{
		Id = id;
	}

	public void Push(UIText text, NoticeTone tone = NoticeTone.Info, float seconds = 4f)
	{
		NoticesView.Queue.Push((text ?? UIText.Empty).In(UIKit.TextsOf(Id)), tone, seconds, Frame.GameTime, this);
	}

	public void Clear()
	{
		NoticesView.Queue.Clear(this);
	}
}
