using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Web.Script.Serialization;
using Boltagu.Updates;
using Xunit;

namespace Boltagu.Tests
{
    public class UpdateTests
    {
        [Fact]
        public void VerifiesSignedMetadataAndDownloadedContent()
        {
            using (var key = new RSACng(2048))
            {
                const string sha256 = "ba7816bf8f01cfea414140de5dae2223b00361a396177a9cb410ff61f20015ad";
                var signature = Convert.ToBase64String(key.SignData(Encoding.UTF8.GetBytes("Boltagu\n1.2.3\n3\n" + sha256 + "\n"),
                    HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1));
                var json = new JavaScriptSerializer().Serialize(new { version = "1.2.3", size = 3, sha256, signature });
                var feed = new UpdateFeed(json, key.ToXmlString(false));
                feed.Verify(Encoding.ASCII.GetBytes("abc"));
                Assert.Throws<InvalidDataException>(() => feed.Verify(Encoding.ASCII.GetBytes("abd")));
                Assert.Throws<CryptographicException>(() => new UpdateFeed(json.Replace("1.2.3", "1.2.4"), key.ToXmlString(false)));
                Assert.Throws<CryptographicException>(() => new UpdateFeed(json));
                Assert.Throws<InvalidDataException>(() => new UpdateFeed(json.Replace("1.2.3", "../payload")));
            }
        }
    }
}
