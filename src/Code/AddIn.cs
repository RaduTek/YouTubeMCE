using System.Collections.Generic;
using System.Reflection;
using Microsoft.MediaCenter.Hosting;

[assembly: AssemblyTitle("YouTubeMCE")]
[assembly: AssemblyDescription("YouTube for Windows Media Center, through a BackTube server")]
// Auto-incremented so a fresh build never resolves to an older copy in the GAC.
[assembly: AssemblyVersion("1.0.*")]
[assembly: AssemblyFileVersion("1.0.0.0")]

namespace YouTubeMCE
{
    /// <summary>Entry point that Media Center instantiates (named in Registration.xml).</summary>
    public class AddIn : IAddInModule, IAddInEntryPoint
    {
        // The entry point's context attribute: which page its tile opens.
        private string context;

        public void Initialize(Dictionary<string, object> appInfo, Dictionary<string, object> entryPointInfo)
        {
            object value;
            if (entryPointInfo != null && entryPointInfo.TryGetValue("Context", out value)) context = value as string;
        }

        public void Uninitialize()
        {
        }

        public void Launch(AddInHost host)
        {
            ShellControls.Enable();
            var session = new AppSession();
            var app = new App(session, host);
            session.App = app;
            app.Start(context);
        }
    }

    /// <summary>Page history that tells the app when the user goes back.</summary>
    public class AppSession : HistoryOrientedPageSession
    {
        public App App;

        protected override void LoadPage(object target, string source, IDictionary<string, object> sourceData,
                                         IDictionary<string, object> uiProperties, bool navigateForward)
        {
            if (!navigateForward && App != null) App.OnNavigatedBack();
            base.LoadPage(target, source, sourceData, uiProperties, navigateForward);
        }
    }
}
