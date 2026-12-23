using System;
using Microsoft.MediaCenter.UI;

namespace YouTubeMCE
{
    /// <summary>The settings page. Changes are saved as they are made.</summary>
    public class SettingsModel : ModelItem
    {
        private readonly UpdateModel updates;
        private readonly TextField server;
        private readonly Choice qualityChoice;
        private string serverAddress;

        /// <summary>Raised when a different server has been saved.</summary>
        public event EventHandler ServerChanged;

        public SettingsModel(App app) : base(app, "settings")
        {
            updates = new UpdateModel(app);
            serverAddress = AppSettings.ReadServer();
            server = new TextField(this, app, serverAddress);
            server.Submitted += delegate { SaveServer(); };

            qualityChoice = new Choice(this, "", AppSettings.QualityNames);
            qualityChoice.ChosenIndex = Array.IndexOf(AppSettings.Qualities, AppSettings.ReadQuality());
            qualityChoice.ChosenChanged += delegate { AppSettings.WriteQuality(Quality); };
        }

        public UpdateModel Updates { get { return updates; } }
        public TextField Server { get { return server; } }
        public Choice QualityChoice { get { return qualityChoice; } }

        public string ServerAddress { get { return serverAddress; } }
        public string Quality { get { return AppSettings.Qualities[qualityChoice.ChosenIndex]; } }

        private void SaveServer()
        {
            string address = GDataClient.NormalizeServer(server.Value);
            if (address.Length == 0) address = AppSettings.ReadDefaultServer();
            if (server.Value != address) server.Value = address;
            if (address == serverAddress) return;
            serverAddress = address;
            AppSettings.WriteServer(address);
            if (ServerChanged != null) ServerChanged(this, EventArgs.Empty);
        }
    }
}
