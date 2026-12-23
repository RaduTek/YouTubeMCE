using System;
using System.Reflection;
using Microsoft.MediaCenter.UI;

namespace YouTubeMCE
{
    /// <summary>
    /// Draws a focused gallery tile in front of its neighbors, as Media Center's own gallery does.
    /// The view properties for this aren't open to add-in markup, hence the reflection. Should
    /// they be missing, the tile simply stays behind its neighbors.
    /// </summary>
    public class TileRaiser : ModelItem
    {
        public void SetRaised(object tile, bool raised)
        {
            try
            {
                object container = GetProperty(tile, "Parent").GetValue(tile, null);
                GetProperty(container, "Layer").SetValue(container, raised ? 1u : 0u, null);
            }
            catch (Exception) { }
        }

        private static PropertyInfo GetProperty(object target, string name)
        {
            // Declared on several levels (TreeNode and ViewItem), so take the most derived one.
            for (Type type = target.GetType(); type != null; type = type.BaseType)
            {
                PropertyInfo property = type.GetProperty(name,
                    BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
                if (property != null) return property;
            }
            throw new MissingMemberException(target.GetType().Name, name);
        }
    }
}
