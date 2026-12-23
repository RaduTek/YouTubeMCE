using System;
using System.Diagnostics;
using System.Reflection;
using Microsoft.MediaCenter.UI;

namespace YouTubeMCE
{
    /// <summary>
    /// Opens the menu of a video, channel or playlist with what opens a menu everywhere in Media Center: the Info button of
    /// the remote, Ctrl+D, the menu key of a keyboard, and the right mouse button. Add-in markup
    /// has no handler for these, hence the reflection. Media Center also shows a menu of its own for
    /// every add-in, with nothing but its security settings, even when the add-in has handled the
    /// key. That one is held back here, but only where this program has a menu. Should any
    /// of the members be missing, there is only Media Center's menu.
    /// </summary>
    public class MenuKeys : ModelItem
    {
        private const BindingFlags Members = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

        // The input that a menu was opened or closed with.
        private static object usedInput;
        private static Delegate hostHandler;

        private object view;
        private GalleryModel gallery;
        private FeedItem item;

        /// <summary>Opens the menu of an item while the UI with this view has the focus or the mouse.</summary>
        public void Open(object view, FeedItem item, GalleryModel gallery)
        {
            this.item = item;
#if DEBUG
            Previewed[item] = this;
#endif
            Watch(view, gallery);
        }

        /// <summary>Closes the menu, for the UI that shows it.</summary>
        public void Close(object view, GalleryModel gallery)
        {
            Watch(view, gallery);
        }

        private void Watch(object view, GalleryModel gallery)
        {
            this.view = view;
            this.gallery = gallery;
            try
            {
                object control = Get(Get(view, "View"), "Control");
                HoldBackHostMenu(Get(control, "UiSession"));
                foreach (string name in new[] { "KeyDown", "KeyUp", "Command", "MouseSecondaryDown", "MouseSecondaryUp", "BubbledEvent" })
                    AddHandler(control, name);
            }
            catch (Exception error)
            {
                Debug.WriteLine("YouTubeMCE: no context menu: " + error);
            }
        }

        private void AddHandler(object control, string name)
        {
            EventInfo info = control.GetType().GetEvent(name, Members);
            MethodInfo handler = typeof(MenuKeys).GetMethod("OnInput", BindingFlags.Instance | BindingFlags.NonPublic);
            info.GetAddMethod(true).Invoke(control, new object[] { Delegate.CreateDelegate(info.EventHandlerType, this, handler) });
            // Never removed: see InsetWatcher.
        }

#if DEBUG
        private static readonly System.Collections.Generic.Dictionary<FeedItem, MenuKeys> Previewed =
            new System.Collections.Generic.Dictionary<FeedItem, MenuKeys>();

        /// <summary>For McmlPad, which doesn't pass on the keys.</summary>
        public static void OpenForPreview(FeedItem item)
        {
            MenuKeys keys;
            if (Previewed.TryGetValue(item, out keys)) keys.gallery.ShowMenu(item, keys.FindTarget());
        }
#endif

        // ---- Input ------------------------------------------------------------

        private void OnInput(object sender, EventArgs args)
        {
            try
            {
                bool act;
                if (IsDisposed || !IsMenuInput(args, out act)) return;
                usedInput = GetField(args, "m_info");
                args.GetType().GetMethod("MarkHandled", Members).Invoke(args, null);
                if (!act) return;
                if (item == null) gallery.CloseMenu();
                else gallery.ShowMenu(item, FindTarget());
            }
            catch (Exception error)
            {
                Debug.WriteLine("YouTubeMCE: context menu: " + error);
            }
        }

        /// <param name="args">What happened.</param>
        /// <param name="act">Whether this is the half of the key press or click to act on.</param>
        private static bool IsMenuInput(EventArgs args, out bool act)
        {
            act = false;
            switch (args.GetType().Name)
            {
                case "KeyStateArgs":
                    string key = GetField(args, "key").ToString();
                    bool control = GetField(args, "modifiers").ToString().Contains("ControlKey");
                    if (key != "Apps" && !(key == "D" && control)) return false;
                    act = IsDown(args) && (uint)GetField(args, "repeatCount") <= 1;
                    return true;
                case "CommandArgs":
                    if (GetField(args, "command").ToString() != "Details") return false;
                    act = !IsDown(args);
                    return true;
                case "MouseButtonArgs":
                    if (Convert.ToInt32(GetField(args, "button")) != RightButton) return false;
                    act = !(bool)GetField(args, "state");
                    return true;
                default:
                    return false;
            }
        }

        // "Right" and "Secondary" are two names for one value.
        private const int RightButton = 2;

        private static bool IsDown(EventArgs args)
        {
            return GetField(args, "action").ToString() == "Down";
        }

        // ---- Media Center's own menu ------------------------------------------

        private static void HoldBackHostMenu(object session)
        {
            FieldInfo field = session.GetType().GetField("HandledInput", Members);
            var current = (Delegate)field.GetValue(session);
            if (current == null || current.Method.DeclaringType == typeof(MenuKeys)) return;
            hostHandler = current;
            MethodInfo filter = typeof(MenuKeys).GetMethod("OnHandledInput", BindingFlags.Static | BindingFlags.NonPublic);
            field.SetValue(session, Delegate.CreateDelegate(field.FieldType, filter));
        }

        /// <summary>Called right after each input that something has handled.</summary>
        private static void OnHandledInput(object sender, EventArgs args)
        {
            object used = usedInput;
            usedInput = null;
            if (used != null && ReferenceEquals(used, Get(args, "InputInfo"))) return;
            hostHandler.DynamicInvoke(sender, args);
        }

        // ---- Place ------------------------------------------------------------

        private MenuTarget FindTarget()
        {
            try
            {
                object page = view;
                for (object parent = Get(page, "Parent"); parent != null; parent = Get(page, "Parent")) page = parent;
                Vector3 position, size, pagePosition, pageSize;
                if (!FindBounds(view, out position, out size) || !FindBounds(page, out pagePosition, out pageSize)) return null;
                // Any scaling of the page to the window is part of both.
                var target = new MenuTarget();
                target.Left = (int)(position.X - pagePosition.X);
                target.Top = (int)(position.Y - pagePosition.Y);
                target.Right = target.Left + (int)size.X;
                target.Bottom = target.Top + (int)size.Y;
                target.PageWidth = (int)pageSize.X;
                target.PageHeight = (int)pageSize.Y;
                return target;
            }
            catch (Exception error)
            {
                Debug.WriteLine("YouTubeMCE: no place for the context menu: " + error);
                return null;
            }
        }

        private static bool FindBounds(object view, out Vector3 position, out Vector3 size)
        {
            Type site = typeof(ModelItem).Assembly.GetType("Microsoft.MediaCenter.UI.INavigationSite", true);
            var result = new object[] { null, null };
            bool found = (bool)site.GetMethod("ComputeBounds").Invoke(view, result);
            position = (Vector3)result[0];
            size = (Vector3)result[1];
            return found;
        }

        // ---- Reflection -------------------------------------------------------

        private static object Get(object target, string name)
        {
            // Can be declared on several levels, so take the most derived one.
            for (Type type = target.GetType(); type != null; type = type.BaseType)
            {
                PropertyInfo property = type.GetProperty(name, Members | BindingFlags.DeclaredOnly);
                if (property != null) return property.GetValue(target, null);
            }
            throw new MissingMemberException(target.GetType().Name, name);
        }

        private static object GetField(object target, string name)
        {
            for (Type type = target.GetType(); type != null; type = type.BaseType)
            {
                FieldInfo field = type.GetField(name, Members | BindingFlags.DeclaredOnly);
                if (field != null) return field.GetValue(target);
            }
            throw new MissingFieldException(target.GetType().Name, name);
        }
    }
}
