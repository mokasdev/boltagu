using System;
using System.Collections.Generic;
using System.Windows;

namespace Boltagu
{
    /// 햄스터가 지금 하고 있는 일.
    public enum Mood
    {
        Idle,
        LookAround,
        Groom,
        Walk,
        Wheel,
        Stuff,
        Sing,
        Eat,
        Petted,
        Held,
        Fall,
        Land,
        Burrow,
        Sleep,
        Wake,

        // 혼자 있을 때의 잔재미
        Yawn,
        Stretch,
        /// 뒷발로 귀 뒤를 긁는다.
        Scratch,
        /// 두 발로 서서 킁킁거린다.
        Sniff,
        Sneeze,
        /// 볼에서 씨앗을 꺼내 세어 보고 다시 넣는다.
        Count,
        /// 납작하게 엎드려 쉰다. 끝이 정해져 있지 않다.
        Flop,
        /// 옆으로 데굴 구른다.
        Roll,
        /// 달리다 제 발에 걸려 넘어진다.
        Trip,
        Dance,
        Wave,

        // 일이 있을 때의 반응
        /// 두 손을 번쩍 든다.
        Cheer,
        /// 세게 흔들리거나 높이서 떨어진 뒤 눈이 뱅글뱅글 돈다.
        Dizzy,
        /// 오래 달린 뒤 헥헥거린다.
        Pant,

        // 쳇바퀴를 드나들 때
        /// 쳇바퀴에 폴짝 올라탄다.
        HopOn,
        HopOff,
        /// 갑자기 멈춘 쳇바퀴에 딸려 한 바퀴 돈다.
        Tumble,

        // 마우스로 만질 때. 길이가 없는 것은 만지는 동안 이어진다.
        /// 머리나 등을 쓰다듬는 손길에 기댄다.
        Nuzzle,
        /// 볼이나 턱을 긁어 주면 고개를 든다.
        ChinUp,
        Tickle,
        /// 볼을 잡혀 Pull 쪽으로 쭉 늘어난다.
        Pinch,
        /// 코를 눌렸다.
        Boop,
        /// 귀를 건드려 파르르 턴다.
        EarFlick,
        HighFive,
        Startle,
        /// 너무 귀찮게 해서 돌아앉는다.
        Sulk,
        /// 마우스에 들린 씨앗을 보며 조른다.
        Beg,
        /// 끌어온 것을 받아먹으려고 입을 크게 벌린다.
        Open,
        /// 볼이 꽉 차서 더는 못 먹는다.
        Full,
        /// 볼에 든 것을 모두 뱉는다.
        SpitOut,
        /// 부르는 소리를 듣고 고개를 번쩍 든다.
        Hear,
        Delivery,
    }

    /// 햄스터 몸에서 마우스가 닿은 곳. 앞을 볼 때 L은 화면 왼쪽이다.
    public enum BodyPart { None, Head, EarL, EarR, Nose, CheekL, CheekR, Chin, Belly, HandL, HandR, FootL, FootR, Back, Tail }

    /// 컴퓨터로 무엇을 하고 있는지.
    public enum Scene
    {
        Normal,
        /// 그림이나 영상 편집, 발표 준비처럼 눈과 마우스를 많이 쓰는 일. 구석에서 조용히 쉰다.
        Focus,
        /// 전체 화면 영상, 게임, 발표. 보이지 않게 한다.
        FullScreen,
    }

    /// 끝이 정해진 동작의 길이(초). 그림과 행동 로직이 함께 쓴다.
    public static class MoodTimes
    {
        /// 상황이 이어지는 동안 계속되는 동작은 null이다.
        public static double? Of(Mood mood)
        {
            switch (mood)
            {
                case Mood.Stuff: return 0.9;
                case Mood.Eat: return 3;
                case Mood.Land: return 0.4;
                case Mood.Burrow: return 1.6;
                case Mood.Wake: return 1;
                case Mood.Yawn: return 2.4;
                case Mood.Stretch: return 2.6;
                case Mood.Scratch: return 2.2;
                case Mood.Sniff: return 3;
                case Mood.Sneeze: return 1.6;
                case Mood.Count: return 4.5;
                case Mood.Roll: return 1.8;
                case Mood.Trip: return 1.5;
                case Mood.Dance: return 4;
                case Mood.Wave: return 1.8;
                case Mood.Cheer: return 1.4;
                case Mood.Dizzy: return 2.4;
                case Mood.Pant: return 2.6;
                case Mood.HopOn: return 0.55;
                case Mood.HopOff: return 0.6;
                case Mood.Tumble: return 1.5;
                case Mood.Boop: return 0.9;
                case Mood.EarFlick: return 0.7;
                case Mood.HighFive: return 1.4;
                case Mood.Startle: return 0.8;
                case Mood.Sulk: return 3.5;
                case Mood.Full: return 1.5;
                case Mood.SpitOut: return 1.6;
                case Mood.Hear: return 0.7;
                case Mood.Delivery: return 3;
                default: return null;
            }
        }
    }

    public enum Coat { Golden, Cream, Gray, Panda }
    public enum Expression { Natural, Smile, Wink, Sleepy }
    public enum Accessory { None, Hat, Ribbon, Glasses }
    public enum Personality { Balanced, Calm, Playful, Curious }

    /// 그림을 그리는 데 필요한 전부. 행동 로직이 채우고 그림은 읽기만 한다.
    public sealed class PetView
    {
        public Mood Mood = Mood.Idle;
        /// 지금 동작이 시작된 뒤 흐른 시간(초).
        public double MoodTime;
        /// 직전 동작과, 그 동작이 끝난 순간의 MoodTime. 자세를 부드럽게 잇는 데 쓴다.
        public Mood Before = Mood.Idle;
        public double BeforeTime;
        /// 같은 동작의 여러 모습 가운데 몇 번째인지. 0부터 2까지이고, 동작이 시작될 때 정해진다.
        public int Variant;
        public int BeforeVariant;
        /// 지친 정도, 0~1. 쳇바퀴를 오래 달리면 오르고 쉬면 내려간다.
        public double Tired;
        /// 계속 흐르는 시간(초). 숨쉬기나 깜빡임처럼 동작과 무관한 움직임에 쓴다.
        public double Clock;
        /// 1은 오른쪽, -1은 왼쪽. 돌아서는 동안 사이 값을 지난다.
        public double Facing = 1;
        /// 걷기나 쳇바퀴의 빠르기, 0~1.
        public double Speed;
        /// 쳇바퀴가 돈 각도(라디안). 계속 늘어난다.
        public double WheelAngle;
        /// 쳇바퀴가 보이는 정도, 0~1. 나타나고 사라질 때 사이 값을 지난다.
        public double WheelShown;
        /// 볼주머니가 찬 정도, 0~1.
        public double Cheeks;
        /// 지금 들리는 소리의 크기, 0~1.
        public double Loudness;
        /// 바라보는 방향, 각각 -1~1. y는 아래가 양수.
        public Vector Look;
        /// 들려 있거나 떨어질 때 몸이 기우는 정도, -1~1.
        public double Swing;
        /// 지금 마우스가 만지고 있는 곳과 그 세기, 0~1.
        public BodyPart Touched;
        public double Touch;
        /// 쓰다듬는 손길의 방향과 빠르기, 각각 -1~1. y는 아래가 양수.
        public Vector Stroke;
        /// 잡아당기는 방향과 거리. 그림 단위이고 y는 아래가 양수.
        public Vector Pull;
        public Coat Coat = Coat.Golden;
        public Expression Expression;
        public Accessory Accessory;
        internal PetView Snapshot() => (PetView)MemberwiseClone();
    }

    /// 한 프레임 동안 컴퓨터에서 일어난 일. 좌표는 모두 화면의 물리 픽셀이다.
    public struct SenseFrame
    {
        /// 이번 프레임에 감지한 키보드 입력 횟수. 어떤 키인지는 알 수 없다.
        public int Typed;
        /// 이번 프레임에 볼주머니로 들어온 개수.
        public int Copied;
        /// 스피커로 나가는 소리의 크기, 0~1. 녹음하지 않는다.
        public double Loudness;
        /// 마우스와 키보드를 마지막으로 쓴 뒤 흐른 시간(초).
        public double IdleSeconds;
        public Point Cursor;
        /// 전체 화면 프로그램이 앞에 있다.
        public bool Away;
        public Scene Scene;
        /// 바탕화면의 빈 곳을 오른쪽 단추로 눌렀으면 그 자리.
        public Point? Called;
    }

    public interface ISenses : IDisposable
    {
        SenseFrame Read();
    }

    /// 햄스터가 서는 바닥. 보통 작업표시줄 바로 위이고, 물리 픽셀이다.
    public struct Floor
    {
        public double Left, Right, Y;
        /// 이 모니터의 확대 비율. 1은 96dpi.
        public double Scale;
    }

    public enum PouchKind { Text, Image, Files }

    /// 볼주머니에 든 것 하나.
    public sealed class PouchItem
    {
        public PouchKind Kind;
        public DateTime At;
        public string Text = "";
        public bool Pinned { get; internal set; }
        public System.Windows.Media.Imaging.BitmapSource? Image;
        public IReadOnlyList<string> Files = Array.Empty<string>();
    }

    public interface IPouch
    {
        /// 새것이 앞에 온다.
        IReadOnlyList<PouchItem> Items { get; }
        /// 0~1.
        double Fullness { get; }
        event Action? Changed;
        /// 클립보드에 다시 올린다. 실패하면 false.
        bool Take(PouchItem item);
        System.Threading.Tasks.Task<bool> TakeAsync(PouchItem item);
        bool Put(IDataObject data);
        IDataObject? Package(PouchItem item);
        void Pin(PouchItem item, bool pinned);
        void Remove(PouchItem item);
        void Clear();
    }
}
