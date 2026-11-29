// SPDX-License-Identifier: MPL-2.0
// Copyright (c) 2026 ChenchenMC <https://github.com/ChenchenMC-cn/EternityCraftLauncher>
using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Microsoft.Win32;

namespace ECL.Services;

/// <summary>
/// Finds the desktop wallpaper so the glass theme can put real content behind its panes.
///
/// <para>Why this exists: WPF cannot refract what is behind the window (no custom shader
/// without precompiled HLSL), so an acrylic window ends up tinting a flat colour — which
/// reads as frosted plastic, not glass. Drawing the wallpaper itself behind the content,
/// blurred, gives the eye something with structure to look through.</para>
/// </summary>
public static class DesktopBackdrop
{
    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern bool SystemParametersInfo(uint action, uint param, System.Text.StringBuilder buffer, uint winIni);

    private const uint SpiGetDeskWallpaper = 0x0073;

    /// <summary>The wallpaper image, frozen for cross-thread use; null when there is none.</summary>
    public static ImageSource? TryLoad(out string? path)
    {
        path = ResolvePath();
        if (path == null || !File.Exists(path)) return null;

        try
        {
            var image = new BitmapImage();
            image.BeginInit();
            image.CacheOption = BitmapCacheOption.OnLoad;
            image.CreateOptions = BitmapCreateOptions.IgnoreColorProfile;
            image.UriSource = new Uri(path, UriKind.Absolute);
            image.EndInit();
            image.Freeze();
            return image;
        }
        catch
        {
            return null;
        }
    }

    private static string? ResolvePath()
    {
        // SystemParametersInfo first: it honours "fit / fill / span" configurations that the
        // registry value sometimes does not. Falls back to the registry, then to the stock
        // Windows image so a machine with a solid-colour background still gets something.
        try
        {
            var buffer = new System.Text.StringBuilder(1024);
            if (SystemParametersInfo(SpiGetDeskWallpaper, (uint)buffer.Capacity, buffer, 0))
            {
                string value = buffer.ToString();
                if (value.Length > 0) return value;
            }
        }
        catch { }

        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(@"Control Panel\Desktop");
            if (key?.GetValue("WallPaper") is string registryPath && registryPath.Length > 0)
                return registryPath;
        }
        catch { }

        string[] stock =
        {
            @"C:\Windows\Web\Wallpaper\Windows\img0.jpg",
            @"C:\Windows\Web\Wallpaper\Windows\img19.jpg",
            @"C:\Windows\Web\Wallpaper\Theme1\img1.jpg"
        };

        foreach (string candidate in stock)
            if (File.Exists(candidate)) return candidate;

        return null;
    }
}
