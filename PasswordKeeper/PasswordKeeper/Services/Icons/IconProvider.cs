using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia.Platform;

namespace PasswordKeeper.Services.Icons;

public static class IconProvider
{
    private const string ICONS_FOLDER = "avares://PasswordKeeper/Assets/Icons";
    private const string DEFAULT_ICON_FILE_NAME = "globe.png";

    private static readonly IReadOnlyList<string> _icons =
    [
        .. AssetLoader
            .GetAssets(new Uri(ICONS_FOLDER), null)
            .Select(uri => uri.ToString())
            .OrderBy(icon => IsDefaultIcon(icon) ? 0 : 1)
            .ThenBy(icon => icon, StringComparer.OrdinalIgnoreCase),
    ];

    public static IReadOnlyList<string> Icons => _icons;

    public static string? DefaultIcon { get; } = _icons.FirstOrDefault(IsDefaultIcon);

    private static bool IsDefaultIcon(string icon) =>
        icon.EndsWith("/" + DEFAULT_ICON_FILE_NAME, StringComparison.OrdinalIgnoreCase);
}
