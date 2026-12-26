namespace Boltagu.Sense
{
    /// 새 복사를 언제 읽을지 정한다. 돌려주는 값은 다음에 볼 때까지 기다릴 밀리초다.
    sealed class CopyWait
    {
        /// 복사한 프로그램이 다 쓰고 나갈 틈을 준다. 나눠 써서 알림이 여러 번 와도 한 번만 읽게 된다.
        public const uint SettleMs = 80;
        public const uint RetryMs = 100;
        public const uint SlowRetryMs = 500;
        const int QuickTries = 12;

        uint expected;
        int tries;

        public uint Changed(uint stamp)
        {
            expected = stamp;
            tries = 0;
            return SettleMs;
        }

        /// 다른 프로그램이 잡고 있다. 놓을 때까지 포기하지 않되, 오래 걸리면 드문드문 본다.
        public uint Blocked()
        {
            if (tries < QuickTries) tries++;
            return tries < QuickTries ? RetryMs : SlowRetryMs;
        }

        /// 열고 보니 기다리던 그 내용이면 true. 그새 바뀌었으면 새 내용이 자리 잡기를 다시 기다려야 한다.
        public bool StillThere(uint stamp)
        {
            if (stamp == expected) return true;
            Changed(stamp);
            return false;
        }
    }
}
