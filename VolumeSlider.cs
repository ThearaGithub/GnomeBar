using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace GnomeBar
{
    internal sealed class VolumeSlider : Grid
    {
        private const double KnobSize = 12.0;

        private readonly Border _track;
        private readonly Border _fill;
        private readonly Border _knob;
        private double _value;
        private bool _dragging;

        public event EventHandler ValueChanged;

        public VolumeSlider()
        {
            Height = 24;
            Background = Brushes.Transparent;
            SnapsToDevicePixels = true;

            _track = new Border();
            _track.Height = 4;
            _track.CornerRadius = new CornerRadius(2);
            _track.Background = Theme.DividerBrush;
            _track.VerticalAlignment = VerticalAlignment.Center;
            Children.Add(_track);

            _fill = new Border();
            _fill.Height = 4;
            _fill.CornerRadius = new CornerRadius(2);
            _fill.Background = Theme.TextBrush;
            _fill.HorizontalAlignment = HorizontalAlignment.Left;
            _fill.VerticalAlignment = VerticalAlignment.Center;
            Children.Add(_fill);

            _knob = new Border();
            _knob.Width = KnobSize;
            _knob.Height = KnobSize;
            _knob.CornerRadius = new CornerRadius(KnobSize / 2);
            _knob.Background = Theme.TextBrush;
            _knob.HorizontalAlignment = HorizontalAlignment.Left;
            _knob.VerticalAlignment = VerticalAlignment.Center;
            Children.Add(_knob);

            SizeChanged += delegate { UpdateVisual(); };
            MouseLeftButtonDown += OnMouseDown;
            MouseMove += OnMouseMove;
            MouseLeftButtonUp += OnMouseUp;
        }

        public double Value
        {
            get { return _value; }
            set
            {
                double clamped = Math.Max(0.0, Math.Min(1.0, value));
                if (Math.Abs(clamped - _value) < 0.0001)
                {
                    return;
                }

                _value = clamped;
                UpdateVisual();

                if (ValueChanged != null)
                {
                    ValueChanged(this, EventArgs.Empty);
                }
            }
        }

        public void SetValueSilent(double value)
        {
            _value = Math.Max(0.0, Math.Min(1.0, value));
            UpdateVisual();
        }

        private void UpdateVisual()
        {
            double width = ActualWidth;
            if (width <= 0)
            {
                return;
            }

            double usable = Math.Max(1.0, width - KnobSize);
            double x = usable * _value;

            _fill.Width = KnobSize / 2 + x;
            _knob.Margin = new Thickness(x, 0, 0, 0);
        }

        private void OnMouseDown(object sender, MouseButtonEventArgs e)
        {
            _dragging = true;
            CaptureMouse();
            SetFromPosition(e.GetPosition(this).X);
            e.Handled = true;
        }

        private void OnMouseMove(object sender, MouseEventArgs e)
        {
            if (_dragging)
            {
                SetFromPosition(e.GetPosition(this).X);
            }
        }

        private void OnMouseUp(object sender, MouseButtonEventArgs e)
        {
            if (_dragging)
            {
                _dragging = false;
                ReleaseMouseCapture();
                e.Handled = true;
            }
        }

        private void SetFromPosition(double x)
        {
            double usable = Math.Max(1.0, ActualWidth - KnobSize);
            Value = (x - KnobSize / 2) / usable;
        }
    }
}
