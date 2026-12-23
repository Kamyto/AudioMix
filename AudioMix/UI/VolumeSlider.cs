using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media.Animation;

namespace AudioMix.UI
{
    /// <summary>A slider that also shows how loud the sound is. A click takes the thumb straight there.</summary>
    internal sealed class VolumeSlider : Slider
    {
        private const double WheelStep = 2;

        public static readonly DependencyProperty PeakLeftProperty = RegisterPeak(nameof(PeakLeft));
        public static readonly DependencyProperty PeakRightProperty = RegisterPeak(nameof(PeakRight));

        // The dot inside the thumb grows under the pointer and shrinks while it is dragged.
        private static readonly AnimationTimeline s_dotAtRest = Motion.To(12, Motion.Quick, Motion.Decelerate);
        private static readonly AnimationTimeline s_dotUnderPointer = Motion.To(14, Motion.Quick, Motion.Decelerate);
        private static readonly AnimationTimeline s_dotDragged = Motion.To(10, Motion.Quick, Motion.Decelerate);

        private Thumb _thumb;
        private FrameworkElement _leftBar;
        private FrameworkElement _rightBar;
        private Point _lastPointer;

        /// <summary>From 0 to 1.</summary>
        public float PeakLeft
        {
            get => (float)GetValue(PeakLeftProperty);
            set => SetValue(PeakLeftProperty, value);
        }

        public float PeakRight
        {
            get => (float)GetValue(PeakRightProperty);
            set => SetValue(PeakRightProperty, value);
        }

        public override void OnApplyTemplate()
        {
            base.OnApplyTemplate();
            _thumb = (Thumb)GetTemplateChild("SliderThumb");
            _leftBar = (FrameworkElement)GetTemplateChild("LeftBar");
            _rightBar = (FrameworkElement)GetTemplateChild("RightBar");
        }

        protected override Size ArrangeOverride(Size size)
        {
            Size result = base.ArrangeOverride(size);
            UpdateBars();
            return result;
        }

        // The events are taken before the thumb and the track can handle them in their own way.
        protected override void OnPreviewMouseDown(MouseButtonEventArgs e)
        {
            if (e.LeftButton == MouseButtonState.Pressed)
            {
                _lastPointer = e.GetPosition(this);
                if (!_thumb.IsMouseOver)
                {
                    MoveTo(_lastPointer);
                }
                CaptureMouse();
                e.Handled = true;
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            Point pointer = e.GetPosition(this);
            if (IsMouseCaptured && pointer != _lastPointer)
            {
                _lastPointer = pointer;
                MoveTo(pointer);
            }
        }

        protected override void OnMouseUp(MouseButtonEventArgs e)
        {
            if (IsMouseCaptured)
            {
                ReleaseMouseCapture();
                e.Handled = true;
            }
        }

        protected override void OnMouseWheel(MouseWheelEventArgs e)
        {
            Value += Math.Sign(e.Delta) * WheelStep;
            e.Handled = true;
        }

        protected override void OnPreviewTouchDown(TouchEventArgs e)
        {
            MoveTo(e.GetTouchPoint(this).Position);
            CaptureTouch(e.TouchDevice);
            e.Handled = true;
        }

        protected override void OnTouchMove(TouchEventArgs e)
        {
            if (AreAnyTouchesCaptured)
            {
                MoveTo(e.GetTouchPoint(this).Position);
                e.Handled = true;
            }
        }

        protected override void OnTouchUp(TouchEventArgs e)
        {
            ReleaseTouchCapture(e.TouchDevice);
            e.Handled = true;
        }

        protected override void OnMouseEnter(MouseEventArgs e)
        {
            base.OnMouseEnter(e);
            UpdateDot();
        }

        protected override void OnMouseLeave(MouseEventArgs e)
        {
            base.OnMouseLeave(e);
            UpdateDot();
        }

        protected override void OnIsMouseCapturedChanged(DependencyPropertyChangedEventArgs e)
        {
            base.OnIsMouseCapturedChanged(e);
            UpdateDot();
        }

        // Slider keeps the value between Minimum and Maximum.
        private void MoveTo(Point pointer) => Value = Minimum + (Maximum - Minimum) * pointer.X / ActualWidth;

        private void UpdateDot()
        {
            if (_thumb?.Template?.FindName("Dot", _thumb) is FrameworkElement dot)
            {
                AnimationTimeline animation = IsMouseCaptured ? s_dotDragged : IsMouseOver ? s_dotUnderPointer : s_dotAtRest;
                dot.BeginAnimation(WidthProperty, animation);
                dot.BeginAnimation(HeightProperty, animation);
            }
        }

        private void UpdateBars()
        {
            if (_thumb != null)
            {
                double filledWidth = Math.Max(0, ActualWidth - _thumb.ActualWidth) * Value / Maximum;
                _leftBar.Width = filledWidth * PeakLeft;
                _rightBar.Width = filledWidth * PeakRight;
            }
        }

        private static DependencyProperty RegisterPeak(string name) => DependencyProperty.Register(
            name, typeof(float), typeof(VolumeSlider),
            new PropertyMetadata(0f, (slider, _) => ((VolumeSlider)slider).UpdateBars()));
    }
}
