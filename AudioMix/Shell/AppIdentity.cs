using System;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;

namespace AudioMix.Shell
{
    /// <summary>Which app a process belongs to.</summary>
    internal sealed class AppIdentity
    {
        public const int SystemSoundsProcess = 0;

        // An app of the Windows shell that has no icon under its own name.
        private const string NamelessShellApp = "MicrosoftWindows.Client.CBS_cw5n1h2txyewy!CortanaUI";
        private const string ShellApp = "MicrosoftWindows.Client.CBS_cw5n1h2txyewy!PackageMetadata";

        private AppIdentity()
        {
        }

        /// <summary>The same for every process of an app: the path of the exe, or the folder of the package.</summary>
        public string Id { get; private set; }

        /// <summary>The order of the rows follows it.</summary>
        public string ExeName { get; private set; }

        public string DisplayName { get; private set; }

        /// <summary>An exe, or the id of an app in the Start menu.</summary>
        public string IconPath { get; private set; }

        /// <summary>Installed as a package, like the apps of the Microsoft Store.</summary>
        public bool IsPackaged { get; private set; }

        public bool IsSystemSounds { get; private set; }

        /// <summary>Throws when the process has already ended.</summary>
        public static AppIdentity Of(int processId)
        {
            if (processId == SystemSoundsProcess)
            {
                // The asterisk puts it before every app.
                return new AppIdentity { Id = "*", ExeName = "*", DisplayName = Strings.SystemSounds, IsSystemSounds = true };
            }
            using (ProcessHandle process = ProcessHandle.Open(processId))
            {
                if (process.IsInvalid)
                {
                    return OfProtectedProcess(processId);
                }
                if (process.HasExited)
                {
                    throw new InvalidOperationException("The process has ended.");
                }
                string package = process.GetPackageName();
                return package != null ? OfPackage(process, package) : OfExe(processId, process.GetExePath());
            }
        }

        private static AppIdentity OfPackage(ProcessHandle process, string package)
        {
            string appId = process.GetAppId();
            IShellItem2 app = ShellItem.FindApp(appId);
            if (app == null)
            {
                // A helper process: the package names its main app.
                appId = ProcessHandle.GetFirstAppId(package) ?? appId;
                app = ShellItem.FindApp(appId);
            }
            string folder = ShellItem.Read(app, ShellItem.PackageInstallPath);
            string name = ShellItem.Read(app, ShellItem.DisplayName);
            return new AppIdentity
            {
                Id = folder ?? package,
                ExeName = folder ?? package,
                DisplayName = string.IsNullOrWhiteSpace(name) ? appId : name,
                IconPath = appId == NamelessShellApp ? ShellApp : appId,
                IsPackaged = true
            };
        }

        private static AppIdentity OfExe(int processId, string path)
        {
            string appId = ShellItem.FindAppId(processId);
            string name = ShellItem.Read(ShellItem.FindApp(appId), ShellItem.DisplayName);
            bool isInStoreFolder = path != null && path.IndexOf(@"\WindowsApps\", StringComparison.OrdinalIgnoreCase) >= 0;
            return new AppIdentity
            {
                Id = path,
                ExeName = Path.GetFileNameWithoutExtension(path),
                DisplayName = string.IsNullOrWhiteSpace(name) ? GetWindowTitle(processId) : name,
                // Exes in the Store's folder cannot be read, but their Start menu entry has the icon.
                IconPath = isInStoreFolder && appId != null ? appId : path
            };
        }

        /// <summary>Windows does not let other apps look into some processes, such as the games with an anti-cheat.</summary>
        private static AppIdentity OfProtectedProcess(int processId)
        {
            using (Process process = Process.GetProcessById(processId))
            {
                return OfExe(processId, process.ProcessName + ".exe");
            }
        }

        private static string GetWindowTitle(int processId)
        {
            try
            {
                using (Process process = Process.GetProcessById(processId))
                {
                    return process.MainWindowTitle;
                }
            }
            catch (Exception e) when (e is ArgumentException || e is InvalidOperationException || e is Win32Exception)
            {
                return null;
            }
        }
    }
}
