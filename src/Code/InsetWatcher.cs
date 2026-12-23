using System;
using System.Reflection;
using Microsoft.MediaCenter.UI;

namespace YouTubeMCE
{
    /// <summary>
    /// Follows and dims the video in the corner. Media Center draws that in its own process, so
    /// Input.DeepKeyFocus never tells an add-in that it has the focus. Its NowPlaying element
    /// knows, but doesn't let add-in markup ask, hence the reflection. Should the members be
    /// missing, the gallery simply doesn't react.
    /// </summary>
    public class InsetWatcher : ModelItem
    {
        private IPropertyObject inset;
        private GalleryModel gallery;

        public void Watch(object inset, GalleryModel gallery)
        {
            this.gallery = gallery;
            this.inset = inset as IPropertyObject;
            if (this.inset == null) return;
            this.inset.PropertyChanged += OnInsetChanged;
            Update();
        }

        /// <summary>Makes the video small and see-through, like the shell does with one not in use.</summary>
        public void SetDimmed(object inset, bool dimmed)
        {
            try
            {
                PropertyInfo state = inset.GetType().GetProperty("VisualState");
                state.SetValue(inset, Enum.Parse(state.PropertyType, dimmed ? "Inactive" : "Active"), null);
            }
            catch (Exception) { }
        }

        private void OnInsetChanged(IPropertyObject sender, string property)
        {
            if (property == "IsInsetFocused" && !IsDisposed) Update();
        }

        private void Update()
        {
            PropertyInfo focused = inset.GetType().GetProperty("IsInsetFocused");
            gallery.InsetFocused = focused != null && (bool)focused.GetValue(inset, null);
        }

        // There is no unsubscribing. The page disposes the element before this object, and with it
        // its handlers. Removing one after that throws, which takes Media Center down.
    }
}
