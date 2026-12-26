// 화면 전체를 덮는 삼각형 하나. 정점 버퍼 없이 번호만으로 자리를 정한다.
float4 main(uint id : SV_VertexID) : SV_Position
{
    float x = id == 1 ? 3 : -1;
    float y = id == 2 ? -3 : 1;
    return float4(x, y, 0, 1);
}
