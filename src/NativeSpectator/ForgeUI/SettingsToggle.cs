using System;

namespace ForgeUI;

public sealed record SettingsToggle(UIText Title, Func<bool> Get, Action<bool> Set, Func<bool>? Enabled = null, Func<UIText?>? Hint = null) : SettingsRow();
