// Rig.cs의 Pack이 이 차례 그대로 채운다. 한쪽을 바꾸면 다른 쪽도 바꾼다.
cbuffer Rig : register(b0)
{
    float4 Screen;          // 픽셀 하나의 크기, 왼쪽 끝 x, 위쪽 끝 y, 품질(0은 간단히, 1은 모두)
    float4 Ground;          // 바닥이 위로 향하는 방향의 y와 z, 외곽선 두께, 외곽선 진하기
    float4 Shade;           // 바닥 그림자의 x, y, 반너비, 진하기
    float4 WheelShade;      // 쳇바퀴의 그림자
    float4 Bounds;          // 물체가 있는 z의 앞과 뒤, 장식 종류, 배율

    float4 HeadRow[3];      // 카메라 좌표를 머리 좌표로
    float4 HeadBall;        // 머리를 모두 감싸는 공
    float4 Skull;           // 반지름, 볼이 찬 정도
    float4 CheekL;
    float4 CheekLSize;
    float4 CheekR;
    float4 CheekRSize;
    float4 PullL;           // 볼이 늘어난 만큼, 끝의 굵기
    float4 PullR;
    float4 Dent;            // 손길에 눌린 자리와 깊이
    float4 Stroke;          // 쓰다듬는 방향과 세기
    float4 Muzzle;          // 오른쪽 주둥이 한 덩이의 중심과 반지름
    float4 Nose;
    float4 NoseSize;
    float4 Tuft[9];         // 앞머리 세 가닥: 뿌리, 끝, 휘어진 만큼
    float4 EyeL;            // 중심, 뜬 정도
    float4 EyeR;
    float4 EyeSize;         // 반지름, 감은 눈의 휘어짐
    float4 Gaze;            // 눈빛이 쏠린 방향, 볼의 홍조, 눈을 단순하게 그리는 정도
    float4 Mouth;           // 입이 열린 정도, 미소, 앞니, 입의 높이
    float4 Daze;            // 눈이 도는 정도, 소용돌이의 각도, 커진 정도, 씨앗 더미의 크기
    float4 Tongue;          // 중심, 내민 정도
    float4 TongueSize;

    float4 EarRow[6];
    float4 EarSize;

    float4 BodyRow[3];
    float4 BodyBall;
    float4 Belly;           // 반지름
    float4 Chest;
    float4 ChestSize;
    float4 Haunch;          // 오른쪽 허벅지
    float4 Tail;

    float4 LimbBall;
    float4 Limb[8];         // 털이 난 팔다리: 시작점과 반지름, 끝점과 반지름
    float4 Bare[8];         // 분홍 손발
    float4 Across[4];       // 손발의 가로 방향, 발가락이 벌어진 정도

    float4 SeedRow[3];
    float4 SeedBall;        // 중심, 반지름
    float4 SeedSize;

    float4 WheelRow[3];
    float4 PileBall;        // 앞에 놓인 씨앗을 모두 감싸는 공
    float4 PileSeed[4];     // 중심, 크기
    float4 PileAlong[4];    // 긴 방향

    float4 WheelSize;       // 반지름, 반너비, 돈 각도, 있으면 1
    float4 WheelFoot;       // 받침대 발의 x와 y, 바닥판의 반길이, 땅 밑에 잠긴 깊이

    float4 Heap;            // 톱밥 더미의 중심, 있으면 1
    float4 HeapSize;

    float4 Whisker[12];     // 시작점, 끝점
    float4 WhiskerInk;

    float4 Sticker[28];     // 음표·하트·글자·부스러기: 중심과 크기와 종류, 다음 칸은 기울기의 cos과 sin과 투명도

    float4 Coat;            // 털의 주된 색
    float4 Light;           // 배와 주둥이
    float4 Mark;            // 이마의 씨앗 무늬
    float4 MarkLine;
    float4 Patch;           // 귀와 팔다리와 눈가의 무늬, 진하기
    float4 Skin;
    float4 LidInk;
};
