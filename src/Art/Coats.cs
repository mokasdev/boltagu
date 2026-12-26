using System;
using System.Collections.Generic;

namespace Boltagu.Art
{
    /// 털옷 하나의 색. 화면 색(sRGB)으로 적고 셰이더에는 선형 색으로 넘긴다.
    sealed class Coloring
    {
        readonly int main, light, mark, markLine, patch, skin, lid;
        readonly double patches, eyePatches;

        Coloring(int main, int light, int mark, int markLine, int patch, double patches, double eyePatches, int skin, int lid)
        {
            this.main = main;
            this.light = light;
            this.mark = mark;
            this.markLine = markLine;
            this.patch = patch;
            this.patches = patches;
            this.eyePatches = eyePatches;
            this.skin = skin;
            this.lid = lid;
        }

        static readonly Coloring Golden = new Coloring(0xF6A441, 0xFFF3E0, 0x8A4B22, 0xFFE2AE, 0xE08A30, 0.7, 0, 0xFFA9A6, 0x4A2414);
        static readonly Coloring Cream = new Coloring(0xFBDDB0, 0xFFF9EE, 0xC07F48, 0xFFF0D2, 0xF0C28C, 0.7, 0, 0xFFB3AE, 0x5A3222);
        static readonly Coloring Gray = new Coloring(0x9DA9C2, 0xF7F7FC, 0x4B5470, 0xDCE4F5, 0x7F8CAA, 0.8, 0, 0xFFAFB4, 0x2C2A3C);
        static readonly Coloring Panda = new Coloring(0xFFF8EF, 0xFFFDF8, 0x4A4048, 0xFFF3E4, 0x4C424C, 1, 1, 0xFFA9AC, 0x2A2026);

        public static Coloring Of(Coat coat)
        {
            switch (coat)
            {
                case Coat.Cream: return Cream;
                case Coat.Gray: return Gray;
                case Coat.Panda: return Panda;
                default: return Golden;
            }
        }

        public void Pack(List<float> to)
        {
            Add(to, main, 0);
            Add(to, light, eyePatches);
            Add(to, mark, 0);
            Add(to, markLine, 0);
            Add(to, patch, patches);
            Add(to, skin, 0);
            Add(to, lid, 0);
        }

        static void Add(List<float> to, int color, double w)
        {
            to.Add(Linear(color >> 16));
            to.Add(Linear(color >> 8));
            to.Add(Linear(color));
            to.Add((float)w);
        }

        static float Linear(int channel) => (float)Math.Pow((channel & 255) / 255.0, 2.2);
    }
}
