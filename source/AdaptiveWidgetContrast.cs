using System;
using System.Windows.Media;

namespace LumaDock;

internal static class WidgetContrast
{
    // Bound the composite even when bright or dark details cover only part of a tile.
    internal static Brush Backing(bool light) => new SolidColorBrush(light ? Colors.White : Colors.Black)
        { Opacity = light ? .90 : .80 };

    internal static Brush Ink(Brush brush, bool light)
    {
        if (brush is not SolidColorBrush solid) return brush;
        byte boundary = light ? (byte)229 : (byte)51;
        byte endpoint = light ? (byte)0 : (byte)255;
        var background = Color.FromRgb(boundary, boundary, boundary);
        var input = solid.Color;
        for (int percent = 0; percent <= 100; percent++)
        {
            byte Mix(byte channel) => (byte)Math.Round(channel + (endpoint - channel) * percent / 100d);
            var color = Color.FromRgb(Mix(input.R), Mix(input.G), Mix(input.B));
            if (Ratio(color, background) >= 4.5)
                return percent == 0 && input.A == 255 && solid.Opacity == 1 ? brush : new SolidColorBrush(color);
        }
        return light ? Brushes.Black : Brushes.White;
    }

    internal static Brush OnFill(Brush fill) => fill is SolidColorBrush solid &&
        Ratio(Colors.Black, solid.Color) >= Ratio(Colors.White, solid.Color) ? Brushes.Black : Brushes.White;

    internal static double Ratio(Color first, Color second)
    {
        static double Linear(byte channel)
        {
            double value = channel / 255d;
            return value <= .04045 ? value / 12.92 : Math.Pow((value + .055) / 1.055, 2.4);
        }
        static double Luminance(Color color) => .2126 * Linear(color.R) + .7152 * Linear(color.G) + .0722 * Linear(color.B);
        double a = Luminance(first), b = Luminance(second);
        return (Math.Max(a, b) + .05) / (Math.Min(a, b) + .05);
    }
}
