using System;
using System.IO;
using System.Windows.Media.Imaging;
using Forms = System.Windows.Forms;

namespace Boltagu.Ui
{
    /// 트레이 아이콘. 얼굴은 지금 털색을 따른다.
    internal sealed class Tray : IDisposable
    {
        readonly Forms.NotifyIcon icon = new Forms.NotifyIcon { Text = "볼따구" };
        readonly Faces faces;
        Coat? shown;
        Expression expression;
        IDisposable? wish;

        public event Action? Pressing;
        public event Action? Clicked;
        public event Action? MenuAsked;

        public Tray(Coat coat, Faces? faces = null, Expression initial = Expression.Natural)
        {
            this.faces = faces ?? new Faces((c, pixels) => Art.HamsterArt.CornerIcon(c, pixels, expression), e => ErrorLog.Write(e));
            icon.MouseDown += (s, e) => Pressing?.Invoke();
            icon.MouseClick += (s, e) =>
            {
                if (e.Button == Forms.MouseButtons.Left) Clicked?.Invoke();
                if (e.Button == Forms.MouseButtons.Right) MenuAsked?.Invoke();
            };
            Wear(coat, initial);
        }

        internal System.Drawing.Icon? Face => icon.Icon;

        public void Show() => icon.Visible = true;

        public void Wear(Coat coat, Expression look = Expression.Natural)
        {
            if (shown == coat && expression == look) return;
            shown = coat;
            expression = look;
            wish?.Dispose();
            wish = faces.Show(coat, Forms.SystemInformation.SmallIconSize.Width, Put);
        }

        void Put(BitmapSource face)
        {
            var old = icon.Icon;
            icon.Icon = MakeIcon(face);
            old?.Dispose();
        }

        /// 메모리에서 읽은 Icon은 핸들을 스스로 가지고 있어서 Dispose하면 함께 풀린다.
        internal static System.Drawing.Icon MakeIcon(BitmapSource face)
        {
            var pixels = face.PixelWidth;
            var png = new MemoryStream();
            var encoder = new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(face));
            encoder.Save(png);

            var ico = new MemoryStream();
            var w = new BinaryWriter(ico);
            w.Write((short)0);
            w.Write((short)1);
            w.Write((short)1);
            // 256은 한 바이트에 들어가지 않아 형식에서 0으로 적는다.
            w.Write((byte)(pixels >= 256 ? 0 : pixels));
            w.Write((byte)(pixels >= 256 ? 0 : pixels));
            w.Write((short)0);
            w.Write((short)1);
            w.Write((short)32);
            w.Write((int)png.Length);
            w.Write(22);
            w.Write(png.ToArray());
            w.Flush();
            ico.Position = 0;
            return new System.Drawing.Icon(ico, pixels, pixels);
        }

        public void Dispose()
        {
            wish?.Dispose();
            // 먼저 숨겨야 끝낸 뒤에 빈 아이콘이 남지 않는다.
            icon.Visible = false;
            var old = icon.Icon;
            icon.Dispose();
            old?.Dispose();
        }
    }
}
