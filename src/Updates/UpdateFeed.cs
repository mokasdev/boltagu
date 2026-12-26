using System;
using System.Globalization;
using System.IO;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;

namespace Boltagu.Updates
{
    internal sealed class UpdateFeed
    {
        const string PublicKey = "<RSAKeyValue><Modulus>p2tiyV/vBs1vze++kEmoGL349kGIOjtIsL4asQeMMkZ15huM+Kk+9rdxPCDxiQhFx2oIXJ99J9GMCu/o50HYbkl41SJjxs36D6t3biCxBLLEmGhdqv/wH/ZLcTw4IqWHAGnGiU7eRBlKHOVCaG+8mGKyFseED/mOMg8uh1uOcF7uB3BTLkJmrFAnZRgMmqbaotWTyCq1Bie8rZTVMQK8t0UinKHWQxCU48m2af5AgE5ObkFHgeWQz//DGRKRzOsG13+h2/aT/esVnUrxMW+1sFc2jXtjOkdpZBYhSrYaQdzEf8SymlKl0Us0cN0fh07tP/BNERIzpApze5Ww01T92eMXpeFQOOCacNR9JfiZcOAZ3BgmNBrZMnriY+v4N3dLSqdBRDfzHWEVvCTOTOxarwT26seMFkUi36Ve9TDnWlox6UUTRIKgVtowJCnWOJg+s+q9b0SBfdqfqXELneh2uP6CuHt5bPz6Pt3Y5SIFAovPKlw/ZqpsB7o9IzVDFDwZ</Modulus><Exponent>AQAB</Exponent></RSAKeyValue>";
        const int ManifestLimit = 4096, PackageLimit = 16 * 1024 * 1024;
        internal static readonly Version Current = new Version(typeof(UpdateFeed).Assembly.GetName().Version.ToString(3));
        internal static string Cache => Path.Combine(Settings.Folder, "pending.update");
        internal static string Failed => Path.Combine(Settings.Folder, "failed.version");
        internal Version Version { get; }
        readonly int size;
        readonly string hash;

        internal UpdateFeed(string json, string key = PublicKey)
        {
            var fields = new JavaScriptSerializer { MaxJsonLength = ManifestLimit, RecursionLimit = 2 }
                .DeserializeObject(json) as System.Collections.Generic.Dictionary<string, object>;
            if (fields == null || fields.Count != 4 || !(fields["version"] is string name) ||
                !Version.TryParse(name, out var v) || v.Build < 0 || v.Revision >= 0 || name != v.ToString(3) ||
                !(fields["size"] is int length) || length <= 0 || length > PackageLimit ||
                !(fields["sha256"] is string sha) || !Regex.IsMatch(sha, @"\A[0-9a-f]{64}\z") ||
                !(fields["signature"] is string signature)) throw new InvalidDataException();
            var payload = Encoding.UTF8.GetBytes("Boltagu\n" + name + "\n" + length.ToString(CultureInfo.InvariantCulture) + "\n" + sha + "\n");
            using (var rsa = new RSACng())
            {
                rsa.FromXmlString(key);
                if (!rsa.VerifyData(payload, Convert.FromBase64String(signature), HashAlgorithmName.SHA256,
                    RSASignaturePadding.Pkcs1)) throw new CryptographicException();
            }
            Version = v;
            size = length;
            hash = sha;
        }

        internal void Verify(byte[] package)
        {
            using (var sha = SHA256.Create())
                if (package.Length != size || BitConverter.ToString(sha.ComputeHash(package)).Replace("-", "").ToLowerInvariant() != hash)
                    throw new InvalidDataException();
        }

        static async Task<byte[]> Fetch(string url, int limit, CancellationToken token)
        {
            using (var client = new HttpClient(new HttpClientHandler { UseCookies = false })
                { MaxResponseContentBufferSize = limit, Timeout = TimeSpan.FromSeconds(45) })
            using (var response = await client.GetAsync(url, token).ConfigureAwait(false))
            {
                response.EnsureSuccessStatusCode();
                return await response.Content.ReadAsByteArrayAsync().ConfigureAwait(false);
            }
        }

        internal static async Task<Version?> CheckAsync(bool manual, CancellationToken token)
        {
            var json = Encoding.UTF8.GetString(await Fetch("https://boltagu.com/updates/stable.json", ManifestLimit, token).ConfigureAwait(false));
            var feed = new UpdateFeed(json);
            var v = feed.Version;
            if (v <= Current || (!manual && File.Exists(Failed) && File.ReadAllText(Failed) == v.ToString())) return null;
            var msi = await Fetch($"https://github.com/mokasdev/boltagu/releases/download/v{v}/Boltagu-Windows-{v}.msi", feed.size, token).ConfigureAwait(false);
            feed.Verify(msi);
            Directory.CreateDirectory(Settings.Folder);
            string temp = Cache + "." + Guid.NewGuid().ToString("N");
            try
            {
                using (var writer = new BinaryWriter(File.Open(temp, FileMode.CreateNew, FileAccess.Write, FileShare.None)))
                {
                    writer.Write(json);
                    writer.Write(msi);
                }
                token.ThrowIfCancellationRequested();
                if (File.Exists(Cache)) File.Replace(temp, Cache, null);
                else File.Move(temp, Cache);
            }
            finally { File.Delete(temp); }
            return v;
        }

        internal static Version ReadPending(out byte[] msi)
        {
            using (var reader = new BinaryReader(File.OpenRead(Cache)))
            {
                if (reader.BaseStream.Length > PackageLimit + ManifestLimit + 5) throw new InvalidDataException();
                var feed = new UpdateFeed(reader.ReadString());
                if (feed.Version <= Current || reader.BaseStream.Length - reader.BaseStream.Position != feed.size)
                    throw new InvalidDataException();
                msi = reader.ReadBytes(feed.size);
                feed.Verify(msi);
                return feed.Version;
            }
        }
    }
}
