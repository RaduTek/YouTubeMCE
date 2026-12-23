using System;
using Microsoft.MediaCenter.UI;

namespace YouTubeMCE
{
    /// <summary>
    /// The settings, and the page that changes them. Like on Media Center's own settings pages,
    /// nothing changes until Save.
    /// </summary>
    public class SettingsModel : ModelItem
    {
        private static readonly string[] ViewNames = { "Thumbnails", "Detailed" };
        private const int DetailedIndex = 1;

        private readonly App app;
        private readonly UpdateModel updates;
        private readonly Command save;
        private readonly Command goBack;
        private readonly TextField server;
        private readonly Choice qualityChoice;
        private readonly Choice viewChoice;
        private string serverAddress;
        private string quality;
        private bool detailedView;

        /// <summary>Raised when a different server has been saved.</summary>
        public event EventHandler ServerChanged;

        /// <summary>Raised when the galleries should show their videos the other way.</summary>
        public event EventHandler ViewChanged;

        public SettingsModel(App app) : base(app, "settings")
        {
            this.app = app;
            updates = new UpdateModel(app);
            save = new Command(this, "Save", delegate { Save(); });
            goBack = new Command(this, "Back", delegate { this.app.GoBack(); });
            serverAddress = AppSettings.ReadServer();
            quality = AppSettings.ReadQuality();
            detailedView = AppSettings.ReadDetailedView();
            server = new TextField(this, app, "");
            qualityChoice = new Choice(this, "", AppSettings.QualityNames);
            viewChoice = new Choice(this, "", ViewNames);
            Reset();
        }

        public UpdateModel Updates { get { return updates; } }
        public TextField Server { get { return server; } }
        public Choice QualityChoice { get { return qualityChoice; } }
        public Choice ViewChoice { get { return viewChoice; } }
        public Command SaveCommand { get { return save; } }
        public Command BackCommand { get { return goBack; } }

        public string ServerAddress { get { return serverAddress; } }
        public string Quality { get { return quality; } }

        /// <summary>
        /// Whether all galleries show details next to each video, rather than only thumbnails.
        /// Chosen here, or in the context menu of a video.
        /// </summary>
        public bool DetailedView { get { return detailedView; } }

        public void ChangeView(bool detailed)
        {
            AppSettings.WriteDetailedView(detailed);
            ShowView(detailed);
        }

        /// <summary>Changes the view without saving it.</summary>
        internal void ShowView(bool detailed)
        {
            if (detailedView == detailed) return;
            detailedView = detailed;
            if (ViewChanged != null) ViewChanged(this, EventArgs.Empty);
        }

        /// <summary>Makes the page show the saved settings, without what an earlier visit left behind.</summary>
        public void Reset()
        {
            server.Value = serverAddress;
            qualityChoice.ChosenIndex = Array.IndexOf(AppSettings.Qualities, quality);
            viewChoice.ChosenIndex = detailedView ? DetailedIndex : 0;
        }

        private void Save()
        {
            quality = AppSettings.Qualities[qualityChoice.ChosenIndex];
            AppSettings.WriteQuality(quality);
            ChangeView(viewChoice.ChosenIndex == DetailedIndex);
            SaveServer();
            app.GoBack();
        }

        private void SaveServer()
        {
            string address = GDataClient.NormalizeServer(server.Value);
            if (address.Length == 0) address = AppSettings.ReadDefaultServer();
            if (address == serverAddress) return;
            serverAddress = address;
            AppSettings.WriteServer(address);
            if (ServerChanged != null) ServerChanged(this, EventArgs.Empty);
        }
    }
}
