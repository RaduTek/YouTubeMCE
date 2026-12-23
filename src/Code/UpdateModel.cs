using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Reflection;
using Microsoft.MediaCenter.UI;

namespace YouTubeMCE
{
    /// <summary>
    /// Offers new versions, on the home and settings pages. The installer does the rest: it
    /// closes Media Center, installs, and opens the plugin again.
    /// </summary>
    public class UpdateModel : ModelItem
    {
        private const string CheckText = "check for updates";
        private const string AvailableText = "update available";
        private const string LastCheckValue = "LastUpdateCheck";
        private const string InstallerArguments = "/SILENT /SUPPRESSMSGBOXES /NORESTART /REOPEN=1";
        private const int CancelledByUser = 1223;   // ERROR_CANCELLED: "No" at the UAC prompt

        private static readonly System.Version Installed = Assembly.GetExecutingAssembly().GetName().Version;
#if DEBUG
        private static readonly string BaseUrl = AppSettings.Read("UpdateUrl").Length > 0 ? AppSettings.Read("UpdateUrl") : Updates.BaseUrl;
#else
        private const string BaseUrl = Updates.BaseUrl;
#endif

        private readonly App app;
        private readonly Command act;
        private UpdateInfo update;
        private string status = "Version " + Installed;
        private bool busy;
        private bool isChecking;

        public UpdateModel(App app) : base(app, "updates")
        {
            this.app = app;
            act = new Command(this, CheckText, delegate { Act(); });
        }

        /// <summary>Checks for updates, or installs the one that was found.</summary>
        public Command Command { get { return act; } }

        public bool Available { get { return update != null; } }

        public string Status
        {
            get { return status; }
            private set { if (status != value) { status = value; FirePropertyChanged("Status"); } }
        }

        /// <summary>Whether the user is waiting for a check. Not during the silent one at startup.</summary>
        public bool IsChecking
        {
            get { return isChecking; }
            private set { if (isChecking != value) { isChecking = value; FirePropertyChanged("IsChecking"); } }
        }

        /// <summary>The check at startup: at most one a day, and silent if it fails.</summary>
        public void CheckDaily()
        {
            // Only checks that found nothing are saved, so an update is offered until it is installed.
            if (AppSettings.Read(LastCheckValue) != Today) Check(false);
        }

        private static string Today
        {
            get { return DateTime.Now.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture); }
        }

        private void Act()
        {
            if (busy) return;
            if (update == null) Check(true);
            else if (app.Confirm(Question(), "YouTube update")) Install();
        }

        private string Question()
        {
            string text = "Version " + update.Version + " is available.";
            if (update.Notes.Length > 0) text += "\n\n" + update.Notes;
            return text + "\n\nMedia Center will close and reopen. Windows will ask for permission. Install it now?";
        }

        private void Check(bool report)
        {
            if (busy) return;
            busy = true;
            if (report) Status = "Checking...";
            IsChecking = report;
            Worker.Run(
                delegate { return Updates.GetLatest(BaseUrl, UpdateKey.Public); },
                delegate(UpdateInfo latest)
                {
                    busy = false;
                    IsChecking = false;
                    if (latest.Version > Installed)
                    {
                        update = latest;
                        act.Description = AvailableText;
                        Status = "Version " + latest.Version + " is available. You have version " + Installed + ".";
                        FirePropertyChanged("Available");
                        return;
                    }
                    AppSettings.Write(LastCheckValue, Today);
                    if (report) Status = "Version " + Installed + " is the latest version.";
                },
                delegate(Exception error)
                {
                    busy = false;
                    IsChecking = false;
                    Debug.WriteLine("YouTubeMCE: update check failed: " + error);
                    if (report) Status = "Couldn't check for updates. Try again later.";
                });
        }

        private void Install()
        {
            busy = true;
            act.Description = "downloading update...";
            UpdateInfo chosen = update;
            Worker.Run(
                delegate
                {
                    string folder = Path.Combine(Path.GetTempPath(), "YouTubeMCE");
                    return Start(Updates.Download(BaseUrl, chosen, folder));
                },
                delegate(bool started)
                {
                    // Once it has started, the installer closes Media Center.
                    busy = started;
                    act.Description = started ? "installing update..." : AvailableText;
                },
                delegate(Exception error)
                {
                    Debug.WriteLine("YouTubeMCE: update failed: " + error);
                    busy = false;
                    act.Description = AvailableText;
                    app.Tell("The update couldn't be installed. Try again later.", "YouTube update");
                });
        }

        /// <summary>Starts the installer. Returns false if the user said no to Windows.</summary>
        private static bool Start(string installer)
        {
            var start = new ProcessStartInfo(installer, InstallerArguments);
            start.UseShellExecute = true;
            // Add-ins run in their own process, without a window. Unless the request comes from the
            // window in front, the UAC prompt only flashes in the taskbar.
            start.ErrorDialog = true;
            start.ErrorDialogParentHandle = MediaCenterWindow();
            try
            {
                using (Process.Start(start)) return true;
            }
            catch (Win32Exception error)
            {
                if (error.NativeErrorCode == CancelledByUser) return false;
                throw;
            }
        }

        private static IntPtr MediaCenterWindow()
        {
            int session = Process.GetCurrentProcess().SessionId;
            foreach (Process process in Process.GetProcessesByName("ehshell"))
                using (process)
                    if (process.SessionId == session) return process.MainWindowHandle;
            return IntPtr.Zero;
        }
    }
}
