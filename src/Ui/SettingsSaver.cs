using System;
using System.IO;
using System.Reflection;
using System.Security;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows.Threading;

namespace Boltagu.Ui
{
    /// 바뀐 설정을 화면에는 바로 알리고, 파일에는 뒤에서 적는다.
    internal sealed class SettingsSaver
    {
        readonly DiskQueue disk;
        readonly Action<Settings> write;
        readonly Dispatcher ui = Dispatcher.CurrentDispatcher;
        readonly object gate = new object();
        Settings? next;

        public SettingsSaver(Settings settings) : this(settings, DiskQueue.Shared, s => s.Apply())
        {
        }

        internal SettingsSaver(Settings settings, DiskQueue disk, Action<Settings> write)
        {
            Settings = settings;
            this.disk = disk;
            this.write = write;
        }

        public Settings Settings { get; }

        /// 적기를 마쳤다. 적지 못했으면 false. UI 스레드에서 부른다.
        public event Action<bool>? Finished;

        public void Save()
        {
            Settings.Preview();
            lock (gate)
            {
                var queued = next != null;
                next = Copy(Settings);
                // 아직 적지 못한 것이 있으면 새 값으로 바꾸기만 해도 된다.
                if (queued) return;
            }
            disk.Run(WriteNext).ContinueWith(Report, TaskScheduler.Default);
        }

        bool WriteNext()
        {
            Settings latest;
            lock (gate)
            {
                latest = next!;
                next = null;
            }
            try
            {
                write(latest);
                return true;
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is SecurityException)
            {
                return false;
            }
        }

        void Report(Task<bool> job)
        {
            if (job.Exception != null) ErrorLog.Write(job.Exception.InnerException ?? job.Exception);
            var saved = job.Status == TaskStatus.RanToCompletion && job.Result;
            ui.BeginInvoke(new Action(() => Finished?.Invoke(saved)));
        }

        /// 적는 동안 화면에서 값을 또 바꿔도 섞이지 않게 따로 떼어 둔다. 듣는 이가 없어서 Apply를 불러도 적기만 한다.
        internal static Settings Copy(Settings from)
        {
            var copy = new Settings();
            foreach (var field in typeof(Settings).GetFields(BindingFlags.Instance | BindingFlags.Public))
            {
                field.SetValue(copy, field.GetValue(from));
            }
            copy.QuietApps = (string[])from.QuietApps.Clone();
            copy.Presets = Array.ConvertAll(from.Presets, item =>
            {
                if (item == null) return null;
                var result = new StylePreset();
                item.CopyTo(result);
                return result;
            });
            return copy;
        }

        public static string FilePath => Path.Combine(Settings.Folder, "settings.json");

        /// 담기가 꺼진 까닭이 사용자의 선택이 아니라 파일을 읽지 못해서인지. 읽지 못했다는 것을 Settings가 따로 알려 주지 않는다.
        public static bool WasUnreadable(Settings loaded, string path)
        {
            if (loaded.Collect || !File.Exists(path)) return false;
            try
            {
                // 지금 다시 읽어 보니 켜져 있다면 아까는 잠깐 읽지 못한 것이다.
                return new JavaScriptSerializer().Deserialize<Settings>(File.ReadAllText(path))?.Collect ?? true;
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is ArgumentException || e is InvalidOperationException)
            {
                return true;
            }
        }
    }
}
