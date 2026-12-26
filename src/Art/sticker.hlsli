// 화면을 보고 서 있는 작은 것들과 외곽선, 바닥 그림자.

float Bar(float2 p, float2 a, float2 b, float r)
{
    float2 off = p - a;
    float2 along = b - a;
    return length(off - along * saturate(dot(off, along) / dot(along, along))) - r;
}

float NoteShape(float2 p)
{
    float d = length((p - float2(-0.28, -0.62)) * float2(0.9, 1.15)) - 0.36;
    d = min(d, Bar(p, float2(0.02, -0.55), float2(0.02, 0.75), 0.11));
    return min(d, Bar(p, float2(0.02, 0.75), float2(0.55, 0.32), 0.15));
}

float HeartShape(float2 p)
{
    p.x = sqrt(p.x * p.x + 0.02);
    float lobe = length(p - float2(0.36, 0.26)) - 0.46;
    // 아래쪽은 두 원에 닿는 비스듬한 변으로 모인다.
    float side = max(dot(p - float2(0, -0.76), float2(0.74, -0.673)), p.y + 0.02);
    return Melt(lobe, side, 0.15) - 0.03;
}

float SleepShape(float2 p)
{
    float d = Bar(p, float2(-0.5, 0.55), float2(0.5, 0.55), 0.17);
    d = min(d, Bar(p, float2(0.5, 0.55), float2(-0.5, -0.55), 0.17));
    return min(d, Bar(p, float2(-0.5, -0.55), float2(0.5, -0.55), 0.17));
}

float ChipShape(float2 p)
{
    p.y += 0.45 * p.x * p.x;
    return length(max(abs(p) - float2(0.62, 0.12), 0)) - 0.16;
}

float StickerShape(float2 p, float kind)
{
    if (kind < 1.5) return NoteShape(p);
    if (kind < 2.5) return HeartShape(p);
    if (kind < 3.5) return SleepShape(p);
    if (kind < 4.5) return ChipShape(p);
    if (kind < 5.5) return length(p * float2(1, 1.5)) - 0.85;
    if (kind < 6.5) return length(p) - 0.70 - 0.21 * sin(5 * atan2(p.y, p.x));
    return length(float2(p.x * (1.4 + 0.65 * p.y), p.y)) - 0.86;
}

float3 StickerColor(float kind)
{
    if (kind < 1.5) return float3(0.16, 0.42, 0.95);
    if (kind < 2.5) return float3(1.0, 0.13, 0.26);
    if (kind < 3.5) return float3(0.30, 0.42, 0.92);
    if (kind < 4.5) return float3(1.0, 0.68, 0.34);
    if (kind < 5.5) return float3(0.97, 0.85, 0.70);
    if (kind < 6.5) return float3(1.0, 0.65, 0.03);
    return float3(0.13, 0.63, 0.98);
}

void Stickers(float2 ray, inout float3 rgb, inout float left)
{
    [loop]
    for (int i = 0; i < 28; i += 2)
    {
        float4 at = Sticker[i];
        float4 turn = Sticker[i + 1];
        if (turn.z <= 0.01) continue;
        float2 off = ray - at.xy;
        float reach = at.z * 1.35 + 2;
        if (dot(off, off) > reach * reach) continue;

        float2 p = float2(off.x * turn.x + off.y * turn.y, off.y * turn.x - off.x * turn.y) / at.z;
        float d = StickerShape(p, at.w);
        float2 e = float2(0.05, 0);
        float2 slope = float2(StickerShape(p + e.xy, at.w), StickerShape(p + e.yx, at.w)) - d;
        slope /= max(length(slope), 1e-4);
        slope = float2(slope.x * turn.x - slope.y * turn.y, slope.y * turn.x + slope.x * turn.y);

        float edge = at.w > 3.5 ? min(0.7, at.z * 0.12) : 1.2;
        float px = Screen.x * 0.6;
        float ink = Fill(d * at.z, px);
        float rim = Fill(d * at.z - edge, px);
        // 가장자리를 둥글려 통통해 보이게 한다.
        float round01 = saturate(-d / 0.20);
        float3 n = normalize(float3(slope * (1 - round01), 0.35 + round01));
        float3 color = StickerColor(at.w) * (0.55 + 0.65 * saturate(dot(n, Sun)));
        color += 0.55 * pow(saturate(dot(n, normalize(Sun + float3(0, 0, 1)))), 24);
        color = pow(saturate(color), 1 / 2.2);
        color = lerp(float3(1, 0.995, 0.98), color, ink);
        float a = rim * turn.z;
        rgb += left * a * color;
        left *= 1 - a;
    }
}

void Whiskers(float2 ray, float zHit, inout float3 rgb, inout float left)
{
    float ink = 0;
    [unroll]
    for (int i = 0; i < 12; i += 2)
    {
        float3 a = Whisker[i].xyz;
        float3 b = Whisker[i + 1].xyz;
        float2 along = b.xy - a.xy;
        float2 off = ray - a.xy;
        float h = saturate(dot(off, along) / max(dot(along, along), 1e-3));
        float2 bow = float2(0, -3.0 * h * h);
        float d = length(off - along * h - bow) - lerp(0.42, 0.16, h);
        float front = saturate(lerp(a.z, b.z, h) - zHit + 2.5);
        ink = max(ink, Fill(d, Screen.x * 0.7) * front * (1 - 0.5 * h));
    }
    ink *= WhiskerInk.w;
    // 털 위에서는 짙게, 바깥에서는 외곽선처럼 밝게 보여야 어떤 배경에서든 읽힌다.
    float3 color = WhiskerInk.rgb;
    float a = 1 - left;
    rgb = lerp(rgb, color, ink);
    left = 1 - lerp(a, 1, ink);
}

void Backdrop(float2 ray, float gap, inout float3 rgb, inout float left)
{
    if (left <= 0) return;
    float line01 = Fill(gap - Ground.z, Screen.x * 0.6) * Ground.w;
    rgb += left * line01 * float3(1, 0.99, 0.97);
    left *= 1 - line01;

    // 흰 바탕에서도 몸이 떠 보이도록 외곽선 바깥에 옅은 그늘을 둔다.
    float halo = exp(-max(gap - Ground.z, 0) * 1.1) * 0.20 * step(gap, 50);

    float2 s = (ray - Shade.xy) / float2(Shade.z, Shade.z * 0.20);
    float fall = saturate(1 - length(s));
    float dark = max(halo, Shade.w * fall * fall * (3 - 2 * fall));
    float base = saturate(1 - length((ray - WheelShade.xy) / float2(WheelShade.z, 10)));
    dark = max(dark, WheelShade.w * base * base);
    rgb += left * dark * float3(0.10, 0.07, 0.09);
    left *= 1 - dark;
}
