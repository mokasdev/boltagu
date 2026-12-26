// 색과 빛. 계산은 모두 선형 색으로 하고 마지막에 화면 색으로 바꾼다.

static const float3 Sun = float3(-0.46, 0.70, 0.546);

float Hash(float3 i)
{
    return frac(sin(dot(i, float3(127.1, 311.7, 74.7))) * 43758.547);
}

float Noise(float3 p)
{
    float3 i = floor(p);
    float3 f = p - i;
    f = f * f * (3 - 2 * f);
    float2 o = float2(0, 1);
    float4 low = float4(Hash(i), Hash(i + o.yxx), Hash(i + o.xyx), Hash(i + o.yyx));
    float4 high = float4(Hash(i + o.xxy), Hash(i + o.yxy), Hash(i + o.xyy), Hash(i + 1));
    float4 z = lerp(low, high, f.z);
    float2 y = lerp(z.xy, z.zw, f.y);
    return lerp(y.x, y.y, f.x);
}

// 값이 0보다 작은 쪽을 너비 w로 부드럽게 채운다.
float Fill(float d, float w)
{
    return smoothstep(w, -w, d);
}

float3 EyeSpace(float3 q, float4 eye, float side)
{
    float3 e = q - eye.xyz;
    return float3(e.x * 0.90 - e.z * 0.436 * side, e.y, e.x * 0.436 * side + e.z * 0.90);
}

// 볼 안에서 살갗을 미는 씨앗 넷: 볼 가운데서 본 방향과 기운 각도.
// 나란히 둘이 놓이면 볼이 또 하나의 얼굴처럼 보이므로 비스듬히 쌓는다.
static const float4 Kernel[4] =
{
    float4(0.550, 0.500, 0.669, 0.7),
    float4(0.930, -0.020, 0.367, 0.5),
    float4(0.620, -0.620, 0.481, 0.8),
    float4(0.750, 0.200, -0.630, 0.6),
};

float Seeds(float3 q)
{
    float side = q.x > 0 ? 1 : -1;
    float full = q.x > 0 ? CheekR.w : CheekL.w;
    if (full < 0.05) return 0;
    float3 dir = q.x > 0 ? (q - CheekR.xyz) / CheekRSize.xyz : (q - CheekL.xyz) / CheekLSize.xyz;
    dir.x *= side;
    dir = normalize(dir);

    float bump = 0;
    [unroll]
    for (int i = 0; i < 4; i++)
    {
        float3 at = Kernel[i].xyz;
        float2 cs;
        sincos(Kernel[i].w, cs.x, cs.y);
        float3 flat01 = normalize(cross(float3(0, 1, 0), at));
        float3 along = cross(at, flat01) * cs.y + flat01 * cs.x;
        float3 across = cross(along, at);
        float3 off = dir - at;
        float2 f = float2(dot(off, across), dot(off, along)) / float2(0.27, 0.47);
        f.x /= 1 - 0.38 * clamp(f.y, -1, 1);
        bump = max(bump, smoothstep(1.15, 0.35, length(f)) * step(0, dot(dir, at)));
    }
    return bump * full * smoothstep(0.05, 0.5, full);
}
struct Probe
{
    Parts at;
    float3 n;
    float crease;           // 이웃한 살이 빛을 가리고 남은 정도
    float sun;              // 해가 드는 정도
};

// 한 점에서 부위, 방향, 주름의 그늘, 그림자를 차례로 잰다.
// Map을 부르는 곳이 늘면 셰이더 컴파일이 몇 배로 느려져서 한 고리 안에 모아 둔다.
Probe Feel(float3 p)
{
    Probe o;
    o.at = (Parts)0;
    o.n = 0;
    o.crease = 1;
    o.sun = 1;
    float e = max(0.3, Screen.x * 0.5);
    float away = 2;
    float t = 2.5;
    int last = Screen.w > 0.5 ? 17 : 12;

    [loop]
    for (int i = 0; i < last; i++)
    {
        float3 to = 0;
        if (i > 7) to = o.n * 1.2 + Sun * t;
        else if (i > 4) to = o.n * away;
        else if (i > 0) to = (float3(((i + 2) >> 1) & 1, ((i - 1) >> 1) & 1, (i - 1) & 1) * 2 - 1) * e;

        float d = Map(p + to);
        if (i == 0)
        {
            o.at = part;
            // 바퀴는 햄스터에 그늘을 드리우지 않는다. 바퀴를 건너뛴 픽셀과 이어지고 계산도 준다.
            onWheel = part.wheel < min(part.head, min(part.body, min(part.limb, part.bare)));
        }
        else if (i < 5)
        {
            if (part.head < 2 && part.head < part.eye) d -= Seeds(part.q) * 2.1 * smoothstep(2, 0, part.head);
            o.n += to * d;
            if (i == 4) o.n = normalize(o.n);
        }
        else if (i < 8)
        {
            o.crease -= max(0, away - d) * 0.35 / away;
            away *= 2.4;
        }
        else
        {
            o.sun = min(o.sun, 0.5 + 3.2 * d / t);
            if (o.sun < 0.02 || dot(o.n, Sun) < -0.2) break;
            t += clamp(d, 2.5, 11);
        }
    }
    o.crease = saturate(o.crease);
    o.sun = smoothstep(0, 1, o.sun);
    return o;
}
float3 Grain(float3 at, float3 color)
{
    if (Screen.w < 0.5) return color;
    float fine = Noise(at * float3(1.15, 0.42, 1.15));
    float soft = Noise(at * float3(0.34, 0.16, 0.34) + 9);
    float show = saturate(1.9 - Screen.x);
    return color * (1 + ((fine - 0.5) * 0.20 * show + (soft - 0.5) * 0.13) * (1 - 0.55 * color.b));
}

float SeedShape(float2 p, float2 size)
{
    float v = clamp(p.y / size.y, -1, 1);
    float half = size.x * sqrt(saturate(1 - v * v)) * (1 - 0.45 * v);
    float side = abs(p.x) - half;
    float end = abs(p.y) - size.y;
    return max(side * 0.8, end);
}

// 털옷의 색. 머리와 몸은 저마다의 좌표로 무늬를 입힌다.
float3 HeadColor(float3 q, float aa)
{
    float rough = (Noise(q * 0.55) - 0.5) * 3;
    float3 color = Coat.rgb;

    // 주둥이와 두 볼의 밝은 털.
    float2 face = float2(q.x, q.y + 12);
    float mask = (length(face / float2(16, 14)) - 1) * 14;
    float3 cheek = float3(abs(q.x) - CheekR.x - 2, q.y - CheekR.y + 3, q.z - CheekR.z - 6);
    mask = Melt(mask, (length(cheek / (CheekRSize.xyz + float3(3, -1, 0))) - 1) * 16, 10);
    mask = max(mask, q.y - CheekR.y - 7 + 0.004 * q.x * q.x);
    mask += max(0, 2 - q.z) * 0.5;
    color = lerp(color, Light.rgb, Fill(mask + rough, 4));

    float2 eye = float2(abs(q.x) - EyeR.x, q.y - EyeR.y);
    float ring = length(eye / (EyeSize.xy + 3.2)) - 1;
    color = lerp(color, Light.rgb, Fill(ring, 0.25) * 0.75 * (1 - Light.w) * step(0, q.z));
    float2 droop = float2(eye.x * 0.86 + eye.y * 0.5 - 0.5, -eye.x * 0.5 + eye.y * 0.86 + 1.5);
    float spot = (length(droop / float2(11, 14)) - 1) * 12;
    color = lerp(color, Patch.rgb, Fill(spot + rough * 0.5, 1.6) * Light.w * step(0, q.z));

    // 이마의 해바라기씨.
    float2 brow = float2(q.x, atan2(q.y, max(q.z, 0.1)) * 33 - 21.5);
    if (q.z > 0 && abs(brow.x) < 9 && abs(brow.y) < 12)
    {
        float2 size = float2(5.4, 9.2);
        float seed = SeedShape(brow, size);
        float2 inner = float2(brow.x / (1 - 0.4 * brow.y / size.y), brow.y);
        float lines = abs(abs(inner.x) - 2.1) - 0.55;
        lines = max(lines, abs(brow.y) - 6.5);
        float3 mark = lerp(Mark.rgb, MarkLine.rgb, Fill(lines, max(aa, 0.45)) * 0.9);
        color = lerp(color, mark, Fill(seed, max(aa, 0.6)));
    }

    float full = q.x > 0 ? CheekR.w : CheekL.w;
    float3 pouch = q.x > 0 ? (q - CheekR.xyz) / CheekRSize.xyz : (q - CheekL.xyz) / CheekLSize.xyz;
    float stretch = full * smoothstep(1.5, 0.7, length(pouch));
    color = lerp(color, lerp(color, Skin.rgb, 0.4), stretch * 0.45);
    float2 warm = float2(abs(q.x) - (EyeR.x + 9 + full * 9), q.y - EyeR.y + 14);
    float blush = exp(-dot(warm, warm) / (46 + 60 * full)) * smoothstep(-4, 12, q.z);
    color = lerp(color, float3(1.0, 0.27, 0.27), blush * Gaze.z);
    return color;
}

float3 BodyColor(float3 b)
{
    float rough = (Noise(b * 0.5 + 4) - 0.5) * 4;
    float2 front = float2(b.x / 24, (b.y - 2) / 38);
    float mask = (length(front) - 1) * 24 + max(0, 12 - b.z) * 1.2;
    return lerp(Coat.rgb, Light.rgb, Fill(mask + rough, 3.5));
}

struct Skinned
{
    float3 color;
    float gloss;            // 반짝임의 세기
    float tight;            // 반짝임의 날카로움
    float fuzz;             // 벨벳 같은 가장자리
    float3 glow;            // 빛과 무관하게 더해지는 색
};

void Face(float3 q, float aa, inout Skinned s)
{
    if (q.z < Skull.z * 0.6 || abs(q.x) > 11) return;

    // 입: 코에서 내려온 금과 ω 모양.
    float2 m = float2(abs(q.x), q.y - Mouth.w);
    float smile = Mouth.y;
    float2 curl = m - float2(3.7, 0);
    float arc = abs(length(curl) - 3.7);
    float over = curl.y - smile * curl.x * 0.35;
    arc = over < 0.3 ? arc : length(m - float2(7.4, 0.3 + smile));
    float cut = max(abs(q.x), max(-m.y, m.y - (Nose.y - Mouth.w) + 2));
    float ink = min(arc, cut) - 0.48;

    if (Mouth.x > 0.01)
    {
        float2 size = float2(4.2 + 1.8 * Mouth.x, 1.5 + 6.5 * Mouth.x);
        float2 o = float2(q.x, m.y + 1.6 + size.y * 0.75);
        float hole = (length(o / size) - 1) * min(size.x, size.y);
        float in01 = Fill(hole, aa);
        float3 inside = lerp(float3(0.20, 0.018, 0.03), float3(0.85, 0.16, 0.20), Fill(length((o + float2(0, size.y * 0.75)) / size) - 0.85, 0.12));
        s.color = lerp(s.color, inside, in01);
        s.fuzz *= 1 - in01;
    }
    float teeth = max(abs(abs(q.x) - 1.25) - 1.1, abs(m.y + 2.2 + Mouth.z * 1.2) - 0.6 - 1.5 * Mouth.z);
    s.color = lerp(s.color, 0.95, Fill(teeth, aa) * saturate(Mouth.z * 4));
    float line01 = Fill(ink, aa) * 0.69;
    s.color = lerp(s.color, LidInk.rgb, line01);
}

// 눈알과 눈꺼풀. 감으면 같은 모양이 털로 덮이고 속눈썹 금만 남는다.
void Eye(float3 q, float3 n, float aa, inout Skinned s, float cover)
{
    float side = q.x > 0 ? 1 : -1;
    float4 eye = q.x > 0 ? EyeR : EyeL;
    float3 e = EyeSpace(q, eye, side);
    float2 u = e.xy / EyeSize.xy;
    float open = eye.w;

    float rest = -0.12 + EyeSize.w * (u.x * u.x - 0.45);
    // 졸린 눈은 위에서 덮이고 웃는 눈은 아래에서 올라온다.
    float merry = saturate(0.5 - EyeSize.w * 2.5);
    float arch = 5 * open * (1 - open) * (0.35 - u.x * u.x);
    float top = lerp(rest, 1.4, saturate(open * lerp(1, 2.2, merry))) + arch * (1 - merry);
    float bottom = lerp(rest, -1.4, saturate(open * lerp(2.2, 1, merry))) + arch * merry;
    float px = aa / EyeSize.y;
    float shown = Fill(u.y - top, px) * Fill(bottom - u.y, px);

    float3 r = float3(2 * n.z * n.xy, 2 * n.z * n.z - 1);
    float soft = clamp(2.2 * Screen.x / EyeSize.x, 0.05, 0.5);
    float3 big = normalize(float3(-0.40 - 0.10 * Gaze.x, 0.55 + 0.08 * Gaze.y, 0.73));
    float3 small = normalize(float3(0.55, -0.35, 0.76));
    float core = 0.86 + 0.07 * Gaze.w;
    float shine = smoothstep(core - soft * 0.4, core + soft * 0.4, dot(r, big));
    shine = max(shine, 0.75 * (1 - Gaze.w) * smoothstep(0.955 - soft * 0.25, 0.955 + soft * 0.25, dot(r, small)));

    shine *= smoothstep(0.96, 0.80, length(u));

    // 아래쪽에 고이는 갈색 빛이 눈을 맑아 보이게 한다.
    float2 pool = u - float2(0.18 * Gaze.x, -0.62 - 0.12 * Gaze.y);
    float deep = smoothstep(1.0, 0.0, length(pool * float2(0.85, 1.1)));
    float3 ball = lerp(float3(0.012, 0.007, 0.010), float3(0.23, 0.085, 0.045), deep * 0.9 * (1 - Gaze.w));
    if (Daze.x > 0)
    {
        float spiral = cos(14 * length(u) + atan2(u.y, u.x) * side - Daze.y);
        ball = lerp(ball, lerp(LidInk.rgb, Light.rgb, smoothstep(-0.6, 0.15, spiral)), Daze.x);
        shine *= 1 - Daze.x;
    }

    float lash = max(Fill(abs(u.y - top) * EyeSize.y - 0.85, aa) * saturate(2 - 2 * merry), Fill(abs(u.y - bottom) * EyeSize.y - 0.85, aa) * saturate(2 * merry));
    lash *= saturate((1 - open) * 4) * smoothstep(1.12, 0.9, abs(u.x));
    // 눈가가 검으면 감은 금을 밝게 그려야 보인다.
    float3 lid = lerp(s.color, lerp(LidInk.rgb, float3(0.80, 0.50, 0.46), Light.w), lash * 0.92);
    s.color = lerp(s.color, lerp(lid, ball, shown), cover);
    s.gloss = lerp(s.gloss, 0.12 * shown, cover);
    s.fuzz *= 1 - cover * shown;
    s.glow += shine * shown * cover * float3(1.0, 0.99, 0.97);
}

float3 HeapColor(float3 p, inout float3 n)
{
    // 얇은 톱밥이 겹겹이 얹힌 모양: 칸마다 놓인 조각 가운데 가장 위에 있는 것을 고른다.
    float3 w = World(p) - Heap.xyz;
    float2 at = float2(atan2(w.x, w.z + 20) * 34, w.y * 1.25 + length(w.xz) * 0.35) / 7.0;
    float2 home = floor(at);
    float best = -1;
    float edge = 1;
    float2 tilt = 0;
    [unroll]
    for (int i = 0; i < 9; i++)
    {
        float2 cell = home + float2(i % 3, i / 3) - 1;
        float h = Hash(float3(cell, 1));
        float a = Hash(float3(cell, 2)) * Turn;
        float2 c = at - cell - 0.5 - 0.5 * (float2(Hash(float3(cell, 5)), Hash(float3(cell, 6))) - 0.5);
        float2 cs;
        sincos(a, cs.x, cs.y);
        c = float2(c.x * cs.y + c.y * cs.x, c.y * cs.y - c.x * cs.x);
        c.y += c.x * c.x * 0.35;
        float d = length(max(abs(c) - float2(0.62, 0.20), 0)) - 0.16;
        if (d < 0 && h > best)
        {
            best = h;
            edge = saturate(-d / 0.16);
            tilt = float2(cs.x, cs.y) * c.y * 1.6;
        }
    }
    float tone = best < 0 ? 0 : best;
    n = normalize(n + float3(tilt, 0) * 0.55);
    float3 color = lerp(float3(0.66, 0.36, 0.14), float3(1.0, 0.76, 0.42), tone);
    color *= best < 0 ? 0.55 : lerp(0.72, 1.0, edge);
    return color;
}

float3 WheelColor(float3 p, out float gloss)
{
    float3 w = Local(WheelRow, p) / WheelSize.w;
    float ring = length(w.xy) - WheelSize.x;
    float side = abs(w.z) - WheelSize.y;
    float rim = length(float2(ring, side)) - 3.1;
    gloss = 0.10;
    if (length(float3(w.xy, w.z + WheelSize.y)) < 11) return float3(1.0, 0.30, 0.26);
    if (rim < 0.4)
    {
        gloss = 0.45;
        return float3(0.23, 0.66, 0.60);
    }
    if (w.z + WheelSize.y < -2.4 || w.y < WheelFoot.y + 4)
    {
        gloss = 0.3;
        return float3(0.95, 0.80, 0.60);
    }
    float2 rib = Fold(w.xy, WheelSize.z, 22) - float2(WheelSize.x - 1, 0);
    float wood = Noise(float3(w.z * 0.12, atan2(w.y, w.x) * 40, 3));
    float3 color = lerp(float3(0.90, 0.62, 0.34), float3(1.0, 0.76, 0.47), wood);
    return color * (length(rib) < 2.3 ? 1.0 : 0.80);
}

// 맞닿은 두 물체 가운데 top이 이 픽셀을 덮는 정도. 앞에 놓인 물체의 가장자리가 한 픽셀에 걸쳐 풀린다.
float Over(float top, float rest)
{
    return saturate(1 - max(top - max(rest, 0), 0) / Screen.x);
}

// 발가락 사이의 금.
float Toes(float3 p, float aa)
{
    float mark = 0;
    [unroll]
    for (int i = 0; i < 8; i += 2)
    {
        float3 off = p - Bare[i + 1].xyz;
        if (dot(off, off) > 2.2 * Bare[i + 1].w * Bare[i + 1].w) continue;
        float3 ahead = normalize(Bare[i + 1].xyz - Bare[i].xyz);
        float4 across = Across[i >> 1];
        float side = abs(abs(dot(off, across.xyz)) - Bare[i + 1].w * (0.29 + 0.11 * across.w)) - 0.28;
        mark = max(mark, Fill(side, aa + 0.15) * smoothstep(0.35, 0.75, dot(off, ahead) / Bare[i + 1].w));
    }
    return mark;
}

float3 Paint(float3 p)
{
    AimAround();
    Probe felt = Feel(p);
    Parts at = felt.at;
    float aa = Screen.x * 0.75;
    float3 n = felt.n;
    float3 bend = n;

    Skinned s;
    s.gloss = 0;
    s.tight = 30;
    s.fuzz = 1;
    s.glow = 0;

    float fur = min(at.head, min(at.body, at.limb));
    float headness = saturate(0.5 + (at.body - at.head) / 9);
    float3 body = at.body < 25 ? BodyColor(at.b) : Coat.rgb;
    s.color = lerp(body, HeadColor(at.q, aa), headness);
    float trunk = min(at.head, at.body);
    float limb = saturate(0.5 + (trunk - at.limb) / 2.5);
    s.color = lerp(s.color, lerp(Coat.rgb, Patch.rgb, Light.w), limb);
    s.color = Grain(headness > 0.5 ? at.q : at.b, s.color);

    s.color = lerp(s.color, lerp(Coat.rgb, Mark.rgb, 0.38), smoothstep(1.4, 0.2, at.hair));
    if (at.head < 1.5) Face(at.q, aa, s);
    float bump = at.head < 1.5 ? Seeds(at.q) : 0;
    s.color *= 1 - 0.42 * bump * (1 - bump);

    // 귀 안쪽은 살이 얇아 빛이 비친다.
    if (at.q.y > 14 && at.head < 1)
    {
        int side = at.q.x > 0 ? 3 : 0;
        float4 p4 = float4(p, 1);
        float3 e = float3(dot(EarRow[side], p4), dot(EarRow[side + 1], p4), dot(EarRow[side + 2], p4));
        // 귀가 접히면 머리 위의 점도 귀의 테두리 안에 들어오므로 귀 자체인지 확인한다.
        float thin = step(Egg(e, EarSize.xyz), 0.9);
        float whole = Fill((length(e.xy / EarSize.xy) - 1.03) * EarSize.x, 1.5) * thin;
        s.color = lerp(s.color, Patch.rgb, whole * Patch.w);
        float inner = Fill((length(e.xy / EarSize.xy + float2(0, 0.06)) - 0.70) * EarSize.x, 1.1) * step(-0.5, e.z) * thin;
        s.color = lerp(s.color, lerp(Skin.rgb, float3(1, 0.42, 0.40), 0.35), inner);
        s.glow += inner * float3(0.16, 0.035, 0.03);
        s.fuzz *= 1 - 0.5 * inner;
    }

    float bare = Over(at.bare, fur);
    s.color = lerp(s.color, Skin.rgb, bare);
    s.gloss = lerp(s.gloss, 0.14, bare);
    if (bare > 0.5) s.color *= 1 - 0.38 * Toes(p, aa);

    float nose = Over(at.nose, at.head);
    s.color = lerp(s.color, float3(0.95, 0.24, 0.27), nose);
    s.gloss = lerp(s.gloss, 0.9, nose);
    s.fuzz *= 1 - nose;

    float eye = Over(at.eye, at.head);
    if (eye > 0) Eye(at.q, n, aa, s, eye);

    float pet = min(fur, min(at.bare, min(at.nose, at.eye)));
    if (at.ornament < 1.5)
    {
        float cover = Over(at.ornament, pet);
        float3 a = at.q / Bounds.w;
        a.y -= Skull.y / Bounds.w;
        float3 color = float3(0.065, 0.032, 0.055);
        if (Bounds.z == 1)
        {
            float band = Fill(abs(a.y - (a.x + 4) * 0.12 - 4) - 1.6, aa);
            color = lerp(float3(0.018, 0.18, 0.19), float3(1, 0.48, 0.09), band);
        }
        else if (Bounds.z == 2)
        {
            float seam = Fill(length(a - float3(17, -6, 18)) - 4.7, aa);
            color = lerp(float3(0.88, 0.05, 0.13), float3(1, 0.40, 0.26), seam);
        }
        s.color = lerp(s.color, color, cover);
        s.fuzz *= 1 - cover;
        s.gloss = lerp(s.gloss, Bounds.z == 3 ? 0.85 : 0.17, cover);
        s.glow *= 1 - cover;
        pet = min(pet, at.ornament);
    }
    if (at.tongue < 1)
    {
        float lip = Over(at.tongue, pet) * Tongue.w;
        s.color = lerp(s.color, float3(1, 0.23, 0.32), lip);
        s.fuzz *= 1 - lip;
    }
    if ((onSeed || onStack) && at.seed < 2)
    {
        float cover = Over(at.seed, pet);
        float x = at.stripe;
        float stripe = Fill(abs(abs(x) - 0.46) - 0.13, 0.13);
        stripe = max(stripe, Fill(0.86 - abs(x), 0.1));
        float3 prop = lerp(float3(0.045, 0.038, 0.045), float3(0.92, 0.86, 0.74), stripe);
        if (SeedSize.w > 0)
        {
            float3 box = Local(SeedRow, p) / SeedSize.xyz;
            float tape = Fill(min(abs(box.x), abs(box.z)) - .17, .04);
            float label = Fill(max(abs(box.x - .53) - .23, abs(box.y + .22) - .29), .05);
            prop = lerp(float3(.76,.39,.13), float3(.88,.075,.055), tape);
            prop = lerp(prop, float3(1,.92,.69), label * step(.96,box.z));
        }
        s.color = lerp(s.color, prop, cover);
        s.gloss = lerp(s.gloss, 0.35, cover);
        s.fuzz *= 1 - cover;
        pet = min(pet, at.seed);
    }
    if (onHeap && at.heap < 2)
    {
        float cover = saturate(0.5 + (pet - at.heap) / 1.2);
        s.color = lerp(s.color, HeapColor(p, bend), cover);
        s.gloss *= 1 - cover;
        s.fuzz *= 1 - cover;
        n = normalize(lerp(n, bend, cover));
        pet = min(pet, at.heap);
    }
    if (at.wheel < 1)
    {
        float cover = Over(at.wheel, pet);
        float gloss;
        float3 color = WheelColor(p, gloss);
        s.color = lerp(s.color, color, cover);
        s.gloss = lerp(s.gloss, gloss, cover);
        s.fuzz *= 1 - cover;
        s.glow *= 1 - cover;
    }

    float crease = felt.crease;
    float height = World(p).y;
    float contact = lerp(0.55, 1, saturate(height / 16 + 0.25 + 0.35 * dot(n, float3(0, Ground.xy))));
    crease *= lerp(1, contact, saturate(Shade.w * 2.4));
    float sun = dot(n, Sun);
    float lit = saturate(sun * 0.62 + 0.38);
    lit *= lerp(1, felt.sun, saturate(sun * 3 + 0.6));

    float up = dot(n, float3(0, Ground.xy)) * 0.5 + 0.5;
    float3 sky = lerp(float3(0.52, 0.41, 0.38), float3(0.58, 0.60, 0.66), up);
    float3 bounce = float3(0.20, 0.13, 0.08) * saturate(1 - up) * 1.4;
    // 그늘에서도 색이 죽지 않도록 살 속으로 번진 빛을 조금 더한다.
    float3 flesh = lerp(s.color, s.color * s.color, 0.35);
    float3 light = float3(1.16, 1.08, 0.96) * lit;
    float3 rgb = s.color * light + flesh * (sky + bounce) * crease;

    float rim = 1 - saturate(n.z);
    rim *= rim;
    rgb += s.fuzz * rim * rim * (0.15 + 0.60 * up) * crease * lerp(s.color, 1, 0.45);

    float3 h = normalize(Sun + float3(0, 0, 1));
    float shine = pow(saturate(dot(n, h)), s.tight) * s.gloss;
    rgb += shine * lerp(0.3, 1, lit);
    rgb += s.glow;

    rgb = rgb / (1 + max(0, rgb - 0.8) * 0.6);
    return pow(saturate(rgb), 1 / 2.2);
}

// 앞에서부터 나아가며 색을 쌓는다. 스치고 지나간 가장자리는 가까웠던 만큼만 칠하고 계속 가서 계단이 지지 않는다.
void March(float2 ray, inout float3 rgb, inout float left, inout float gap, inout float zHit)
{
    float px = Screen.x;
    float t = 0;
    float depth = Bounds.x - Bounds.y;
    float before = Far;
    float tBefore = 0;
    bool armed = true;
    int layers = 0;
    float2 found[3] = { float2(0, 0), float2(0, 0), float2(0, 0) };

    int i = 0;
    [loop]
    for (; i < 72 && t < depth; i++)
    {
        float d = Map(float3(ray, Bounds.x - t));
        gap = min(gap, d);
        bool hit = d < px * 0.12;
        bool passed = armed && before < px && d > before;
        if (hit || passed)
        {
            found[layers] = hit ? float2(t + min(d, 0), 1) : float2(tBefore, saturate(1 - before / px));
            layers++;
            armed = false;
            if (hit || layers > 2) break;
        }
        if (d > px * 1.2) armed = true;
        before = d;
        tBefore = t;
        t += max(d * 0.92, max(px * 0.35, 0.2));
    }
    // 표면을 따라 길게 스치다 걸음이 떨어졌다.
    if (i == 72 && armed && before < px)
    {
        found[layers] = float2(tBefore, saturate(1 - before / px));
        layers++;
    }

    [loop]
    for (int k = 0; k < layers; k++)
    {
        float3 at = float3(ray, Bounds.x - found[k].x);
        rgb += left * found[k].y * Paint(at);
        left *= 1 - found[k].y;
        zHit = max(zHit, at.z);
    }
}