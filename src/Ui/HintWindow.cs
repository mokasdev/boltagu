using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;

namespace Boltagu.Ui
{
    /// 볼따구가 먼저 건네는 말. 하던 일을 막지 않도록 초점을 가져가지 않는다.
    internal sealed class HintWindow : BubbleWindow
    {
        readonly StackPanel body = new StackPanel { Width = 280, Margin = new Thickness(20, 16, 20, 16) };
        readonly DispatcherTimer rest = new DispatcherTimer { Interval = TimeSpan.FromSeconds(25) };

        HintWindow(string title, string words) : base(title, 400)
        {
            body.Children.Add(Look.Words(title, 15, bold: true));
            var more = Look.Words(words, soft: true);
            more.Margin = new Thickness(0, 4, 0, 0);
            body.Children.Add(more);
            Fill(body, scroll: true);

            rest.Tick += (s, e) => Leave(false);
            Closed += (s, e) => rest.Stop();
        }

        /// 처음 켰을 때 한 번만 나오는 인사. 답하기 전에는 담지 않으므로 스스로 닫지 않는다.
        public static HintWindow Greeting(Action collect)
        {
            var hint = new HintWindow("안녕하세요, 볼따구예요!",
                "복사한 글, 그림, 파일을 볼에 넣어 뒀다가 꺼내 드릴까요?\n담은 것은 이 PC의 메모리에만 있고, 설정에서 언제든 바꿀 수 있어요.");
            var tips = new StackPanel { Margin = new Thickness(0, 10, 0, 0) };
            tips.Children.Add(Tip("살짝 멈추고", "몸을 누르면 볼주머니가 열려요"));
            tips.Children.Add(Tip("끌면", "다른 자리로 옮겨 가요"));
            tips.Children.Add(Tip("오른쪽 단추", "메뉴가 나와요"));
            hint.body.Children.Add(tips);
            var line = new WrapPanel { HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 12, 0, 0) };
            line.Children.Add(hint.MakeButton("담지 않을게요", "Flat", null));
            line.Children.Add(hint.MakeButton("담아 주세요", "Main", collect));
            hint.body.Children.Add(line);
            return hint;
        }

        public static HintWindow Message(string title, string words)
        {
            var hint = new HintWindow(title, words);
            hint.AddButtons(null);
            hint.rest.Start();
            return hint;
        }

        public static HintWindow Update(Version version, bool auto, Action install)
        {
            var hint = new HintWindow($"새 버전 {version}이 도착했어요",
                "지금 설치하면 볼따구가 다시 시작되고 볼주머니는 비워져요. 설정은 유지돼요.\n" +
                (auto ? "미루면 다음 실행 때 설치해요." : "나중에 트레이에서 설치할 수 있어요."));
            var line = new WrapPanel { HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 12, 0, 0) };
            line.Children.Add(hint.MakeButton("나중에", "Flat", null));
            line.Children.Add(hint.MakeButton("지금 설치", "Main", install));
            hint.body.Children.Add(line);
            hint.rest.Start();
            return hint;
        }

        public static HintWindow Play() => Message("이렇게 놀아 주세요",
            "마우스를 잠시 올려 두면 만질 수 있어요.\n\n" +
            "머리를 왔다 갔다 하면 쓰다듬고, 배를 문지르면 간지러워해요.\n" +
            "코와 귀를 톡 눌러 보세요. 앞발을 누르면 하이파이브를 해요.\n" +
            "볼을 잠깐 누른 뒤 살살 당겨 보세요. 더 멀리 끌면 들어 올려요.\n" +
            "두 번 누르거나 휠을 굴리면 재주를 부려요.\n" +
            "글, 파일, 그림을 몸 위에 잠깐 멈췄다 놓으면 볼에 담아요.\n" +
            "바탕화면 빈 곳을 오른쪽 클릭하면 달려와요.");

        /// 담기가 꺼진 까닭을 알린다. 한 번만 나오므로 읽을 때까지 스스로 닫지 않는다.
        public static HintWindow LostSettings(Action openSettings)
        {
            var hint = new HintWindow(
                "설정을 읽지 못했어요",
                "담기를 꺼 두셨는지 알 수 없어서, 지금은 복사한 것을 담지 않고 있어요.\n설정에서 ‘복사한 것 볼에 담기’를 켜면 다시 담아 둘게요.");
            hint.AddButtons(openSettings);
            return hint;
        }

        public static HintWindow NotSaved()
        {
            var hint = new HintWindow("설정을 저장하지 못했어요", "디스크에 빈 공간이 있는지 확인해 주세요. 지금 바꾼 내용은 볼따구를 끄면 사라져요.");
            hint.AddButtons(null);
            hint.rest.Start();
            return hint;
        }

        void AddButtons(Action? openSettings)
        {
            var line = new WrapPanel { HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 12, 0, 0) };
            if (openSettings != null)
            {
                line.Children.Add(MakeButton("알겠어요", "Flat", null));
                line.Children.Add(MakeButton("설정 열기", "Main", openSettings));
            }
            else
            {
                line.Children.Add(MakeButton("알겠어요", "Main", null));
            }
            body.Children.Add(line);
        }

        Button MakeButton(string name, string style, Action? action)
        {
            var button = new Button { Content = name, Style = Look.Style(style), Margin = new Thickness(6, 0, 0, 0) };
            button.Click += (s, e) =>
            {
                Leave(false);
                action?.Invoke();
            };
            return button;
        }

        static FrameworkElement Tip(string what, string then)
        {
            var name = Look.Words(what, bold: true);
            name.Width = 84;
            var line = new DockPanel { Margin = new Thickness(0, 2, 0, 2) };
            line.Children.Add(name);
            line.Children.Add(Look.Words(then));
            return line;
        }
    }
}
