using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;

namespace AudioMix
{
    /// <summary>Writes unexpected errors to %LocalAppData%\AudioMix\crash.txt and shows the first one.</summary>
    internal static class CrashLog
    {
        private static readonly string s_path = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "AudioMix", "crash.txt");

        private static bool s_hasShownError;

        public static void Start(Application app)
        {
            app.DispatcherUnhandledException += (_, e) =>
            {
                e.Handled = true;
                WriteAndShow(e.Exception, "UI");
            };
            AppDomain.CurrentDomain.UnhandledException += (_, e) => WriteAndShow(e.ExceptionObject as Exception, "thread");
            TaskScheduler.UnobservedTaskException += (_, e) =>
            {
                e.SetObserved();
                Write(e.Exception, "task");
            };
        }

        private static void WriteAndShow(Exception error, string origin)
        {
            Write(error, origin);
            if (error == null || s_hasShownError)
            {
                return;
            }
            s_hasShownError = true;
            string firstCalls = string.Join("\n", (error.StackTrace ?? "").Split('\n').Take(8)).Replace("\r", "");
            MessageBox.Show(
                "AudioMix ran into an error. A screenshot of this message helps fix it.\n\n" +
                $"{error.GetType().Name}: {error.Message}\n\n{firstCalls}\n\nFull details: {s_path}",
                Strings.AppName, MessageBoxButton.OK, MessageBoxImage.Error);
        }

        private static void Write(Exception error, string origin)
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(s_path));
                File.AppendAllText(s_path,
                    $"=== {DateTime.Now:yyyy-MM-dd HH:mm:ss} ({origin}, {typeof(CrashLog).Assembly.GetName().Version}, " +
                    $"Windows {Environment.OSVersion.Version})\r\n{error}\r\n\r\n");
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                // The disk is full or the folder is locked: there is nowhere left to report to.
            }
        }
    }
}
