using System;
using System.Globalization;
using System.IO;
using System.Net;
using System.Net.Cache;
using System.Security.Cryptography;
using System.Text;
using System.Xml;
using System.Xml.Linq;

namespace YouTubeMCE
{
    /// <summary>A published version, as described by latest.xml.</summary>
    public class UpdateInfo
    {
        public System.Version Version;
        public string File;
        public long Size;
        public string Sha256;
        public string Notes;
    }

    /// <summary>
    /// Finds and downloads new versions. The address is plain http, because Windows 7 may not
    /// have TLS 1.2, so nothing is trusted until its signature has been checked: latest.xml is
    /// signed by publish.ps1, and contains the hash of the installer.
    /// Every method blocks, so call them on a worker thread.
    /// </summary>
    public static class Updates
    {
        public const string BaseUrl = "http://pub.radutek.uk/windows/youtubemce/";
        public const string ManifestFile = "latest.xml";
        // Not .sig: IIS doesn't serve file types it doesn't know.
        public const string SignatureFile = "latest-signature.txt";

        private const int TimeoutMs = 30 * 1000;
        private const int MaxTextBytes = 64 * 1024;

        /// <summary>The published version, whether or not it is newer.</summary>
        public static UpdateInfo GetLatest(string baseUrl, string publicKey)
        {
            byte[] manifest = GetSmallFile(baseUrl + ManifestFile);
            byte[] signature = Convert.FromBase64String(Encoding.ASCII.GetString(GetSmallFile(baseUrl + SignatureFile)));
            if (!IsSigned(manifest, signature, publicKey)) throw new InvalidDataException("The update isn't signed.");
            return Parse(manifest);
        }

        public static bool IsSigned(byte[] data, byte[] signature, string publicKey)
        {
            // .NET 3.5 uses a provider without SHA-256 unless it is asked for this one (PROV_RSA_AES).
            using (var rsa = new RSACryptoServiceProvider(new CspParameters(24)))
            {
                rsa.PersistKeyInCsp = false;
                rsa.FromXmlString(publicKey);
                return rsa.VerifyData(data, "SHA256", signature);
            }
        }

        public static UpdateInfo Parse(byte[] manifest)
        {
            XElement root;
            using (var reader = XmlReader.Create(new MemoryStream(manifest))) root = XElement.Load(reader);
            var info = new UpdateInfo();
            info.Version = new System.Version((string)root.Element("version"));
            info.File = (string)root.Element("file") ?? "";
            info.Size = (long)root.Element("size");
            info.Sha256 = (string)root.Element("sha256") ?? "";
            info.Notes = ((string)root.Element("notes") ?? "").Trim();
            if (info.File.Length == 0 || info.File != Path.GetFileName(info.File))
                throw new InvalidDataException("The update has a bad file name.");
            return info;
        }

        /// <summary>Downloads and checks the installer. Returns its path.</summary>
        public static string Download(string baseUrl, UpdateInfo info, string folder)
        {
            Directory.CreateDirectory(folder);
            string path = Path.Combine(folder, info.File);
            try
            {
                using (var response = CreateRequest(baseUrl + Uri.EscapeDataString(info.File)).GetResponse())
                using (Stream input = response.GetResponseStream())
                using (var output = new FileStream(path, FileMode.Create, FileAccess.ReadWrite, FileShare.None))
                {
                    Copy(input, output, info.Size);
                    output.Position = 0;
                    if (output.Length != info.Size || !string.Equals(Hash(output), info.Sha256, StringComparison.OrdinalIgnoreCase))
                        throw new InvalidDataException("The downloaded update is damaged.");
                }
            }
            catch (Exception)
            {
                File.Delete(path);
                throw;
            }
            return path;
        }

        private static string Hash(Stream stream)
        {
            var text = new StringBuilder();
            foreach (byte b in new SHA256Managed().ComputeHash(stream)) text.Append(b.ToString("x2", CultureInfo.InvariantCulture));
            return text.ToString();
        }

        private static byte[] GetSmallFile(string url)
        {
            using (var response = CreateRequest(url).GetResponse())
            using (Stream input = response.GetResponseStream())
            using (var output = new MemoryStream())
            {
                Copy(input, output, MaxTextBytes);
                return output.ToArray();
            }
        }

        private static void Copy(Stream input, Stream output, long limit)
        {
            var buffer = new byte[32 * 1024];
            long total = 0;
            int count;
            while ((count = input.Read(buffer, 0, buffer.Length)) > 0)
            {
                total += count;
                if (total > limit) throw new InvalidDataException("The update is larger than expected.");
                output.Write(buffer, 0, count);
            }
        }

        private static HttpWebRequest CreateRequest(string url)
        {
            var request = (HttpWebRequest)WebRequest.Create(url);
            request.UserAgent = "YouTubeMCE/1.0";
            request.Timeout = TimeoutMs;
            request.ReadWriteTimeout = TimeoutMs;
            request.CachePolicy = new RequestCachePolicy(RequestCacheLevel.NoCacheNoStore);
            return request;
        }
    }
}
