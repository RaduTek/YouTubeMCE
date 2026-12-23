using System;
using System.Diagnostics;
using System.Reflection;
using Microsoft.MediaCenter.UI;

namespace YouTubeMCE
{
    /// <summary>
    /// UNSUPPORTED HACK. Media Center's own controls (res://Microsoft.MediaCenter.Shell!Controls.mcml)
    /// use markup members that are hidden from add-ins: the extensibility host (ehexthost.exe)
    /// runs add-in markup in restricted mode. This flips the same internal switch ehshell uses for
    /// its own UI, so add-in pages can reference the shell controls. Process-wide; relies on
    /// internals of Microsoft.MediaCenter.UI 6.x and may break on other builds.
    /// </summary>
    internal static class ShellControls
    {
        public static bool Enable()
        {
            try
            {
                Type visibility = typeof(ModelItem).Assembly.GetType("Microsoft.MediaCenter.UI.Template.MarkupVisibility", true);
                visibility.GetMethod("AllowUnrestrictedAccess", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static)
                          .Invoke(null, null);
                Debug.WriteLine("YouTubeMCE: unrestricted markup access enabled");
                return true;
            }
            catch (Exception ex)
            {
                Debug.WriteLine("YouTubeMCE: could not enable shell controls: " + ex);
                return false;
            }
        }
    }
}
