using System;
using System.Collections.Generic;
using System.IO;

namespace ForgeCore;

internal sealed class ContentFolderIndex
{
	private readonly Dictionary<string, SortedSet<string>> byName = new Dictionary<string, SortedSet<string>>(StringComparer.OrdinalIgnoreCase);

	internal List<string> Errors { get; } = new List<string>();

	internal static ContentFolderIndex Build(string root)
	{
		ContentFolderIndex contentFolderIndex = new ContentFolderIndex();
		Stack<string> stack = new Stack<string>();
		stack.Push(root);
		while (stack.Count != 0)
		{
			string text = stack.Pop();
			string[] directories;
			try
			{
				directories = Directory.GetDirectories(text);
			}
			catch (Exception ex)
			{
				contentFolderIndex.Errors.Add(text + ": could not enumerate folders: " + ex);
				continue;
			}
			string[] array = directories;
			foreach (string text2 in array)
			{
				string fileName = Path.GetFileName(text2);
				if (!contentFolderIndex.byName.TryGetValue(fileName, out SortedSet<string> value))
				{
					value = (contentFolderIndex.byName[fileName] = new SortedSet<string>(StringComparer.Ordinal));
				}
				value.Add(Path.GetFullPath(text2));
				stack.Push(text2);
			}
		}
		return contentFolderIndex;
	}

	internal IReadOnlyList<string> Find(string folderName)
	{
		if (!byName.TryGetValue(folderName, out SortedSet<string> value))
		{
			return Array.Empty<string>();
		}
		return new List<string>(value);
	}
}
