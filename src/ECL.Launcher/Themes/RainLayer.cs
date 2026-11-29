// SPDX-License-Identifier: MPL-2.0
// Copyright (c) 2026 ChenchenMC <https://github.com/ChenchenMC-cn/EternityCraftLauncher>
using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;

namespace ECL.Themes;

/// <summary>
/// Rain on glass, for the liquid-glass theme.
///
/// <para>WPF cannot refract what is behind the window, so a droplet here is an
/// <em>impression</em> rather than an optic: a bright rim, a dark lower edge and a small
/// specular dot. That combination is what the eye reads as a water bead — the same trick
/// used by hand-painted glass in 2D art, and it costs one ellipse each.</para>
///
/// <para>Positions come from a fixed seed so the window looks the same on every launch;
/// a handful of droplets slide slowly, because a static field of beads looks like a
/// texture, not like water.</para>
/// </summary>
public static class RainLayer
{
    /// <summary>Draws <paramref name="count"/> droplets into the canvas.</summary>
    public static void Populate(Canvas canvas, int count = 64, bool animate = true)
    {
        canvas.Children.Clear();

        // Deterministic: a different seed per launch would make the UI feel unstable.
        var rng = new Random(20261129);

        for (int i = 0; i < count; i++)
        {
            // Most beads are small; a few large ones carry the effect.
            double size = rng.NextDouble() < 0.78
                ? 5 + rng.NextDouble() * 9
                : 14 + rng.NextDouble() * 22;

            // Big beads are rarer and dimmer: 20 large bright circles look like confetti.
            byte rim = (byte)(size > 14 ? 110 : 150);
            byte body = (byte)(size > 14 ? 26 : 38);

            var bead = new Grid
            {
                Width = size,
                Height = size,
                IsHitTestVisible = false,
                Opacity = 0.55 + rng.NextDouble() * 0.35
            };

            // Body: light gathering toward the top-left, fading out.
            bead.Children.Add(new Ellipse
            {
                Fill = new RadialGradientBrush
                {
                    GradientOrigin = new Point(0.32, 0.28),
                    Center = new Point(0.32, 0.28),
                    RadiusX = 0.95,
                    RadiusY = 0.95,
                    GradientStops =
                    {
                        new GradientStop(Color.FromArgb(body, 0xFF, 0xFF, 0xFF), 0),
                        new GradientStop(Color.FromArgb((byte)(body / 3), 0xFF, 0xFF, 0xFF), 0.55),
                        new GradientStop(Color.FromArgb(0x00, 0xFF, 0xFF, 0xFF), 1)
                    }
                }
            });

            // Rim: the meniscus. Brighter at the top, gone at the bottom — a symmetric ring
            // reads as a bubble instead of a bead.
            bead.Children.Add(new Ellipse
            {
                StrokeThickness = Math.Max(0.8, size / 26),
                Stroke = new LinearGradientBrush(
                    Color.FromArgb(rim, 0xFF, 0xFF, 0xFF),
                    Color.FromArgb(0x00, 0xFF, 0xFF, 0xFF), 90)
            });

            // Specular dot: the single highlight that sells the curvature.
            double dot = Math.Max(1.2, size * 0.16);
            bead.Children.Add(new Ellipse
            {
                Width = dot,
                Height = dot,
                HorizontalAlignment = HorizontalAlignment.Left,
                VerticalAlignment = VerticalAlignment.Top,
                Margin = new Thickness(size * 0.26, size * 0.2, 0, 0),
                Fill = new SolidColorBrush(Color.FromArgb(0xB4, 0xFF, 0xFF, 0xFF))
            });

            double x = rng.NextDouble() * canvas.ActualWidth;
            double y = rng.NextDouble() * canvas.ActualHeight;

            // ActualWidth is 0 before the first layout pass; fall back to a nominal size so
            // droplets still land somewhere sensible instead of stacking at the origin.
            if (canvas.ActualWidth <= 0) x = rng.NextDouble() * 1200;
            if (canvas.ActualHeight <= 0) y = rng.NextDouble() * 800;

            Canvas.SetLeft(bead, x);
            Canvas.SetTop(bead, y);
            canvas.Children.Add(bead);

            if (!animate || size < 9 || i % 5 != 0) continue;

            // Sliding bead: falls a little, fades, reappears. Long and slow, so it reads as
            // water tension rather than a bouncing animation.
            var slide = new TranslateTransform();
            bead.RenderTransform = new TransformGroup
            {
                Children =
                {
                    new ScaleTransform(1, 1.22, size / 2, 0),   // stretched while falling
                    slide
                }
            };

            double distance = 60 + rng.NextDouble() * 140;
            double seconds = 26 + rng.NextDouble() * 22;

            slide.BeginAnimation(TranslateTransform.YProperty,
                new DoubleAnimation(0, distance, TimeSpan.FromSeconds(seconds))
                {
                    AutoReverse = false,
                    RepeatBehavior = RepeatBehavior.Forever,
                    EasingFunction = new SineEase { EasingMode = EasingMode.EaseIn }
                });
        }
    }
}
