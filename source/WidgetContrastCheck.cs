using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Reflection;
using System.Collections.Generic;

namespace LumaDock;

internal static class WidgetContrastCheck
{
    internal static int Run(string folder)
    {
        Directory.CreateDirectory(folder);
        try
        {
            var app = new Application();
            app.Resources.MergedDictionaries.Add(new ResourceDictionary { Source = new Uri("/FlowBar;component/DockControls.xaml", UriKind.Relative) });
            ErrorLog.Disabled = true;
            Dictation.Fixture = true;
            var model = new DockModel(Path.Combine(folder, "test-profile.json"));
            foreach (bool light in new[] { false, true })
            {
                model.Settings.Style = light ? "White" : "Liquid";
                model.Settings.Transparency = 100;
                model.Settings.Accent = "#94C4FF";
                var dock = new DockWindow(model, smoke: true);
                var states = (Dictionary<string, RadioController.State>)typeof(RadioController)
                    .GetField("states", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(model.Radios)!;
                var tileMethod = typeof(DockWindow).GetMethod("Tile", BindingFlags.Instance | BindingFlags.NonPublic)!;
                var page = new StackPanel();
                foreach (byte brightness in new byte[] { 255, 0, 128, 127 })
                {
                    var row = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(10) };
                    foreach (string id in new[] { "Today", "Quick Toggles" })
                    {
                        var spec = Widgets.Available[id];
                        states["Bluetooth"] = brightness == 127 ? RadioController.State.On : RadioController.State.Off;
                        var face = Widgets.Face(spec, model, false, out var update);
                        update();
                        var tile = (Border)tileMethod.Invoke(dock, [id, face, Widgets.WidthOf(model.Settings, spec), 58d, (Action)(() => { })])!;
                        var button = (Button)tile.Child;
                        var backing = (SolidColorBrush)button.Background;
                        byte bound = (byte)(light ? Math.Floor(255 * backing.Opacity) : Math.Ceiling(255 * (1 - backing.Opacity)));
                        var worst = Color.FromRgb(bound, bound, bound);
                        button.RaiseEvent(new System.Windows.Input.MouseEventArgs(System.Windows.Input.Mouse.PrimaryDevice, 0) { RoutedEvent = UIElement.MouseEnterEvent });
                        if (button.Opacity != 1 || tile.Opacity != 1 || face.Opacity != 1) throw new InvalidOperationException("Widget content faded on hover.");
                        if (id == "Today")
                        {
                            foreach (var label in Labels(face))
                            {
                                if (WidgetContrast.Ratio(((SolidColorBrush)label.Foreground).Color, worst) < 4.5)
                                    throw new InvalidOperationException("Date label below 4.5:1.");
                                if (label.FontSize == 15) label.Text = "13:20";
                            }
                        }
                        else if (brightness == 127)
                        {
                            var active = (Border)((Panel)face).Children[WifiNetworks.HasAdapterCached ? 2 : 1];
                            var fill = ((SolidColorBrush)active.Background).Color;
                            if (WidgetContrast.Ratio(fill, worst) < 3) throw new InvalidOperationException("Active fill below 3:1.");
                            foreach (var label in Labels(active))
                                if (WidgetContrast.Ratio(((SolidColorBrush)label.Foreground).Color, fill) < 3)
                                    throw new InvalidOperationException("Active glyph below 3:1.");
                        }
                        row.Children.Add(tile);
                    }
                    page.Children.Add(new Border { Background = brightness is 127 or 128 ? Visuals.ClearSample() : new SolidColorBrush(Color.FromRgb(brightness, brightness, brightness)), Child = row });
                }
                page.Measure(new Size(1800, 500));
                page.Arrange(new Rect(0, 0, page.DesiredSize.Width, page.DesiredSize.Height));
                page.UpdateLayout();
                var bitmap = new RenderTargetBitmap((int)Math.Ceiling(page.ActualWidth), (int)Math.Ceiling(page.ActualHeight), 96, 96, PixelFormats.Pbgra32);
                bitmap.Render(page);
                var encoder = new PngBitmapEncoder();
                encoder.Frames.Add(BitmapFrame.Create(bitmap));
                using var stream = File.Create(Path.Combine(folder, light ? "light-tiles.png" : "dark-tiles.png"));
                encoder.Save(stream);
                dock.Close();
            }
            File.WriteAllText(Path.Combine(folder, "result.txt"), "Date text >= 4.5:1 and active Bluetooth fill and glyphs >= 3:1 at worst-case compositing bounds. Hover preserves content opacity.\nOK");
            return 0;
        }
        catch (Exception ex)
        {
            File.WriteAllText(Path.Combine(folder, "result.txt"), ex.ToString());
            return 1;
        }
    }

    private static IEnumerable<TextBlock> Labels(FrameworkElement element)
    {
        if (element is TextBlock label && label.Text.Length > 0) yield return label;
        foreach (var child in LogicalTreeHelper.GetChildren(element))
            if (child is FrameworkElement nested)
                foreach (var descendant in Labels(nested)) yield return descendant;
    }
}
