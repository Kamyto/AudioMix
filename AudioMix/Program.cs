using System;
using System.Runtime.CompilerServices;
using System.Threading;

namespace AudioMix
{
    internal static class Program
    {
        // The name used by every earlier version too, so that two versions never run side by side.
        private const string InstanceName = @"Local\AudioMix-0e510f7b-aed2-40b0-ad72-d2d3fdc89a02";

        [STAThread]
        private static void Main()
        {
            using (new Mutex(true, InstanceName, out bool isFirstInstance))
            {
                if (isFirstInstance)
                {
                    RunApp();
                }
            }
        }

        // Kept apart so that a second instance leaves without loading WPF.
        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void RunApp() => new App().Run();
    }
}
