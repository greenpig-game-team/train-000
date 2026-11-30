using UnityEngine;
using GreenPig.Shared;
using GreenPig.Core;

public class Stage1Manager : MonoBehaviour
{
    public DialogueManager dialogueManager;

    public GameObject sanityHUD; // 클래스 내부의 변수 선언 부분에 추가

    public GameObject ticketInspectionPanel;
    
    public TicketInspectionManager ticketInspectionManager;

    private void Start()
    {
        // 스테이지 시작 시 정신력 HUD 숨기기
        sanityHUD.SetActive(false);

         // 검표 화면은 처음에 숨기기
        ticketInspectionPanel.SetActive(false);

        Debug.Log("스테이지 1 튜토리얼 시작");

        StartWorkLogDialogue();
    }


    private void StartWorkLogDialogue()
    {
        // 스테이지 1에서는 초상화와 선택지 숨기기
        dialogueManager.portraitImage.SetActive(false);
        dialogueManager.choiceButton1.SetActive(false);
        dialogueManager.choiceButton2.SetActive(false);

        // 주인공 이름은 표시
        dialogueManager.speakerName.gameObject.SetActive(true);

        // 업무일지 대사 시작
        dialogueManager.StartDialogue(
            new DialogueManager.DialogueLine[]
            {
                new DialogueManager.DialogueLine(
                    "주인공",
                    "업무일지를 확인한다."
                )
            },
            OnWorkLogFinished
        );
    }


private void OnWorkLogFinished()
{
    Debug.Log("업무일지 확인 완료!");

    StartTicketTutorial();
}

private void StartTicketTutorial()
{
    // 나레이션이므로 캐릭터 초상화와 선택지는 숨김
    dialogueManager.portraitImage.SetActive(false);
    dialogueManager.choiceButton1.SetActive(false);
    dialogueManager.choiceButton2.SetActive(false);
    dialogueManager.speakerName.gameObject.SetActive(false);

    dialogueManager.StartDialogue(
        new DialogueManager.DialogueLine[]
        {
            new DialogueManager.DialogueLine(
                "",
                "탑승하는 승객들의 표를 검사하자."
            ),
            new DialogueManager.DialogueLine(
                "",
                "표와 승객들이 말하는 정보를 대조하고,"
            ),
            new DialogueManager.DialogueLine(
                "",
                "한 개 이상의 불일치 사항이 있으면 어떤 일이 있어도 탑승시키지 말아야 한다."
            )
        },
        OnTicketTutorialFinished
    );
}


private void OnTicketTutorialFinished()
{
    Debug.Log("검표 안내 나레이션 완료!");

    // 정신력 HUD 등장
    sanityHUD.SetActive(true);

    // 정신력 관련 독백 시작
    StartSanityDialogue();
}

private void StartSanityDialogue()
{
    // 초상화와 선택지 숨기기
    dialogueManager.portraitImage.SetActive(false);
    dialogueManager.choiceButton1.SetActive(false);
    dialogueManager.choiceButton2.SetActive(false);

    // 주인공 이름 표시
    dialogueManager.speakerName.gameObject.SetActive(true);

    dialogueManager.StartDialogue(
        new DialogueManager.DialogueLine[]
        {
            new DialogueManager.DialogueLine(
                "주인공",
                "업무에서 실수했던 날은 유독 상태가 좋지 않았다."
            ),
            new DialogueManager.DialogueLine(
                "주인공",
                "반대로, 일을 제대로 처리한 날에는 나름의 대가가 돌아왔다."
            ),
            new DialogueManager.DialogueLine(
                "주인공",
                "정신력이 떨어지면 주변을 제대로 인식하기 어려워진다."
            ),
            new DialogueManager.DialogueLine(
                "주인공",
                "… 그러니 가능한 한 실수하지 않는 편이 좋다."
            ),
            new DialogueManager.DialogueLine(
                "",
                "탑승하는 승객들의 표를 검사하자."
            )
        },
        OnSanityDialogueFinished
    );
}

private void OnSanityDialogueFinished()
{
    Debug.Log("정신력 설명 완료! 검표 시작");

    ticketInspectionManager.StartInspection();
}


public void OnTicketInspectionFinished()
{
    Debug.Log("검표 완료! 열차 출발 연출 시작");

    StartTrainDepartureDialogue();
}

private void StartTrainDepartureDialogue()
{
    dialogueManager.portraitImage.SetActive(false);
    dialogueManager.choiceButton1.SetActive(false);
    dialogueManager.choiceButton2.SetActive(false);

    dialogueManager.StartDialogue(
        new DialogueManager.DialogueLine[]
        {
            new DialogueManager.DialogueLine(
                "주인공",
                "..열차가 출발했다. 이제 객실 내부를 둘러보자."
            ),

            new DialogueManager.DialogueLine(
                "",
                "객실에는 때때로 설명하기 어려운 일들이 발생한다."
            ),

            new DialogueManager.DialogueLine(
                "",
                "객실 내부를 살피고, 승객에게 말을 걸어 이상현상이 있는지 확인하자."
            )
        },
        OnTrainDepartureDialogueFinished
    );
}


    private void OnTrainDepartureDialogueFinished()
    {
        Debug.Log("스테이지 1 튜토리얼 대사 종료!");

        // 튜토리얼 종료 후 객실 플레이 씬으로 이동
        SceneFader.LoadScene("Cabin");
    }
}