using System;
using System.Collections.Generic;
using CellMenu;
using Il2CppSystem.Collections.Generic;

namespace ForgeUI;

internal abstract class PageRows
{
	internal readonly System.Collections.Generic.List<CM_SettingsItem> Items = new System.Collections.Generic.List<CM_SettingsItem>();

	internal abstract PageBuilder Builder { get; }

	internal abstract eSettingsSubMenuId Page { get; }

	internal abstract string Owner { get; }

	internal virtual bool Takes(CM_PageSettings? settings, IntPtr list)
	{
		return true;
	}

	internal abstract void Append(CM_ScrollWindow window, Il2CppSystem.Collections.Generic.List<iScrollWindowContent> content);

	internal virtual void PageReset()
	{
	}

	internal virtual void Update()
	{
	}
}
