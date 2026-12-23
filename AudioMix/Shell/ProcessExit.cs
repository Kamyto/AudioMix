using System;
using System.Threading;
using Microsoft.Win32.SafeHandles;

namespace AudioMix.Shell
{
    /// <summary>Tells when a process ends: Windows keeps its audio sessions alive for a while longer.</summary>
    internal sealed class ProcessExit : IDisposable
    {
        private readonly ProcessHandle _process;
        private readonly ManualResetEvent _signal;
        private readonly RegisteredWaitHandle _wait;

        private ProcessExit(ProcessHandle process, Action onExit)
        {
            _process = process;
            _signal = new ManualResetEvent(false);
            _signal.SafeWaitHandle = new SafeWaitHandle(process.DangerousGetHandle(), ownsHandle: false);
            _wait = ThreadPool.RegisterWaitForSingleObject(
                _signal, (_, __) => onExit(), null, Timeout.Infinite, executeOnlyOnce: true);
        }

        /// <summary>Calls the action on a background thread. Returns null if the process cannot be watched.</summary>
        public static IDisposable Watch(int processId, Action onExit)
        {
            ProcessHandle process = processId == AppIdentity.SystemSoundsProcess ? null : ProcessHandle.Open(processId);
            return process == null || process.IsInvalid ? null : new ProcessExit(process, onExit);
        }

        public void Dispose()
        {
            _wait.Unregister(null);
            _signal.Dispose();
            _process.Dispose();
        }
    }
}
