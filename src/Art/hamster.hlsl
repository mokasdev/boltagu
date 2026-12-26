// 햄스터와 소품을 거리장으로 그린다. 자세는 모두 CPU(Rig.cs)가 정하고 여기서는 넘겨받은 모양만 그린다.
// 좌표는 카메라 기준이다: x는 오른쪽, y는 위, z는 보는 사람 쪽이고 원근이 없어서 한 픽셀은 z축에 나란한 직선 하나다.

#include "rig.hlsli"
#include "shape.hlsli"
#include "paint.hlsli"
#include "sticker.hlsli"

float4 main(float4 at : SV_Position) : SV_Target
{
    float2 ray = float2(Screen.y + at.x * Screen.x, Screen.z - at.y * Screen.x);

    float3 rgb = 0;
    float left = 1;
    Stickers(ray, rgb, left);

    float gap = 1e3;
    float zHit = -1e3;
    if (left > 0.004 && Aim(ray))
    {
        float3 solid = 0;
        float open = 1;
        March(ray, solid, open, gap, zHit);
        rgb += left * solid;
        left *= open;
    }

    Whiskers(ray, zHit, rgb, left);
    Backdrop(ray, gap, rgb, left);
    return float4(rgb, 1 - left);
}
