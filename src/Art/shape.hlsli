// 모양. Map은 표면까지의 거리를 돌려주고, 칠할 때 쓸 부위별 거리를 part에 남긴다.

struct Parts
{
    float head;
    float body;
    float limb;
    float hair;
    float bare;
    float eye;
    float nose;
    float seed;
    float tongue;
    float ornament;
    float stripe;
    float wheel;
    float heap;
    float3 q;               // 머리 좌표
    float3 b;               // 몸 좌표
};

static Parts part;

// 이 픽셀의 직선이 지나갈 수 있는 것만 켠다.
static bool onHead;
static bool onBody;
static bool onLimb;
static bool onSeed;
static bool onStack;
static bool onWheel;
static bool onHeap;

static const float Far = 1e3;

float3 Local(float4 row[3], float3 p)
{
    float4 q = float4(p, 1);
    return float3(dot(row[0], q), dot(row[1], q), dot(row[2], q));
}

// 두 거리를 너비 k 안에서 부드럽게 잇는다.
float Melt(float a, float b, float k)
{
    float h = max(k - abs(a - b), 0) / k;
    return min(a, b) - h * h * k * 0.25;
}

// 타원체까지의 어림 거리.
float Egg(float3 p, float3 r)
{
    float3 u = p / r;
    float far = length(u);
    float slope = length(u / r);
    return far * (far - 1) / max(slope, 1e-4);
}

// 양 끝의 굵기가 다른 막대.
float Stick(float3 p, float4 from, float4 to)
{
    float3 along = to.xyz - from.xyz;
    float3 off = p - from.xyz;
    float h = saturate(dot(off, along) / max(dot(along, along), 1e-4));
    return length(off - along * h) - lerp(from.w, to.w, h);
}

// 활처럼 휜 털 가닥.
float Strand(float3 p, float4 from, float4 to, float3 bow)
{
    float3 along = to.xyz - from.xyz;
    float3 off = p - from.xyz;
    float h = saturate(dot(off - bow * 0.5, along) / max(dot(along, along), 1e-4));
    return length(off - along * h - bow * h * (1 - h) * 4) - lerp(from.w, to.w, h);
}

float Ear(float3 p, int side)
{
    float4 q = float4(p, 1);
    float3 e = float3(dot(EarRow[side], q), dot(EarRow[side + 1], q), dot(EarRow[side + 2], q));
    float shell = Egg(e, EarSize.xyz);
    float dish = Egg(e - float3(0, -0.6, EarSize.z * 2.3), EarSize.xyz * float3(0.98, 0.98, 2.15));
    return -Melt(-shell, dish, 1.6);
}

float Head(float3 p, float3 q)
{
    float d = Egg(q, Skull.xyz);
    d = Melt(d, Egg(q - CheekL.xyz, CheekLSize.xyz), 12);
    d = Melt(d, Egg(q - CheekR.xyz, CheekRSize.xyz), 12);
    if (dot(PullL.xyz, PullL.xyz) > 1)
        d = Melt(d, Stick(q, float4(CheekL.xyz, CheekLSize.y * 0.86), float4(CheekL.xyz + PullL.xyz, PullL.w)), 7);
    if (dot(PullR.xyz, PullR.xyz) > 1)
        d = Melt(d, Stick(q, float4(CheekR.xyz, CheekRSize.y * 0.86), float4(CheekR.xyz + PullR.xyz, PullR.w)), 7);
    d = Melt(d, length(float3(sqrt(q.x * q.x + 5), q.yz) - Muzzle.xyz) - Muzzle.w, 8);
    [branch]
    if (q.y > 12)
    {
        d = Melt(d, min(Ear(p, 0), Ear(p, 3)), 4);
        if (q.y > Skull.y - 9 && Bounds.z != 1)
        {
            [unroll]
            for (int i = 0; i < 9; i += 3)
            {
                part.hair = min(part.hair, Strand(q, Tuft[i], Tuft[i + 1], Tuft[i + 2].xyz));
            }
            d = Melt(d, part.hair, 1.8);
        }
    }
    return d;
}

float Ornament(float3 q)
{
    float scale = Bounds.w;
    float3 a = q / scale;
    if (Bounds.z == 3)
    {
        float3 center = EyeR.xyz / scale;
        a.x = abs(a.x);
        a.y -= center.y;
        a.z -= Nose.z / scale - 0.5;
        float ring = length(float2(length(a.xy - float2(center.x, 0)) - 12.2, a.z)) - 1.55;
        float bridge = Stick(a, float4(0, 1, 0, 1.1), float4(center.x - 12, 0, 0, 1.1));
        float arm = Stick(a, float4(center.x + 12, 0, 0, 1.3), float4(36, 3, -32, 1.1));
        return min(min(ring, bridge), arm) * scale;
    }
    a.y -= Skull.y / scale;
    if (Bounds.z == 1)
    {
        a.x += 4;
        a.y -= a.x * 0.12;
        float brim = length(float2(max(0, length(a.xz) - 18), a.y)) - 2.1;
        float crown = length(max(float2(length(a.xz) - 11, abs(a.y - 5) - 4), 0)) - 2.8;
        return min(brim, crown) * scale * 0.9;
    }
    a -= float3(17, -6, 15);
    a.y += a.x * 0.32;
    a.x = abs(a.x);
    float loops = Stick(a, float4(2, 0, 0, 2.4), float4(10, 0, 0, 7));
    float knot = length(a - float3(0, 0, 3)) - 4.6;
    return min(loops, knot) * scale * 0.73;
}

float Body(float3 b)
{
    float d = Egg(b, Belly.xyz);
    d = Melt(d, Egg(b - Chest.xyz, ChestSize.xyz), 16);
    d = Melt(d, length(float3(abs(b.x), b.yz) - Haunch.xyz) - Haunch.w, 9);
    return d;
}

float Seed(float3 p)
{
    float3 s = Local(SeedRow, p);
    if (SeedSize.w > 0)
    {
        float r = SeedSize.y * .12;
        float3 d = abs(s) - SeedSize.xyz + r;
        return length(max(d, 0)) + min(max(d.x, max(d.y, d.z)), 0) - r;
    }
    float taper = 1 - 0.42 * clamp(s.y / SeedSize.y, -1, 1);
    s.xz /= taper;
    return Egg(s, SeedSize.xyz) * 0.6;
}

static const float Turn = 6.2831853;

float2 Fold(float2 xy, float angle, float count)
{
    float seg = Turn / count;
    float a = atan2(xy.y, xy.x) - angle;
    a -= seg * round(a / seg);
    float2 cs;
    sincos(a, cs.y, cs.x);
    return length(xy) * cs;
}

float Wheel(float3 p)
{
    float3 w = Local(WheelRow, p);
    float s = WheelSize.w;
    w /= s;
    float R = WheelSize.x;
    float side = abs(w.z) - WheelSize.y;
    float ring = length(w.xy) - R;

    float d = length(float2(ring, side)) - 3.1;
    d = min(d, max(abs(ring) - 1.1, side));
    [branch]
    if (abs(ring) < 12)
    {
        float2 rib = Fold(w.xy, WheelSize.z, 22) - float2(R - 1, 0);
        d = min(d, max(length(rib) - 2, side));
    }

    float back = w.z + WheelSize.y;
    // 바퀴살은 뒤쪽 한 면에만 있으므로 멀 때는 그 면까지의 거리로 갈음한다.
    float spokes = max(abs(back) - 2.1, ring);
    [branch]
    if (spokes < 5)
    {
        float2 spoke = Fold(w.xy, WheelSize.z, 5);
        spokes = max(length(float2(spoke.y, back)) - 2.1, ring);
    }
    d = min(d, spokes);
    d = min(d, length(float3(w.xy, back * 1.2)) - 9);

    float3 post = float3(abs(w.x), w.y, back + 6);
    d = min(d, Stick(post, float4(0, 0, 0, 3.4), float4(WheelFoot.xy, 0, 3.4)));
    float3 plate = float3(max(abs(w.x) - WheelFoot.z, 0), w.y - WheelFoot.y, max(abs(w.z + 4) - WheelSize.y + 2, 0));
    d = min(d, length(plate) - 3);
    return max(d, WheelFoot.w - w.y + WheelFoot.y - 3) * s * 0.95;
}

float3 World(float3 p)
{
    return float3(p.x, p.y * Ground.x + p.z * Ground.y, p.z * Ground.x - p.y * Ground.y);
}

float Pile(float3 p)
{
    float3 w = World(p) - Heap.xyz;
    float bump = sin(w.x * 0.42 + 1) * sin(w.y * 0.5 + w.x * 0.21) * sin(w.z * 0.4 + 2);
    return max(Egg(w, HeapSize.xyz) - bump * 1.6, -w.y) * 0.8;
}

// 갈래마다 [branch]를 붙이지 않으면 컴파일러가 양쪽을 다 계산하게 만들어 4분의 1쯤 느려진다.
float Map(float3 p)
{
    part.head = Far;
    part.body = Far;
    part.limb = Far;
    part.hair = Far;
    part.bare = Far;
    part.eye = Far;
    part.nose = Far;
    part.seed = Far;
    part.stripe = 0;
    part.tongue = Far;
    part.ornament = Far;
    part.wheel = Far;
    part.heap = Far;
    part.q = 0;
    part.b = 0;

    [branch]
    if (onBody)
    {
        float ball = length(p - BodyBall.xyz) - BodyBall.w;
        part.body = ball;
        [branch]
        if (ball < 14)
        {
            part.b = Local(BodyRow, p);
            part.body = Body(part.b);
        }
    }
    [branch]
    if (onHead)
    {
        float ball = length(p - HeadBall.xyz) - HeadBall.w;
        part.head = ball;
        [branch]
        if (ball < 14)
        {
            part.q = Local(HeadRow, p);
            part.head = Head(p, part.q);
            part.eye = min(Egg(part.q - EyeL.xyz, EyeSize.xyz), Egg(part.q - EyeR.xyz, EyeSize.xyz));
            part.nose = Egg(part.q - Nose.xyz, NoseSize.xyz);
            [branch] if (Bounds.z > 0) part.ornament = Ornament(part.q);
            if (Tongue.w > 0.05) part.tongue = Egg(part.q - Tongue.xyz, TongueSize.xyz);
        }
    }

    [branch]
    if (onWheel)
    {
        part.wheel = Wheel(p);
    }

    float d = Melt(part.body, part.head, 8);
    if (Dent.w > 0) d += Dent.w * saturate(1 - length(p - Dent.xyz) / 17);
    [branch]
    if (onLimb)
    {
        float limb = length(p - LimbBall.xyz) - LimbBall.w;
        [branch]
        if (limb < 6)
        {
            limb = Far;
            float bare = length(p - Tail.xyz) - Tail.w;
            [unroll]
            for (int i = 0; i < 8; i += 2)
            {
                limb = min(limb, Stick(p, Limb[i], Limb[i + 1]));
                bare = min(bare, Stick(p, Bare[i], Bare[i + 1]));
            }
            part.bare = bare;
        }
        part.limb = limb;
        d = min(d, Melt(part.body, limb, 7));
        d = Melt(d, part.bare, 1.5);
    }
    d = Melt(d, part.nose, 1);
    d = min(d, min(part.eye, part.tongue));
    d = min(d, part.ornament);

    [branch]
    if (onSeed)
    {
        part.seed = length(p - SeedBall.xyz) - SeedBall.w;
        if (part.seed < 4)
        {
            part.seed = Seed(p);
            float3 l = Local(SeedRow, p);
            part.stripe = l.x / (1 - 0.42 * clamp(l.y / SeedSize.y, -1, 1)) / SeedSize.x;
        }
        d = min(d, part.seed);
    }
    [branch]
    if (onStack)
    {
        [unroll]
        for (int j = 0; j < 4; j++)
        {
            float scale = PileSeed[j].w;
            if (scale <= 0.02) continue;
            float3 off = p - PileSeed[j].xyz;
            float3 axis = PileAlong[j].xyz;
            float3 up = float3(0, Ground.xy);
            float3 local = float3(dot(off, cross(up, axis)), dot(off, axis), dot(off, up)) / scale;
            local.xz /= 1 - 0.42 * clamp(local.y / 10.2, -1, 1);
            float shell = Egg(local, float3(5.6, 10.2, 3.8)) * scale * 0.6;
            if (shell < part.seed)
            {
                part.seed = shell;
                part.stripe = local.x / 5.6;
            }
        }
        d = min(d, part.seed);
    }
    d = min(d, part.wheel);
    [branch]
    if (onHeap)
    {
        part.heap = Pile(p);
        d = Melt(d, part.heap, 3);
    }
    return d;
}

bool Within(float2 ray, float4 ball, float margin)
{
    float2 off = ray - ball.xy;
    float r = max(ball.w + margin, 0);
    return dot(off, off) < r * r;
}

// 이 직선이 바퀴의 빈 곳을 지나는지. 테 안쪽에는 뒤쪽 한 면의 바퀴살과 받침대밖에 없다.
bool ThroughWheel(float2 ray, float edge)
{
    float margin = edge / WheelSize.w + 1;
    float3 at = Local(WheelRow, float3(ray, 0)) / WheelSize.w;
    float3 way = float3(WheelRow[0].z, WheelRow[1].z, WheelRow[2].z);
    float reach = WheelSize.y + 3.1;
    float2 front = (at + way * ((reach - at.z) / way.z)).xy;
    float2 back = (at + way * ((-reach - at.z) / way.z)).xy;
    float inner = WheelSize.x - 3 - margin;
    if (max(dot(front, front), dot(back, back)) > inner * inner) return false;

    float2 spoke = Fold(back, WheelSize.z, 5);
    float near = min(abs(spoke.y) - 2.1, length(back) - 12);
    float2 post = (at + way * ((-WheelSize.y - 6 - at.z) / way.z)).xy;
    near = min(near, Stick(float3(abs(post.x), post.y, 0), float4(0, 0, 0, 3.4), float4(WheelFoot.xy, 0, 3.4)));
    return near > margin;
}

bool Aim(float2 ray)
{
    float edge = Ground.z + 2;
    onHead = Within(ray, HeadBall, edge);
    onBody = Within(ray, BodyBall, edge);
    onLimb = Within(ray, LimbBall, edge);
    onSeed = SeedBall.w > 0.1 && Within(ray, SeedBall, edge);
    onStack = PileBall.w > 0.1 && Within(ray, PileBall, edge);
    onHeap = Heap.w > 0.5 && abs(ray.x - Heap.x) < HeapSize.x + edge + 2;
    onWheel = false;
    if (WheelSize.w > 0.02)
    {
        float2 off = abs(ray - float2(-WheelRow[0].w * WheelRow[0].x - WheelRow[1].w * WheelRow[1].x - WheelRow[2].w * WheelRow[2].x,
            -WheelRow[0].w * WheelRow[0].y - WheelRow[1].w * WheelRow[1].y - WheelRow[2].w * WheelRow[2].y));
        float r = (WheelSize.x + WheelSize.y + 14) * WheelSize.w + edge;
        onWheel = max(off.x, off.y) < r && !ThroughWheel(ray, edge);
    }
    return onHead || onBody || onLimb || onSeed || onHeap || onWheel || onStack;
}

// 빛을 따질 때는 직선을 벗어나므로 이웃한 것도 모두 켠다.
void AimAround()
{
    onHead = true;
    onBody = true;
    onLimb = true;
    onHeap = Heap.w > 0.5;
}
