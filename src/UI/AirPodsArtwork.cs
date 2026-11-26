using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using BudBuddy.Models;

namespace BudBuddy.UI
{
    public static class AirPodsArtwork
    {
        public static Color GetBatteryColor(int? percent, bool isCharging)
        {
            if (!percent.HasValue) return Color.FromArgb(90, 180, 190, 205);
            if (isCharging) return Color.FromRgb(48, 209, 88);
            if (percent.Value <= 20) return Color.FromRgb(255, 69, 58);
            if (percent.Value <= 40) return Color.FromRgb(255, 159, 10);
            return Color.FromRgb(48, 209, 88);
        }

        public static UIElement BuildPodVisual(bool isLeft, bool active, AirPodsModelKind kind)
        {
            var canvas = new Canvas();
            canvas.Width = 54;
            canvas.Height = 64;
            canvas.Opacity = active ? 1.0 : 0.38;

            var bodyBrush = new LinearGradientBrush(
                Color.FromRgb(252, 253, 255),
                Color.FromRgb(218, 224, 234),
                new Point(0, 0),
                new Point(1, 1));
            var tipBrush = new SolidColorBrush(Color.FromRgb(236, 240, 247));
            var grillBrush = new SolidColorBrush(Color.FromRgb(38, 42, 50));
            var strokeBrush = new SolidColorBrush(Color.FromArgb(90, 255, 255, 255));

            bool isPro = (kind == AirPodsModelKind.AirPodsPro || kind == AirPodsModelKind.AirPodsPro2 || kind == AirPodsModelKind.Unknown);

            if (isLeft)
            {
                var stem = new Rectangle();
                stem.Width = 8;
                stem.Height = isPro ? 24 : 30;
                stem.RadiusX = 4;
                stem.RadiusY = 4;
                stem.Fill = bodyBrush;
                Canvas.SetLeft(stem, 20);
                Canvas.SetTop(stem, isPro ? 28 : 24);
                stem.RenderTransform = new RotateTransform(6, 4, 0);
                canvas.Children.Add(stem);

                var head = new Ellipse();
                head.Width = isPro ? 22 : 18;
                head.Height = isPro ? 20 : 19;
                head.Fill = bodyBrush;
                head.Stroke = strokeBrush;
                head.StrokeThickness = 0.8;
                Canvas.SetLeft(head, isPro ? 16 : 18);
                Canvas.SetTop(head, 12);
                canvas.Children.Add(head);

                if (isPro)
                {
                    var tip = new Ellipse();
                    tip.Width = 10;
                    tip.Height = 14;
                    tip.Fill = tipBrush;
                    Canvas.SetLeft(tip, 10);
                    Canvas.SetTop(tip, 15);
                    canvas.Children.Add(tip);
                }

                var vent = new Rectangle();
                vent.Width = 4.5;
                vent.Height = 7;
                vent.RadiusX = 2.2;
                vent.RadiusY = 2.2;
                vent.Fill = grillBrush;
                Canvas.SetLeft(vent, 28);
                Canvas.SetTop(vent, 17);
                canvas.Children.Add(vent);
            }
            else
            {
                var stem = new Rectangle();
                stem.Width = 8;
                stem.Height = isPro ? 24 : 30;
                stem.RadiusX = 4;
                stem.RadiusY = 4;
                stem.Fill = bodyBrush;
                Canvas.SetLeft(stem, 26);
                Canvas.SetTop(stem, isPro ? 28 : 24);
                stem.RenderTransform = new RotateTransform(-6, 4, 0);
                canvas.Children.Add(stem);

                var head = new Ellipse();
                head.Width = isPro ? 22 : 18;
                head.Height = isPro ? 20 : 19;
                head.Fill = bodyBrush;
                head.Stroke = strokeBrush;
                head.StrokeThickness = 0.8;
                Canvas.SetLeft(head, isPro ? 16 : 18);
                Canvas.SetTop(head, 12);
                canvas.Children.Add(head);

                if (isPro)
                {
                    var tip = new Ellipse();
                    tip.Width = 10;
                    tip.Height = 14;
                    tip.Fill = tipBrush;
                    Canvas.SetLeft(tip, 34);
                    Canvas.SetTop(tip, 15);
                    canvas.Children.Add(tip);
                }

                var vent = new Rectangle();
                vent.Width = 4.5;
                vent.Height = 7;
                vent.RadiusX = 2.2;
                vent.RadiusY = 2.2;
                vent.Fill = grillBrush;
                Canvas.SetLeft(vent, 21.5);
                Canvas.SetTop(vent, 17);
                canvas.Children.Add(vent);
            }

            return canvas;
        }

        public static UIElement BuildCaseVisual(bool active, bool lidOpen, bool charging, int? batteryPct)
        {
            var canvas = new Canvas();
            canvas.Width = 64;
            canvas.Height = 64;
            canvas.Opacity = active ? 1.0 : 0.45;

            var caseBrush = new LinearGradientBrush(
                Color.FromRgb(250, 251, 255),
                Color.FromRgb(214, 220, 232),
                new Point(0, 0),
                new Point(1, 1));
            var borderBrush = new SolidColorBrush(Color.FromArgb(110, 255, 255, 255));

            var body = new Border();
            body.Width = 46;
            body.Height = 36;
            body.CornerRadius = new CornerRadius(12);
            body.Background = caseBrush;
            body.BorderBrush = borderBrush;
            body.BorderThickness = new Thickness(1);
            Canvas.SetLeft(body, 9);
            Canvas.SetTop(body, lidOpen ? 18 : 16);
            canvas.Children.Add(body);

            var seam = new Rectangle();
            seam.Width = 44;
            seam.Height = lidOpen ? 3.0 : 1.3;
            seam.Fill = new SolidColorBrush(lidOpen ? Color.FromRgb(95, 102, 118) : Color.FromArgb(70, 95, 102, 118));
            Canvas.SetLeft(seam, 10);
            Canvas.SetTop(seam, lidOpen ? 27 : 28);
            canvas.Children.Add(seam);

            Color ledColor = Color.FromRgb(142, 142, 147);
            if (charging) ledColor = Color.FromRgb(255, 159, 10);
            else if (active && batteryPct.HasValue)
                ledColor = batteryPct.Value >= 50 ? Color.FromRgb(48, 209, 88) : Color.FromRgb(255, 159, 10);

            var led = new Ellipse();
            led.Width = 5;
            led.Height = 5;
            led.Fill = new SolidColorBrush(ledColor);
            Canvas.SetLeft(led, 29.5);
            Canvas.SetTop(led, lidOpen ? 37 : 36);
            canvas.Children.Add(led);

            return canvas;
        }

        public static UIElement BuildBatteryRing(int? percent, bool isCharging, double size)
        {
            var grid = new Grid();
            grid.Width = size;
            grid.Height = size;

            double stroke = 4.0;
            double radius = (size - stroke) / 2.0;
            double cx = size / 2.0;
            double cy = size / 2.0;

            var track = new Ellipse();
            track.Width = size;
            track.Height = size;
            track.Stroke = new SolidColorBrush(Color.FromArgb(40, 255, 255, 255));
            track.StrokeThickness = stroke;
            grid.Children.Add(track);

            if (percent.HasValue && percent.Value > 0)
            {
                Color c = GetBatteryColor(percent, isCharging);
                double frac = Math.Max(0.02, Math.Min(1.0, percent.Value / 100.0));
                if (frac >= 0.995)
                {
                    var full = new Ellipse();
                    full.Width = size;
                    full.Height = size;
                    full.Stroke = new SolidColorBrush(c);
                    full.StrokeThickness = stroke;
                    grid.Children.Add(full);
                }
                else
                {
                    double angle = -Math.PI / 2.0 + frac * 2.0 * Math.PI;
                    var start = new Point(cx, cy - radius);
                    var end = new Point(cx + radius * Math.Cos(angle), cy + radius * Math.Sin(angle));

                    var fig = new PathFigure();
                    fig.StartPoint = start;
                    fig.IsClosed = false;
                    fig.Segments.Add(new ArcSegment(end, new Size(radius, radius), 0, frac > 0.5, SweepDirection.Clockwise, true));

                    var geom = new PathGeometry();
                    geom.Figures.Add(fig);

                    var arc = new Path();
                    arc.Data = geom;
                    arc.Stroke = new SolidColorBrush(c);
                    arc.StrokeThickness = stroke;
                    arc.StrokeStartLineCap = PenLineCap.Round;
                    arc.StrokeEndLineCap = PenLineCap.Round;
                    grid.Children.Add(arc);
                }
            }

            return grid;
        }
    }
}
