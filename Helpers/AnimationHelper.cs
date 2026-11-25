using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace YoutubeVideoGrabber.Helpers
{
    public static class AnimationHelper
    {
        public static void StartSpinner(FrameworkElement icon, bool clockwise = true, double durationSeconds = 2.0)
        {
            var rotateTransform = new RotateTransform();
            icon.RenderTransform = rotateTransform;

            var animation = new DoubleAnimation
            {
                From = 0,
                To = clockwise ? 360 : -360,
                Duration = TimeSpan.FromSeconds(durationSeconds),
                RepeatBehavior = RepeatBehavior.Forever
            };

            rotateTransform.BeginAnimation(RotateTransform.AngleProperty, animation);
        }

        public static void StopSpinner(FrameworkElement icon)
        {
            if (icon.RenderTransform is RotateTransform rotateTransform)
            {
                rotateTransform.BeginAnimation(RotateTransform.AngleProperty, null);
            }
            icon.RenderTransform = Transform.Identity;
        }

        public static void UpdateCircularProgress(ProgressBar pBar, TextBlock pText, double percentage)
        {
            pBar.Value = percentage;
            pText.Text = $"{percentage:F0}%";

            if (pBar.Template.FindName("ProgressPath", pBar) is System.Windows.Shapes.Path path)
            {
                if (percentage <= 0)
                {
                    path.Data = Geometry.Empty;
                    return;
                }

                double radius = 34;
                double centerX = 50;
                double centerY = 50;

                if (percentage >= 100)
                {
                    path.Data = new EllipseGeometry(new Point(centerX, centerY), radius, radius);
                    return;
                }

                double angle = (percentage / 100.0) * 360.0;
                double angleRad = angle * Math.PI / 180.0;
                double x = centerX + radius * Math.Sin(angleRad);
                double y = centerY - radius * Math.Cos(angleRad);

                PathFigure figure = new PathFigure
                {
                    StartPoint = new Point(centerX, centerY - radius),
                    Segments = new PathSegmentCollection
                    {
                        new ArcSegment
                        {
                            Point = new Point(x, y),
                            Size = new Size(radius, radius),
                            IsLargeArc = percentage > 50,
                            SweepDirection = SweepDirection.Clockwise,
                            IsStroked = true
                        }
                    },
                    IsClosed = false
                };

                PathGeometry geometry = new PathGeometry();
                geometry.Figures.Add(figure);
                path.Data = geometry;
            }
        }

        public static void FadeTo(UIElement element, double targetOpacity, double durationMs = 80)
        {
            var anim = new DoubleAnimation
            {
                To = targetOpacity,
                Duration = TimeSpan.FromMilliseconds(durationMs),
                EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut },
                FillBehavior = FillBehavior.HoldEnd
            };
            element.BeginAnimation(UIElement.OpacityProperty, anim);
        }

        public static void Crossfade(UIElement elementA, UIElement elementB, double targetOpacityA, double targetOpacityB)
        {
            FadeTo(elementA, targetOpacityA);
            FadeTo(elementB, targetOpacityB);
        }

        public static void AnimateBackground(SolidColorBrush brush, Color targetColor, double durationSeconds = 0.4)
        {
            ColorAnimation colorAnimation = new ColorAnimation
            {
                To = targetColor,
                Duration = TimeSpan.FromSeconds(durationSeconds),
                FillBehavior = FillBehavior.HoldEnd,
                EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseInOut }
            };

            brush.BeginAnimation(SolidColorBrush.ColorProperty, colorAnimation);
        }

        public static void AnimateLogoClick(ScaleTransform scale, RotateTransform rotate, bool isPressed)
        {
            if (isPressed)
            {
                Random rnd = new Random();
                double randomAngle = rnd.Next(-10, 11);
                var durationDown = TimeSpan.FromMilliseconds(50);

                scale.BeginAnimation(ScaleTransform.ScaleXProperty, new DoubleAnimation(0.8, durationDown));
                scale.BeginAnimation(ScaleTransform.ScaleYProperty, new DoubleAnimation(0.7, durationDown));
                rotate.BeginAnimation(RotateTransform.AngleProperty, new DoubleAnimation(randomAngle, durationDown));
            }
            else
            {
                var durationUp = TimeSpan.FromMilliseconds(200);
                var easeBack = new BackEase { EasingMode = EasingMode.EaseOut, Amplitude = 0.3 };

                scale.BeginAnimation(ScaleTransform.ScaleXProperty, new DoubleAnimation(1.0, durationUp) { EasingFunction = easeBack });
                scale.BeginAnimation(ScaleTransform.ScaleYProperty, new DoubleAnimation(1.0, durationUp) { EasingFunction = easeBack });
                rotate.BeginAnimation(RotateTransform.AngleProperty, new DoubleAnimation(0, durationUp) { EasingFunction = easeBack });
            }
        }

        public static void ResetOpacity(UIElement element, double opacity)
        {
            element.BeginAnimation(UIElement.OpacityProperty, null);
            element.Opacity = opacity;
        }
    }
}