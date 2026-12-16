using System.Collections.Generic;
using BepInEx;

namespace ForgeCore;

public static class ContentFolders
{
	private static ContentFolderIndex? index;

	public static IReadOnlyList<string> Find(string folderName, List<string> errors)
	{
		if (index == null)
		{
			index = ContentFolderIndex.Build(Paths.PluginPath);
		}
		errors.AddRange(index.Errors);
		return index.Find(folderName);
	}
}
