using System;
using System.IO;
using System.Security.Cryptography;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Boltagu.Sense
{
    /// 클립보드의 그림 형식과 BitmapSource 사이를 오간다.
    static class ClipboardImage
    {
        const int InfoHeader = 40;
        const int V4Header = 108;
        public const int V5Header = 124;
        const int BitFields = 3;
        const int AlphaBitFields = 6;

        public static PouchEntry? FromPng(byte[] png, DateTime at)
        {
            // 풀기 전에 머리말의 크기부터 본다. 작은 파일이 거대한 그림으로 풀릴 수 있다.
            if (png.Length < 24) return null;
            if (!CopyRules.ImageFits(BigEndian(png, 16), BigEndian(png, 20))) return null;
            var frame = Decode(png);
            return frame == null ? null : Pack(frame, at, png);
        }

        public static PouchEntry? FromDib(byte[] dib, DateTime at)
        {
            if (dib.Length < InfoHeader) return null;
            var header = BitConverter.ToInt32(dib, 0);
            if (header < InfoHeader || header > dib.Length) return null;
            if (!CopyRules.ImageFits(BitConverter.ToInt32(dib, 4), Math.Abs((long)BitConverter.ToInt32(dib, 8)))) return null;

            var bits = BitConverter.ToUInt16(dib, 14);
            var compression = BitConverter.ToInt32(dib, 16);
            long colors = BitConverter.ToUInt32(dib, 32);
            if (colors == 0 && bits <= 8) colors = 1L << bits;
            var masks = 0;
            if (header == InfoHeader && compression == BitFields) masks = 12;
            if (header == InfoHeader && compression == AlphaBitFields) masks = 16;
            var pixels = 14 + header + masks + colors * 4;
            if (pixels >= 14L + dib.Length) return null;

            var file = new byte[14 + dib.Length];
            file[0] = (byte)'B';
            file[1] = (byte)'M';
            Put(file, 2, file.Length);
            Put(file, 10, (int)pixels);
            Buffer.BlockCopy(dib, 0, file, 14, dib.Length);

            // 투명도가 있다고 적어 놓고 모두 0으로 채우는 프로그램도 있다. 그대로 믿으면 그림이 사라진다.
            var alpha = DeclaresAlpha(dib) && AnyAlpha(file, (int)pixels);
            if (alpha && compression == 0)
            {
                // 색 배치를 적지 않은 형식은 디코더가 투명도까지 무시하므로 같은 뜻의 배치를 적어 준다.
                Put(file, 14 + 16, BitFields);
                Put(file, 14 + 40, 0x00FF0000);
                Put(file, 14 + 44, 0x0000FF00);
                Put(file, 14 + 48, 0x000000FF);
            }
            var frame = Decode(file);
            if (frame == null) return null;
            // 투명도가 있다고 적지 않은 그림의 네 번째 바이트는 대개 쓰레기값이다.
            return Pack(alpha ? frame : new FormatConvertedBitmap(frame, PixelFormats.Bgr32, null, 0), at, null);
        }

        /// Windows가 다른 형식에서 지어낸 CF_DIBV5에는 투명도 자리가 0으로 적혀 있다.
        /// 그래서 이것이 true면 복사한 프로그램이 직접 투명도를 준 것이다.
        public static bool DeclaresAlpha(byte[] header)
        {
            return header.Length >= V5Header
                && BitConverter.ToInt32(header, 0) >= V4Header
                && BitConverter.ToUInt16(header, 14) == 32
                && BitConverter.ToUInt32(header, 52) == 0xFF000000;
        }

        static bool AnyAlpha(byte[] file, int pixels)
        {
            for (var i = pixels + 3; i < file.Length; i += 4)
            {
                if (file[i] != 0) return true;
            }
            return false;
        }

        /// 투명한 곳이 있으면 CF_DIBV5, 없으면 가장 널리 읽히는 CF_DIB 모양으로 만든다.
        public static byte[] ToDib(BitmapSource image, out bool transparent)
        {
            transparent = image.Format == PixelFormats.Bgra32;
            var width = image.PixelWidth;
            var height = image.PixelHeight;
            var stride = width * 4;
            var header = transparent ? V5Header : InfoHeader;
            var dib = new byte[checked(header + stride * height)];
            Put(dib, 0, header);
            Put(dib, 4, width);
            Put(dib, 8, height);
            dib[12] = 1;
            dib[14] = 32;
            Put(dib, 20, stride * height);
            if (transparent)
            {
                Put(dib, 16, BitFields);
                Put(dib, 40, 0x00FF0000);
                Put(dib, 44, 0x0000FF00);
                Put(dib, 48, 0x000000FF);
                Put(dib, 52, unchecked((int)0xFF000000));
                // "sRGB"
                Put(dib, 56, 0x73524742);
                // LCS_GM_IMAGES
                Put(dib, 108, 4);
            }
            var source = AsBgra(image);
            for (var y = 0; y < height; y++)
            {
                source.CopyPixels(new Int32Rect(0, y, width, 1), dib, stride, header + (height - 1 - y) * stride);
            }
            return dib;
        }

        static BitmapSource? Decode(byte[] file)
        {
            try
            {
                using (var stream = new MemoryStream(file))
                {
                    return BitmapDecoder.Create(stream, BitmapCreateOptions.IgnoreColorProfile, BitmapCacheOption.OnLoad).Frames[0];
                }
            }
            catch (Exception)
            {
                // 다른 프로그램이 준 바이트라 무엇이 틀렸을지 모르고, 디코더가 내는 예외도 제각각이다.
                return null;
            }
        }

        internal static PouchEntry? Pack(BitmapSource source, DateTime at, byte[]? png)
        {
            try
            {
                var fingerprint = Fingerprint(source, out var transparent);
                var format = transparent ? PixelFormats.Bgra32 : PixelFormats.Bgr32;
                var image = new CachedBitmap(new FormatConvertedBitmap(source, format, null, 0),
                    BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
                image.Freeze();
                var item = new PouchItem { Kind = PouchKind.Image, At = at, Image = image };
                var cost = 4L * image.PixelWidth * image.PixelHeight + (png?.Length ?? 0);
                return new PouchEntry(item, fingerprint, cost, png);
            }
            catch (Exception)
            {
                // 깨진 그림은 디코딩이 아니라 픽셀을 처음 꺼낼 때 터지기도 한다.
                return null;
            }
        }

        /// 어떤 형식으로 받았든 보이는 그림이 같으면 같은 값이 나온다.
        static string Fingerprint(BitmapSource source, out bool transparent)
        {
            const int band = 64;
            transparent = false;
            var pixels = AsBgra(source);
            var width = pixels.PixelWidth;
            var height = pixels.PixelHeight;
            var stride = width * 4;
            var buffer = new byte[checked(stride * Math.Min(band, height))];
            using (var sha = new SHA256Cng())
            {
                sha.TransformBlock(BitConverter.GetBytes(width), 0, 4, null, 0);
                for (var y = 0; y < height; y += band)
                {
                    var rows = Math.Min(band, height - y);
                    pixels.CopyPixels(new Int32Rect(0, y, width, rows), buffer, stride, 0);
                    var length = rows * stride;
                    for (var i = 3; i < length && !transparent; i += 4)
                    {
                        transparent = buffer[i] != 255;
                    }
                    sha.TransformBlock(buffer, 0, length, null, 0);
                }
                sha.TransformFinalBlock(buffer, 0, 0);
                return Convert.ToBase64String(sha.Hash);
            }
        }

        static BitmapSource AsBgra(BitmapSource source)
        {
            return source.Format == PixelFormats.Bgra32
                ? source
                : new FormatConvertedBitmap(source, PixelFormats.Bgra32, null, 0);
        }

        static long BigEndian(byte[] data, int at)
        {
            return (long)data[at] << 24 | (long)data[at + 1] << 16 | (long)data[at + 2] << 8 | data[at + 3];
        }

        static void Put(byte[] data, int at, int value)
        {
            Buffer.BlockCopy(BitConverter.GetBytes(value), 0, data, at, 4);
        }
    }
}
