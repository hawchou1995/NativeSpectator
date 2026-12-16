using UnityEngine;

namespace ForgeUI;

internal static class UIKitIcons
{
	internal static readonly IconBook<Sprite> Book = new IconBook<Sprite>(UIKit.LoadIcon, UIKit.GameSprite, delegate(string message)
	{
		Plugin.Error("ui-icon-book-problem", message);
	});
}
