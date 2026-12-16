using System;
using System.Collections.Generic;

namespace ForgeUI;

public sealed record SettingsChoice(UIText Title, IReadOnlyList<UIText> Options, Func<int> Get, Action<int> Set, Func<bool>? Enabled = null, Func<UIText?>? Hint = null) : SettingsRow();
