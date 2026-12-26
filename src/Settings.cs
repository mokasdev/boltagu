using System;
using System.IO;
using System.Web.Script.Serialization;

namespace Boltagu
{
    public class StylePreset
    {
        public Coat Coat = Coat.Golden;
        /// 화면에서의 키, 96dpi 기준 픽셀.
        public double Size = 110;
        public double CheekScale = 1;
        public Expression Expression;
        public Expression TrayExpression;
        public Accessory Accessory;
        public Personality Personality;
        public double Activity = 1;
        public Mood Favorite;

        internal void CopyTo(StylePreset target)
        {
            target.Coat = Coat;
            target.Size = Size;
            target.CheekScale = CheekScale;
            target.Expression = Expression;
            target.TrayExpression = TrayExpression;
            target.Accessory = Accessory;
            target.Personality = Personality;
            target.Activity = Activity;
            target.Favorite = Favorite;
        }

        internal void Normalize()
        {
            if (!Enum.IsDefined(typeof(Coat), Coat)) Coat = Coat.Golden;
            Size = double.IsNaN(Size) ? 110 : Math.Max(60, Math.Min(220, Size));
            CheekScale = double.IsNaN(CheekScale) ? 1 : Math.Max(0.5, Math.Min(1.25, CheekScale));
            Activity = double.IsNaN(Activity) ? 1 : Math.Max(0.5, Math.Min(2, Activity));
            if (!Enum.IsDefined(typeof(Expression), Expression)) Expression = Expression.Natural;
            if (!Enum.IsDefined(typeof(Expression), TrayExpression)) TrayExpression = Expression.Natural;
            if (!Enum.IsDefined(typeof(Accessory), Accessory)) Accessory = Accessory.None;
            if (!Enum.IsDefined(typeof(Personality), Personality)) Personality = Personality.Balanced;
            if (Favorite != Mood.Wave && Favorite != Mood.Roll && Favorite != Mood.Dance && Favorite != Mood.Groom &&
                Favorite != Mood.Stretch && Favorite != Mood.Sniff) Favorite = Mood.Idle;
        }
    }

    public sealed class Settings : StylePreset
    {
        public StylePreset?[] Presets = new StylePreset?[3];

        public void SavePreset(int index)
        {
            var preset = new StylePreset();
            CopyTo(preset);
            Presets[index] = preset;
        }

        public void LoadPreset(int index) => Presets[index]?.CopyTo(this);

        public bool Typing = true;
        public bool Music = true;
        public bool Collect = true;
        public bool AutoUpdate = true;
        public bool HideInFullScreen = true;
        /// 그림이나 편집 프로그램을 쓸 때 구석에서 조용히 쉰다.
        public bool QuietWhenBusy = true;
        /// 조용히 있을 프로그램으로 직접 더한 실행 파일 이름. 확장자는 뺀다.
        public string[] QuietApps = Array.Empty<string>();
        /// 일하는 중에 마우스가 지나가면 투명해지고 클릭을 막지 않는다. 잠시 머무르면 만질 수 있다.
        public bool StepAside = true;
        /// 놓은 자리에 그대로 둔다. 끄면 바닥으로 떨어진다.
        public bool StayWherePut = false;
        /// 바탕화면의 빈 곳을 오른쪽 클릭하면 그 자리로 온다.
        public bool ComeWhenCalled = true;
        public double? PlaceX, PlaceY;
        public bool Quiet;
        /// 볼주머니에 담아 둘 개수.
        public int PouchLimit = 12;

        [ScriptIgnore]
        public static string Folder =>
            Environment.GetEnvironmentVariable("BOLTAGU_DIR")
            ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Boltagu");

        static string FilePath => Path.Combine(Folder, "settings.json");

        public event Action? Changed;

        public static Settings Load()
        {
            Settings s;
            try
            {
                s = File.Exists(FilePath)
                    ? new JavaScriptSerializer().Deserialize<Settings>(File.ReadAllText(FilePath)) ?? new Settings()
                    : new Settings();
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is ArgumentException || e is InvalidOperationException)
            {
                // 꺼 두었는지 알 수 없으므로 복사한 것을 멋대로 담지 않는다.
                s = new Settings { Collect = false, AutoUpdate = false };
            }
            s.Clamp();
            return s;
        }

        /// 저장하지 않고 화면에만 반영한다. 슬라이더를 끄는 동안 쓴다.
        public void Preview()
        {
            Clamp();
            Changed?.Invoke();
        }

        /// 값을 바꾼 뒤 부른다. 모두에게 알리고 저장한다. 저장에 실패해도 바뀐 값은 이미 쓰이고 있다.
        public void Apply()
        {
            Preview();
            Directory.CreateDirectory(Folder);
            var temp = FilePath + ".new";
            File.WriteAllText(temp, new JavaScriptSerializer().Serialize(this));
            if (File.Exists(FilePath)) File.Replace(temp, FilePath, null); else File.Move(temp, FilePath);
        }

        void Clamp()
        {
            Normalize();
            if (Presets?.Length != 3) Array.Resize(ref Presets, 3);
            foreach (var preset in Presets) preset?.Normalize();
            PouchLimit = Math.Max(3, Math.Min(30, PouchLimit));
            QuietApps ??= Array.Empty<string>();
        }
    }
}
