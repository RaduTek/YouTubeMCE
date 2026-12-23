using System;
using Microsoft.MediaCenter.UI;

namespace YouTubeMCE
{
    /// <summary>Runs work on a background thread and reports back on the application thread.</summary>
    public static class Worker
    {
        public static void Run<T>(Func<T> work, Action<T> done, Action<Exception> failed)
        {
            T result = default(T);
            Exception error = null;
            Application.DeferredInvokeOnWorkerThread(
                delegate
                {
                    try { result = work(); }
                    catch (Exception ex) { error = ex; }
                },
                delegate
                {
                    if (error == null) done(result);
                    else failed(error);
                },
                null);
        }
    }
}
