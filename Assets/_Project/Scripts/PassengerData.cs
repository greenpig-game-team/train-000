
using System;
using UnityEngine;

[Serializable]
public class PassengerData
{
    // 승차권에 기재된 정보
    public string passengerId;
    public string destination;
    public string phoneNumber;
    public string specialNote;

    // 승객이 실제로 말하는 내용
    [TextArea(2, 4)]
    public string passenger1;

    [TextArea(2, 4)]
    public string passenger2;

    // 올바른 판정
    public bool shouldApprove;

    // 플레이어가 내린 탑승 판정 결과
    public bool? boardingApproved = null;

}
