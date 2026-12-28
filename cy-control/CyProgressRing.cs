using System.Diagnostics;
using System.Windows;
using System.Windows.Media;

namespace cysirt.kraken.ui
{
    /// <summary>
    /// Activity indicator like the progress ring of Windows: an arc that grows and shrinks while it turns, animated only while visible.
    /// </summary>
    internal sealed class CyProgressRing : FrameworkElement
    {
        public static readonly DependencyProperty ForegroundProperty = DependencyProperty.Register(
            nameof(Foreground), typeof(Brush), typeof(CyProgressRing), new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));

        // Seconds of growing and shrinking once, of one turn
        private const double CycleSeconds = 1.5;
        private const double TurnSeconds = 2;

        // Degrees
        private const double MinimumSweep = 12;
        private const double MaximumSweep = 270;

        private readonly Stopwatch _stopwatch = new();
        private bool _animating;
        private double _seconds;

        public CyProgressRing()
        {
            IsVisibleChanged += (_, _) => UpdateAnimation();
            Loaded += (_, _) => UpdateAnimation();
            Unloaded += (_, _) => UpdateAnimation();
        }

        public Brush? Foreground
        {
            get => (Brush?)GetValue(ForegroundProperty);
            set => SetValue(ForegroundProperty, value);
        }

        protected override void OnRender(DrawingContext drawingContext)
        {
            var size = Math.Min(ActualWidth, ActualHeight);

            if (size <= 0 || Foreground is not { } brush)
            {
                return;
            }

            // 3 of 24, like the stroke of the ring of Windows
            var thickness = size / 8;
            var radius = (size - thickness) / 2;
            var center = new Point(ActualWidth / 2, ActualHeight / 2);
            var (start, sweep) = GetArc(_seconds);

            var geometry = new StreamGeometry();

            using (var context = geometry.Open())
            {
                context.BeginFigure(GetPoint(center, radius, start), false, false);
                context.ArcTo(GetPoint(center, radius, start + sweep), new Size(radius, radius), 0, sweep > 180, SweepDirection.Clockwise, true, false);
            }

            geometry.Freeze();

            drawingContext.DrawGeometry(null, new Pen(brush, thickness) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round }, geometry);
        }

        /// <summary>
        /// Start and sweep in degrees: the head runs ahead in the first half of a cycle, the tail catches up in the second.
        /// </summary>
        private static (double Start, double Sweep) GetArc(double seconds)
        {
            const double grow = MaximumSweep - MinimumSweep;

            var cycles = seconds / CycleSeconds;
            var cycle = Math.Floor(cycles);
            var progress = cycles - cycle;
            var start = cycle * grow + 360 * seconds / TurnSeconds;

            if (progress < 0.5)
            {
                return (start, MinimumSweep + grow * Ease(progress * 2));
            }

            var caughtUp = grow * Ease((progress - 0.5) * 2);

            return (start + caughtUp, MaximumSweep - caughtUp);
        }

        // Cubic, slow at both ends
        private static double Ease(double t) => t < 0.5 ? 4 * t * t * t : 1 - Math.Pow(2 - 2 * t, 3) / 2;

        // 0 degrees at the top, clockwise
        private static Point GetPoint(Point center, double radius, double degrees)
        {
            var radians = (degrees - 90) * Math.PI / 180;

            return new Point(center.X + radius * Math.Cos(radians), center.Y + radius * Math.Sin(radians));
        }

        private void UpdateAnimation()
        {
            var animate = IsVisible && IsLoaded;

            if (animate == _animating)
            {
                return;
            }

            _animating = animate;

            if (animate)
            {
                _stopwatch.Restart();
                CompositionTarget.Rendering += OnRendering;
            }
            else
            {
                CompositionTarget.Rendering -= OnRendering;
                _stopwatch.Stop();
            }
        }

        private void OnRendering(object? sender, EventArgs e)
        {
            _seconds = _stopwatch.Elapsed.TotalSeconds;
            InvalidateVisual();
        }
    }
}
