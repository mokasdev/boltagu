using System.Collections.Generic;

namespace Boltagu.Sense
{
    /// 키보드를 보지 않고 타이핑을 짐작한다.
    /// Windows가 알려 주는 마지막 입력 시각이 바뀌었는데 마우스가 그때 움직이지 않았다면 키보드였다.
    /// 시각은 모두 부팅 뒤 흐른 밀리초이고 49일마다 0으로 돌아가므로 뺄셈으로만 견준다.
    sealed class TypingGuess
    {
        /// 같은 입력인데도 두 기록의 시각이 이만큼은 어긋날 수 있다.
        public const int Tolerance = 32;
        /// 마우스 소식이 늦게 올 수 있어 이만큼 기다린 뒤에 결론을 낸다.
        public const int Patience = 60;

        struct Unexplained
        {
            public uint Time;
            public uint SeenAt;
        }

        readonly object gate = new object();
        readonly List<Unexplained> waiting = new List<Unexplained>();
        bool pointerSeen;
        uint pointerFrom, pointerTo;
        bool started;
        uint lastInput;
        bool wasBlind;
        uint blindUntil;

        /// 마우스나 터치 입력이 있었다. 다른 스레드에서 불러도 된다.
        public void Pointer(uint time)
        {
            lock (gate)
            {
                // 끊이지 않은 움직임은 한 구간으로 잇는다. 마지막 순간만 기억하면 UI가 잠깐 밀렸을 때 놓친다.
                var joined = ByPointer(time);
                if (!joined || Minus(time, pointerFrom) < 0) pointerFrom = time;
                if (!joined || Minus(time, pointerTo) > 0) pointerTo = time;
                pointerSeen = true;
                waiting.RemoveAll(w => ByPointer(w.Time));
            }
        }

        /// blind는 관리자 권한 창이 앞에 있어 마우스 소식이 오지 않는 동안 true다.
        /// 그때는 마우스와 키보드를 가릴 수 없으므로 아무것도 세지 않는다.
        public int Observe(uint now, uint input, bool blind)
        {
            lock (gate)
            {
                var changed = started && input != lastInput;
                // 시각이 뒤로 가는 일도 있다고 문서에 나온다. 새 입력이 아니다.
                var forward = changed && Minus(input, lastInput) > 0;
                started = true;
                lastInput = input;

                if (blind)
                {
                    waiting.Clear();
                    wasBlind = true;
                    blindUntil = now;
                    return 0;
                }
                // 관리자 창을 떠나게 만든 클릭 자체도 소식이 오지 않는다.
                if (wasBlind && Minus(now, blindUntil) > Patience + Tolerance) wasBlind = false;
                if (forward && !wasBlind && !ByPointer(input))
                {
                    waiting.Add(new Unexplained { Time = input, SeenAt = now });
                }
                return waiting.RemoveAll(w => Minus(now, w.SeenAt) >= Patience);
            }
        }

        bool ByPointer(uint time)
        {
            return pointerSeen && Minus(time, pointerFrom) >= -Tolerance && Minus(time, pointerTo) <= Tolerance;
        }

        static int Minus(uint a, uint b)
        {
            return unchecked((int)(a - b));
        }
    }
}
