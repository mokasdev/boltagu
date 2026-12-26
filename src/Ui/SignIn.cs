using System;
using System.IO;
using System.Reflection;
using System.Security;
using Microsoft.Win32;

namespace Boltagu.Ui
{
    /// 컴퓨터를 켤 때 함께 시작하기. 따로 저장하지 않고 레지스트리에 적힌 그대로를 믿는다.
    internal static class SignIn
    {
        public const string Quiet = "--background";
        const string Name = "Boltagu";
        const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
        /// 작업 관리자의 시작 앱에서 끄면 Run 값은 남고 여기에만 표시된다.
        const string ApprovedKey = @"Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\Run";
        /// Windows는 이보다 긴 Run 값을 실행하지 않는다.
        const int LongestCommand = 260;

        internal static string ExePath => Assembly.GetExecutingAssembly().Location;

        public static string Command(string exe) => "\"" + exe + "\" " + Quiet;

        public static bool IsOurs(object? value, string exe)
        {
            return value is string text && string.Equals(text, Command(exe), StringComparison.OrdinalIgnoreCase);
        }

        /// 첫 바이트가 홀수면 꺼 둔 것이다.
        public static bool IsBlocked(object? approved) => approved is byte[] bytes && bytes.Length > 0 && (bytes[0] & 1) == 1;

        public static bool IsOn()
        {
            try
            {
                return IsOurs(Read(RunKey), ExePath) && !IsBlocked(Read(ApprovedKey));
            }
            catch (Exception e) when (IsRefusal(e))
            {
                return false;
            }
        }

        /// 되지 않았으면 까닭을 돌려준다.
        public static string? Set(bool on)
        {
            if (on && Command(ExePath).Length > LongestCommand)
            {
                return "볼따구가 든 폴더의 경로가 너무 길어서 켤 수 없어요. 더 짧은 경로로 옮긴 뒤 다시 켜 주세요.";
            }
            try
            {
                using (var key = Registry.CurrentUser.CreateSubKey(RunKey))
                {
                    if (on) key.SetValue(Name, Command(ExePath), RegistryValueKind.String);
                    else key.DeleteValue(Name, false);
                }
                if (on && IsBlocked(Read(ApprovedKey)))
                {
                    return "Windows에서 꺼 두어서 시작하지 못해요. 작업 관리자의 ‘시작 앱’에서 볼따구를 켜 주세요.";
                }
            }
            catch (Exception e) when (IsRefusal(e))
            {
                return "Windows가 막아서 바꾸지 못했어요. 회사나 학교에서 관리하는 컴퓨터라면 관리자에게 물어봐 주세요.";
            }
            return IsOn() == on ? null : "바꾼 내용이 남지 않았어요. 잠시 뒤에 다시 해 주세요.";
        }

        static object? Read(string path)
        {
            using (var key = Registry.CurrentUser.OpenSubKey(path))
            {
                return key?.GetValue(Name, null, RegistryValueOptions.DoNotExpandEnvironmentNames);
            }
        }

        static bool IsRefusal(Exception e) => e is UnauthorizedAccessException || e is SecurityException || e is IOException;
    }
}
