using System;
using Microsoft.MediaCenter.UI;

namespace YouTubeMCE
{
    /// <summary>The settings page. Changes are saved as they are made.</summary>
    public class SettingsModel : ModelItem
    {
        private readonly EditableText server;
        private readonly Choice qualityChoice;
        private string serverAddress;

        /// <summary>Raised when a different server has been saved.</summary>
        public event EventHandler ServerChanged;

        public SettingsModel(IModelItemOwner owner) : base(owner, "settings")
        {
            serverAddress = AppSettings.ReadServer();
            server = new EditableText(this, "");
            server.Value = serverAddress;
            server.Submitted += delegate { SaveServer(); };

            qualityChoice = new Choice(this, "", AppSettings.QualityNames);
            qualityChoice.ChosenIndex = Array.IndexOf(AppSettings.Qualities, AppSettings.ReadQuality());
            qualityChoice.ChosenChanged += delegate { AppSettings.WriteQuality(Quality); };
        }

        public EditableText Server { get { return server; } }
        public Choice QualityChoice { get { return qualityChoice; } }

        public string ServerAddress { get { return serverAddress; } }
        public string Quality { get { return AppSettings.Qualities[qualityChoice.ChosenIndex]; } }

        private void SaveServer()
        {
            string address = GDataClient.NormalizeServer(server.Value);
            if (address.Length == 0) address = AppSettings.DefaultServer;
            if (server.Value != address) server.Value = address;
            if (address == serverAddress) return;
            serverAddress = address;
            AppSettings.WriteServer(address);
            if (ServerChanged != null) ServerChanged(this, EventArgs.Empty);
        }
    }
}
