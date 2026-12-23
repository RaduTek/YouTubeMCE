using System;
using System.Runtime.InteropServices;
using Microsoft.MediaCenter.UI;

namespace YouTubeMCE
{
    /// <summary>Text for an EditBox, which can also be edited with the on-screen keyboard.</summary>
    public class TextField : EditableText
    {
        private readonly App app;
        private DateTime lastClick;

        public TextField(IModelItemOwner owner, App app, string value) : base(owner, "")
        {
            this.app = app;
            Value = value;
        }

        /// <summary>Opens Media Center's own keyboard. It changes Value while the user types.</summary>
        public void ShowKeyboard()
        {
            app.ShowKeyboard(this);
        }

        /// <summary>
        /// Opens the keyboard on the second of two quick clicks. Media Center has a handler for
        /// double clicks, but add-in markup can't use it.
        /// </summary>
        public void Click()
        {
            DateTime now = DateTime.UtcNow;
            bool isDouble = (now - lastClick).Duration().TotalMilliseconds <= GetDoubleClickTime();
            lastClick = isDouble ? DateTime.MinValue : now;
            if (isDouble) ShowKeyboard();
        }

        [DllImport("user32.dll")]
        private static extern uint GetDoubleClickTime();
    }
}
