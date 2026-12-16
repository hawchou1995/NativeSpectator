using System;
using CellMenu;
using UnityEngine;

namespace ForgeUI;

internal static class ConfirmWindow
{
	private static readonly Vector2 Size = new Vector2(760f, 300f);

	private static readonly Color Plate = new Color(0.05f, 0.06f, 0.07f, 1f);

	private static MenuBarPage? _page;

	private static CM_MenuBar? _bar;

	private static int _version = -1;

	private static bool _closing;

	internal static bool Open
	{
		get
		{
			if (_page != null)
			{
				return _page.IsOpen;
			}
			return false;
		}
	}

	internal static void Follow()
	{
		ConfirmQueue<ConfirmQuestion> queue = ConfirmDialogs.Queue;
		if (_page != null && _version == queue.Version && _bar != null && !_bar.WasCollected && _bar.gameObject.activeInHierarchy)
		{
			return;
		}
		Close();
		CM_MenuBar cM_MenuBar = MenuBar.ActiveBar();
		if (!(cM_MenuBar == null))
		{
			try
			{
				Build(cM_MenuBar, queue.Current);
			}
			catch (Exception ex)
			{
				Close();
				Plugin.Error("ui-confirmation-window-could-not-be-opened", "The confirmation window could not be opened (the question waits): " + ex);
				return;
			}
			_version = queue.Version;
		}
	}

	private static void Build(CM_MenuBar bar, ConfirmQuestion question)
	{
		_bar = bar;
		Transform root;
		Vector2 size;
		CM_ScrollWindow window = MenuBar.CreateWindow(bar, RichText.Plain(question.TitleText), Size, out root, out size);
		_page = new MenuBarPage("ForgeUI/Confirm", question.Mod.Texts, window, root, size, Cancelled, null)
		{
			Bar = bar
		};
		_page.AddRect(-24f, 24f, size.x + 48f, size.y + 48f, Plate);
		string bodyText = question.BodyText;
		if (bodyText.Length > 0)
		{
			_page.AddText(UIText.Plain(bodyText));
		}
		float num = AddButton(question.NoText, size.x - 20f, 0f - size.y + 10f, ConfirmAnswer.Cancel);
		AddButton(question.YesText, size.x - 20f - num - 40f, 0f - size.y + 10f, ConfirmAnswer.Confirm);
		_page.Show();
		_page.Raise(20);
	}

	private static float AddButton(string text, float right, float bottom, ConfirmAnswer answer)
	{
		CM_MenuBarItem cM_MenuBarItem = _page.AddButton(UIText.Plain(RichText.Plain(text)), 0f, 0f, delegate
		{
			Answer(answer);
		}, 320f);
		float x = cM_MenuBarItem.GetSize().x;
		cM_MenuBarItem.transform.localPosition = new Vector3(right - x, bottom + 30f, 0f);
		return x;
	}

	private static void Answer(ConfirmAnswer answer)
	{
		Close();
		ConfirmDialogs.Queue.Answer(answer);
	}

	private static void Cancelled()
	{
		if (!_closing)
		{
			Close();
			ConfirmDialogs.Queue.Answer(ConfirmAnswer.Cancel);
		}
	}

	internal static void BarHidPopups(CM_MenuBar bar)
	{
		if (_page != null && !(_bar == null) && !(_bar.Pointer != bar.Pointer) && _page.IsOpen)
		{
			_page.Close();
		}
	}

	internal static void Close()
	{
		if (_page == null)
		{
			return;
		}
		_closing = true;
		try
		{
			_page?.Destroy();
		}
		catch (Exception ex)
		{
			Plugin.Error("ui-closing-confirmation-window-failed", "Closing the confirmation window failed: " + ex);
		}
		finally
		{
			_page = null;
			_bar = null;
			_version = -1;
			_closing = false;
		}
	}
}
