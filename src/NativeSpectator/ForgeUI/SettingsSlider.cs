using System;

namespace ForgeUI;

public sealed record SettingsSlider(string Id, string TextKey, Func<float> Get, Action<float> Set);
