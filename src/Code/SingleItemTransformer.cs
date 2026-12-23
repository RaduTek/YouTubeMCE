using System.Collections;
using Microsoft.MediaCenter.UI;

namespace YouTubeMCE
{
    /// <summary>
    /// Wraps an object in a one-item list, or null in an empty one. A repeater bound to the list
    /// builds its content again whenever the object changes, and shows nothing when there is none.
    /// </summary>
    public class SingleItemTransformer : ITransformer
    {
        public object Transform(object value)
        {
            var list = new ArrayList();
            if (value != null) list.Add(value);
            return list;
        }
    }
}
