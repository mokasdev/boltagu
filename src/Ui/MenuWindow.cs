using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace Boltagu.Ui
{
    /// 트레이 아이콘과 햄스터가 함께 쓰는 메뉴.
    internal sealed class MenuWindow : BubbleWindow
    {
        readonly StackPanel rows = new StackPanel { MinWidth = 170, Margin = new Thickness(7) };

        public MenuWindow() : base("볼따구 메뉴", 400)
        {
            KeyboardNavigation.SetTabNavigation(rows, KeyboardNavigationMode.Cycle);
            Fill(rows, scroll: true);
        }

        /// opens는 다른 창을 여는 일이라 쓰던 프로그램으로 초점을 돌려주지 않는다.
        public MenuWindow Add(string name, Action action, bool opens = false)
        {
            var row = new Button { Content = name, Style = Look.Style("MenuRow") };
            row.Click += (s, e) =>
            {
                Leave(!opens);
                action();
            };
            rows.Children.Add(row);
            return this;
        }

        public MenuWindow AddLine()
        {
            rows.Children.Add(new Border { Height = 1, Background = Look.Line, Margin = new Thickness(12, 5, 12, 5) });
            return this;
        }

        protected override void OnActivated(EventArgs e)
        {
            base.OnActivated(e);
            // 마우스로 열었을 때 첫 줄에 테두리가 보이지 않게 줄이 아니라 묶음에 초점을 둔다.
            rows.Focusable = true;
            rows.FocusVisualStyle = null;
            rows.Focus();
        }

        protected override void OnPreviewKeyDown(KeyEventArgs e)
        {
            base.OnPreviewKeyDown(e);
            if (e.Handled || e.Key != Key.Down && e.Key != Key.Up) return;
            e.Handled = true;
            var buttons = rows.Children.OfType<Button>().ToList();
            var at = buttons.FindIndex(b => b.IsKeyboardFocused);
            var next = e.Key == Key.Down ? at + 1 : at <= 0 ? buttons.Count - 1 : at - 1;
            buttons[next % buttons.Count].Focus();
        }
    }
}
