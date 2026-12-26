namespace Boltagu.Life
{
    /// 들리는 소리가 음악처럼 이어지는지, 알림음처럼 금방 끝나는지 가린다.
    sealed class Ear
    {
        const double Audible = 0.015;
        /// 박자 사이의 짧은 틈은 소리가 이어진 것으로 본다.
        const double BeatGap = 0.4;
        const double Convinced = 3;
        const double Patience = 4;

        double heard;
        double silence = double.MaxValue;

        /// 음악이 나오고 있다.
        public bool Music { get; private set; }

        /// 방금까지 무슨 소리든 났다.
        public bool Busy => silence < 1;

        /// 그림에 쓰는 부드러운 크기, 0~1.
        public double Loudness { get; private set; }

        public void Hear(double loudness, double dt)
        {
            var rate = loudness > Loudness ? 20 : 6;
            Loudness = Ease.Unit(Ease.Toward(Loudness, loudness, rate, dt));

            if (loudness > Audible) silence = 0;
            else silence += dt;

            if (Music)
            {
                if (silence < Patience) return;
                Music = false;
                heard = 0;
                return;
            }

            heard += silence < BeatGap ? dt : -dt;
            heard = Ease.Clamp(heard, 0, Convinced);
            Music = heard >= Convinced;
        }
    }
}
