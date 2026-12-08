
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace BLOOM
{
    public partial class MainWindow : Window
    {
        private readonly DispatcherTimer growthTimer = new();
        private readonly DispatcherTimer petalTimer = new();
        private readonly Random random = new();

        private readonly List<Branch> branches = new();

        private int currentBranch;
        private bool petalsStarted;

        private class Branch
        {
            public Point Start;
            public Point End;
            public int Depth;
            public bool IsFlower;
        }

        public MainWindow()
        {
            InitializeComponent();

            Loaded += (_, _) => StartAnimation();

            growthTimer.Interval =
                TimeSpan.FromMilliseconds(40);

            growthTimer.Tick += Animate;

            petalTimer.Interval =
                TimeSpan.FromMilliseconds(100);

            petalTimer.Tick += SpawnFallingPetal;
        }

        // ==========================================
        // CUSTOM WINDOW TITLE BAR
        // ==========================================

        private void TitleBar_MouseLeftButtonDown(
            object sender,
            MouseButtonEventArgs e)
        {
            if (e.ButtonState == MouseButtonState.Pressed)
            {
                if (e.ClickCount == 2)
                {
                    Maximize_Click(sender, new RoutedEventArgs());
                    return;
                }

                DragMove();
            }
        }

        private void Minimize_Click(
            object sender,
            RoutedEventArgs e)
        {
            WindowState = WindowState.Minimized;
        }

        private void Maximize_Click(
            object sender,
            RoutedEventArgs e)
        {
            WindowState = WindowState == WindowState.Maximized
                ? WindowState.Normal
                : WindowState.Maximized;
        }

        private void Close_Click(
            object sender,
            RoutedEventArgs e)
        {
            Close();
        }

        // ==========================================
        // TREE ANIMATION
        // ==========================================

        private void StartAnimation()
        {
            growthTimer.Stop();
            petalTimer.Stop();

            TreeCanvas.Children.Clear();
            branches.Clear();

            currentBranch = 0;
            petalsStarted = false;

            Point root = new(
                TreeCanvas.Width / 2,
                TreeCanvas.Height - 10
            );

            GenerateTree(
                root,
                -Math.PI / 2,
                105,
                9,
                0
            );

            var ordered = branches
                .OrderBy(b => b.Depth)
                .GroupBy(b => b.Depth)
                .SelectMany(group =>
                    group.OrderBy(_ => random.Next()))
                .ToList();

            branches.Clear();
            branches.AddRange(ordered);

            growthTimer.Start();
        }

        private void GenerateTree(
            Point start,
            double angle,
            double length,
            int depth,
            int level)
        {
            if (depth <= 0)
                return;

            Point end = new(
                start.X + Math.Cos(angle) * length,
                start.Y + Math.Sin(angle) * length
            );

            branches.Add(new Branch
            {
                Start = start,
                End = end,
                Depth = level,
                IsFlower = level >= 3
            });

            if (depth == 1)
                return;

            double spread =
                0.42 + random.NextDouble() * 0.18;

            double variation =
                (random.NextDouble() - 0.5) * 0.18;

            double nextLength =
                length * (0.73 + random.NextDouble() * 0.06);

            GenerateTree(
                end,
                angle - spread + variation,
                nextLength,
                depth - 1,
                level + 1
            );

            GenerateTree(
                end,
                angle + spread + variation,
                nextLength,
                depth - 1,
                level + 1
            );
        }

        private void Animate(object? sender, EventArgs e)
        {
            if (currentBranch >= branches.Count)
            {
                growthTimer.Stop();

                if (!petalsStarted)
                {
                    petalsStarted = true;
                    petalTimer.Start();
                }

                return;
            }

            Branch branch = branches[currentBranch];

            DrawBranch(branch);

            if (branch.IsFlower)
            {
                DispatcherTimer flowerTimer = new()
                {
                    Interval = TimeSpan.FromMilliseconds(190)
                };

                flowerTimer.Tick += (_, _) =>
                {
                    flowerTimer.Stop();
                    DrawFlower(branch.End);
                };

                flowerTimer.Start();
            }

            currentBranch++;
        }

        private void DrawBranch(Branch branch)
        {
            double thickness = Math.Max(
                0.3,
                7.0 * Math.Pow(0.72, branch.Depth)
            );

            byte red = (byte)Math.Clamp(
                75 + branch.Depth * 7, 75, 125);

            byte green = (byte)Math.Clamp(
                43 + branch.Depth * 3, 43, 75);

            byte blue = (byte)Math.Clamp(
                28 + branch.Depth * 2, 28, 50);

            Line line = new()
            {
                X1 = branch.Start.X,
                Y1 = branch.Start.Y,
                X2 = branch.Start.X,
                Y2 = branch.Start.Y,

                Stroke = new SolidColorBrush(
                    Color.FromRgb(red, green, blue)
                ),

                StrokeThickness = thickness,
                StrokeStartLineCap = PenLineCap.Round,
                StrokeEndLineCap = PenLineCap.Round
            };

            TreeCanvas.Children.Add(line);

            var duration =
                TimeSpan.FromMilliseconds(180);

            var easing = new QuadraticEase
            {
                EasingMode = EasingMode.EaseOut
            };

            line.BeginAnimation(
                Line.X2Property,
                new DoubleAnimation(
                    branch.Start.X,
                    branch.End.X,
                    duration)
                {
                    EasingFunction = easing
                });

            line.BeginAnimation(
                Line.Y2Property,
                new DoubleAnimation(
                    branch.Start.Y,
                    branch.End.Y,
                    duration)
                {
                    EasingFunction = easing
                });
        }

        private void DrawFlower(Point position)
        {
            double radius = 1.8;

            Color[] colors =
            {
                Color.FromRgb(255, 150, 185),
                Color.FromRgb(255, 180, 205),
                Color.FromRgb(255, 125, 165),
                Color.FromRgb(255, 195, 215)
            };

            for (int i = 0; i < 5; i++)
            {
                double angle = i * Math.PI * 2 / 5;

                double x =
                    position.X + Math.Cos(angle) * radius;

                double y =
                    position.Y + Math.Sin(angle) * radius;

                Ellipse petal = new()
                {
                    Width = 3,
                    Height = 3,

                    Fill = new SolidColorBrush(
                        colors[random.Next(colors.Length)]
                    ),

                    RenderTransformOrigin =
                        new Point(0.5, 0.5),

                    RenderTransform =
                        new ScaleTransform(0.1, 0.1)
                };

                Canvas.SetLeft(petal, x - 2);
                Canvas.SetTop(petal, y - 2);

                TreeCanvas.Children.Add(petal);

                var bloom = new DoubleAnimation
                {
                    From = 0.1,
                    To = 1,
                    Duration =
                        TimeSpan.FromMilliseconds(350),

                    BeginTime =
                        TimeSpan.FromMilliseconds(
                            random.Next(150)),

                    EasingFunction = new BackEase
                    {
                        Amplitude = 0.3,
                        EasingMode = EasingMode.EaseOut
                    }
                };

                ScaleTransform scale =
                    (ScaleTransform)petal.RenderTransform;

                scale.BeginAnimation(
                    ScaleTransform.ScaleXProperty,
                    bloom);

                scale.BeginAnimation(
                    ScaleTransform.ScaleYProperty,
                    bloom);
            }

            Ellipse center = new()
            {
                Width = 2,
                Height = 2,

                Fill = new SolidColorBrush(
                    Color.FromRgb(255, 235, 170)
                )
            };

            Canvas.SetLeft(center, position.X - 1);
            Canvas.SetTop(center, position.Y - 1);

            TreeCanvas.Children.Add(center);
        }

        private void SpawnFallingPetal(
            object? sender,
            EventArgs e)
        {
            var flowers = branches
                .Where(b => b.IsFlower)
                .ToList();

            if (flowers.Count == 0)
                return;

            Branch flower =
                flowers[random.Next(flowers.Count)];

            double startX = flower.End.X +
                (random.NextDouble() - 0.5) * 12;

            double startY = flower.End.Y;

            double size = 2 + random.NextDouble() * 2;

            Ellipse petal = new()
            {
                Width = size,
                Height = size * 1.4,

                Fill = new SolidColorBrush(
                    Color.FromRgb(
                        (byte)random.Next(235, 256),
                        (byte)random.Next(130, 190),
                        (byte)random.Next(165, 220)
                    )
                ),

                Opacity = 0.9,

                RenderTransform = new TranslateTransform()
            };

            Canvas.SetLeft(petal, startX);
            Canvas.SetTop(petal, startY);

            TreeCanvas.Children.Add(petal);

            TranslateTransform movement =
                (TranslateTransform)petal.RenderTransform;

            double fallDistance =
                100 + random.NextDouble() * 150;

            double horizontalMovement =
                (random.NextDouble() - 0.5) * 100;

            var duration = TimeSpan.FromSeconds(
                3 + random.NextDouble() * 3
            );

            movement.BeginAnimation(
                TranslateTransform.YProperty,
                new DoubleAnimation(
                    0, fallDistance, duration));

            movement.BeginAnimation(
                TranslateTransform.XProperty,
                new DoubleAnimation(
                    0, horizontalMovement, duration));

            var fade = new DoubleAnimation(
                0.9, 0, duration);

            fade.Completed += (_, _) =>
            {
                TreeCanvas.Children.Remove(petal);
            };

            petal.BeginAnimation(
                UIElement.OpacityProperty,
                fade);
        }
    }
}
