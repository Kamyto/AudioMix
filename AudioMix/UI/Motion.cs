using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows;
using System.Windows.Media.Animation;
using AudioMix.Shell;

namespace AudioMix.UI
{
    /// <summary>The animations, with the durations and the curves of Windows 11.</summary>
    internal static class Motion
    {
        public static readonly TimeSpan Entrance = TimeSpan.FromMilliseconds(250);
        public static readonly TimeSpan Exit = TimeSpan.FromMilliseconds(167);
        public static readonly TimeSpan Quick = TimeSpan.FromMilliseconds(83);

        public static readonly KeySpline Decelerate = Frozen(new KeySpline(0, 0, 0, 1));
        public static readonly KeySpline Accelerate = Frozen(new KeySpline(1, 0, 1, 1));

        /// <summary>The user can turn the animations off in the settings of Windows.</summary>
        public static bool IsEnabled => SystemParameters.ClientAreaAnimation;

        public static AnimationTimeline To(double value, TimeSpan duration, KeySpline curve)
        {
            var animation = new DoubleAnimationUsingKeyFrames();
            animation.KeyFrames.Add(new SplineDoubleKeyFrame(value, KeyTime.FromTimeSpan(duration), curve));
            animation.Freeze();
            return animation;
        }

        /// <summary>
        /// Moves some windows together. It has a thread of its own, in step with the screen: the WPF thread
        /// is busy drawing the content just when a window appears.
        /// </summary>
        /// <param name="from">The distance from where the windows are now.</param>
        /// <param name="started">Called at once, when the windows are in the first position.</param>
        /// <param name="isCancelled">Asked before each frame, on that thread.</param>
        /// <param name="completed">Called on that thread, unless it was cancelled.</param>
        public static void Slide(
            IntPtr[] windows, Vector from, Vector to, bool isEntrance, Action started, Func<bool> isCancelled, Action completed)
        {
            var origins = new NativeRect[windows.Length];
            for (int i = 0; i < windows.Length; i++)
            {
                User32.GetWindowRect(windows[i], out origins[i]);
            }
            double duration = (isEntrance ? Entrance : Exit).TotalMilliseconds;

            void MoveAll(Vector offset)
            {
                for (int i = 0; i < windows.Length; i++)
                {
                    User32.SetWindowPos(windows[i], IntPtr.Zero,
                        (int)Math.Round(origins[i].Left + offset.X), (int)Math.Round(origins[i].Top + offset.Y), 0, 0,
                        User32.PlacementFlags.KeepSize | User32.PlacementFlags.KeepOrder | User32.PlacementFlags.DontActivate);
                }
            }

            MoveAll(from);
            started?.Invoke();
            var thread = new Thread(() =>
            {
                Stopwatch clock = Stopwatch.StartNew();
                double time;
                do
                {
                    if (isCancelled())
                    {
                        return;
                    }
                    time = Math.Min(1, clock.Elapsed.TotalMilliseconds / duration);
                    double progress = isEntrance ? EaseIn(time) : EaseOut(time);
                    MoveAll(from + (to - from) * progress);
                    if (time < 1)
                    {
                        WaitForNextFrame();
                    }
                }
                while (time < 1);
                completed();
            });
            thread.IsBackground = true;
            thread.Priority = ThreadPriority.AboveNormal;
            thread.Start();
        }

        // The same curves as Decelerate and Accelerate, cubic Béziers whose equations have an exact solution.
        private static double EaseIn(double time) => Smooth(Math.Pow(time, 1.0 / 3));

        private static double EaseOut(double time) => Smooth(1 - Math.Pow(1 - time, 1.0 / 3));

        private static double Smooth(double t) => t * t * (3 - 2 * t);

        private static void WaitForNextFrame()
        {
            Stopwatch clock = Stopwatch.StartNew();
            if (DwmFlush() != 0 || clock.Elapsed.TotalMilliseconds < 1)
            {
                Thread.Sleep(1);
            }
        }

        private static KeySpline Frozen(KeySpline curve)
        {
            curve.Freeze();
            return curve;
        }

        [DllImport("dwmapi.dll")]
        private static extern int DwmFlush();
    }
}
