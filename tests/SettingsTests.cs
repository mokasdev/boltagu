using System;
using System.IO;
using Xunit;

namespace Boltagu.Tests
{
    public class SettingsTests : IDisposable
    {
        readonly string folder = Path.Combine(Path.GetTempPath(), "boltagu-" + Guid.NewGuid().ToString("N"));

        public SettingsTests() => Environment.SetEnvironmentVariable("BOLTAGU_DIR", folder);

        public void Dispose()
        {
            Environment.SetEnvironmentVariable("BOLTAGU_DIR", null);
            if (Directory.Exists(folder)) Directory.Delete(folder, true);
        }

        [Fact]
        public void 저장한_값을_다시_읽는다()
        {
            var s = Settings.Load();
            s.Coat = Coat.Panda; s.Size = 150; s.Music = false;
            s.Apply(); s.Apply();
            var again = Settings.Load();
            Assert.Equal(Coat.Panda, again.Coat);
            Assert.Equal(150, again.Size);
            Assert.False(again.Music);
        }

        [Fact]
        public void 스타일은_다시_시작해도_남고_개인정보와_작업_설정은_바꾸지_않는다()
        {
            var s = new Settings { Coat = Coat.Cream, Accessory = Accessory.Ribbon, Size = 140,
                Expression = Expression.Smile, TrayExpression = Expression.Wink, CheekScale = 0.8,
                Personality = Personality.Playful, Favorite = Mood.Wave, Activity = 1.5 };
            s.SavePreset(1);
            s.Collect = false;
            s.Quiet = true;
            s.Accessory = Accessory.None;
            s.Apply();
            var next = Settings.Load();
            Assert.Equal(Accessory.None, next.Accessory);
            next.LoadPreset(1);
            Assert.Equal(Accessory.Ribbon, next.Accessory);
            Assert.Equal(Coat.Cream, next.Coat);
            Assert.Equal(Expression.Wink, next.TrayExpression);
            Assert.Equal(Expression.Smile, next.Expression);
            Assert.Equal(140, next.Size);
            Assert.Equal(0.8, next.CheekScale);
            Assert.Equal(Personality.Playful, next.Personality);
            Assert.Equal(Mood.Wave, next.Favorite);
            Assert.Equal(1.5, next.Activity);
            Assert.False(next.Collect);
            Assert.True(next.Quiet);
            var queued = Ui.SettingsSaver.Copy(next);
            next.Presets[1] = null;
            Assert.Equal(Accessory.Ribbon, queued.Presets[1]!.Accessory);
        }

        [Fact]
        public void 이전_설정과_손상된_꾸미기_값을_호환한다()
        {
            Directory.CreateDirectory(folder);
            File.WriteAllText(Path.Combine(folder, "settings.json"), "{\"Collect\":false,\"Presets\":[{\"Activity\":-1,\"Favorite\":9999}],\"Accessory\":88}");
            var s = Settings.Load();
            Assert.Equal(3, s.Presets.Length);
            Assert.Equal(Accessory.None, s.Accessory);
            Assert.Equal(1, s.CheekScale);
            s.LoadPreset(0);
            Assert.Equal(0.5, s.Activity);
            Assert.Equal(Mood.Idle, s.Favorite);
            Assert.False(s.Collect);
        }

        [Fact]
        public void 망가진_파일이면_기본값으로_시작한다()
        {
            Directory.CreateDirectory(folder);
            File.WriteAllText(Path.Combine(folder, "settings.json"), "{ 망가짐");
            Assert.Equal(new Settings().Size, Settings.Load().Size);
        }

        [Fact]
        public void 설정을_읽지_못하면_복사한_것을_담지_않는다()
        {
            Assert.True(Settings.Load().Collect);
            Directory.CreateDirectory(folder);
            File.WriteAllText(Path.Combine(folder, "settings.json"), "{ 망가짐");
            Assert.False(Settings.Load().Collect);
        }

        [Fact]
        public void 범위를_벗어난_값은_안쪽으로_당긴다()
        {
            Directory.CreateDirectory(folder);
            File.WriteAllText(Path.Combine(folder, "settings.json"), "{\"Size\":9999,\"PouchLimit\":-4,\"Coat\":77}");
            var s = Settings.Load();
            Assert.Equal(220, s.Size);
            Assert.Equal(3, s.PouchLimit);
            Assert.Equal(Coat.Golden, s.Coat);
        }
    }
}
