
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using GreenPig.Shared;
using GreenPig.Core;

public class TicketInspectionManager : MonoBehaviour
{
    public GameObject ticketInspectionPanel;
    public TextMeshProUGUI ticketInfoText;

    [Header("승차권 개별 텍스트")]
    public TextMeshProUGUI ticketIDText;
    public TextMeshProUGUI ticketDestinationText;
    public TextMeshProUGUI ticketPhoneText;
    public TextMeshProUGUI ticketSpecialNoteText;


    public SanityManager sanityManager;
    public SanitySystem sanitySystem;
    public DialogueManager dialogueManager;
    public PassengerDatabase passengerDatabase;
    public Stage1Manager stage1Manager;


    public Button approveButton;
    public Button rejectButton;

    private int currentPassengerIndex = 0;
    private int boardedPassengerCount = 0;
    private int rejectedPassengerCount = 0;
    private bool isChecking = false;
    private bool hasMadeFirstMistake = false;



    // 스테이지 1 테스트용 승객 3명
    private PassengerData[] passengers;


    public void StartInspection()
    {
        if (stage1Manager != null && sanitySystem != null)
        {
            sanitySystem.ResetForStage(3);
        }


        if (passengerDatabase == null)
        {
            Debug.LogError("PassengerDatabase가 연결되지 않았습니다!");
            return;
        }

        int totalPassengers = passengerDatabase.passengers.Length;

        if (totalPassengers < 3)
        {
            Debug.LogError("승객 데이터가 3명 미만입니다!");
            return;
        }

        // 0부터 14까지의 승객 번호 생성
        int[] indices = new int[totalPassengers];

        for (int i = 0; i < totalPassengers; i++)
        {
            indices[i] = i;
        }

        // Fisher-Yates 셔플: 승객 등장 순서를 랜덤으로 섞기
        for (int i = indices.Length - 1; i > 0; i--)
        {
            int randomIndex = Random.Range(0, i + 1);

            int temp = indices[i];
            indices[i] = indices[randomIndex];
            indices[randomIndex] = temp;
        }

        // 섞인 승객 중 앞의 3명 선택
        passengers = new PassengerData[3];

        for (int i = 0; i < 3; i++)
        {
            passengers[i] =
                passengerDatabase.GetPassenger(indices[i]);

            if (passengers[i] == null ||
                string.IsNullOrEmpty(passengers[i].passengerId))
            {
                Debug.LogError("선택된 승객 데이터가 비어 있습니다!");
                return;
            }

            Debug.Log(
                "스테이지 1 승객 " + (i + 1) +
                ": " + passengers[i].passengerId
            );
        }

        currentPassengerIndex = 0;
        hasMadeFirstMistake = false;

        boardedPassengerCount = 0;
        rejectedPassengerCount = 0;

        ticketInspectionPanel.SetActive(true);
        ShowCurrentPassenger();
    }


    private void OnEnable()
    {
        GameEvents.StageStarted += OnStageStarted;
    }

    private void OnDisable()
    {
        GameEvents.StageStarted -= OnStageStarted;
    }

    private void OnStageStarted(int stageNumber, int carCount, bool flashlightEnabled)
    {
        // Cabin에서는 매 스테이지 시작할 때 검표 진행
        // 튜토리얼에서는 기존 Stage1Manager가 검표를 시작하므로 제외
        if (stage1Manager == null)
        {
            StartInspection();
        }
    }

    private void ShowCurrentPassenger()
    {
        isChecking = false;
        SetButtonsInteractable(false);

        ShowCurrentTicket();
        StartPassengerStatement();
    }


    private void ShowCurrentTicket()
    {
        PassengerData passenger = passengers[currentPassengerIndex];

        ticketIDText.text = passenger.passengerId;
        ticketDestinationText.text = passenger.destination;
        ticketPhoneText.text = passenger.phoneNumber;
        ticketSpecialNoteText.text = passenger.specialNote;
    }



    private void StartPassengerStatement()
    {
        PassengerData passenger =
            passengers[currentPassengerIndex];

        SetPassengerPortrait(true);
        dialogueManager.choiceButton1.SetActive(false);
        dialogueManager.choiceButton2.SetActive(false);

        dialogueManager.StartDialogue(
            new DialogueManager.DialogueLine[]
            {
                new DialogueManager.DialogueLine(
                    "승객",
                    passenger.passenger1
                ),

                new DialogueManager.DialogueLine(
                    "주인공",
                    "요구사항이 있으실까요?"
                ),

                new DialogueManager.DialogueLine(
                    "승객",
                    passenger.passenger2
                )
            },
            OnPassengerStatementFinished
        );
    }


    private void OnPassengerStatementFinished()
    {
        // 승객 대사를 모두 읽은 뒤 판정 가능
        SetButtonsInteractable(true);
    }

    public void ApprovePassenger()
    {
        CheckAnswer(true);
    }

    public void RejectPassenger()
    {
        CheckAnswer(false);
    }

    private void CheckAnswer(bool playerApproved)
    {

        // 대사 진행 중이거나 이미 판정했다면 무시
        if (isChecking ||
            !approveButton.interactable ||
            !rejectButton.interactable)
        {
            return;
        }

        isChecking = true;
        SetButtonsInteractable(false);
        SetPassengerPortrait(false);


        PassengerData passenger =
            passengers[currentPassengerIndex];

        // 플레이어가 실제로 선택한 탑승 판정 저장
        passenger.boardingApproved = playerApproved;

        if (playerApproved)
        {
            boardedPassengerCount++;
            Debug.Log(passenger.passengerId + " 탑승 완료");
        }
        else
        {
            rejectedPassengerCount++;
            Debug.Log(passenger.passengerId + " 탑승 거부");
        }

        Debug.Log(
            "승객 ID: " + passenger.passengerId +
            " / 탑승 판정: " +
            (playerApproved ? "탑승 허용" : "탑승 거부")
        );


        bool isCorrect =
            playerApproved == passenger.shouldApprove;

        // 팀의 공통 정신력 시스템에 검표 결과 전달
        GameEvents.RaiseTicketChecked(isCorrect);

        if (isCorrect)
        {
            Debug.Log("검표 정답!");
            MoveToNextPassenger();
        }
        else
        {
            Debug.Log("검표 오답!");

            if (!hasMadeFirstMistake)
            {
                hasMadeFirstMistake = true;
                StartFirstMistakeDialogue();
            }
            else
            {
                MoveToNextPassenger();
            }
        }
    }


    private void StartFirstMistakeDialogue()
    {
        dialogueManager.StartDialogue(
            new DialogueManager.DialogueLine[]
            {
                new DialogueManager.DialogueLine(
                    "주인공",
                    "...역시."
                ),
                new DialogueManager.DialogueLine(
                    "주인공",
                    "잘못된 걸 확인하고도 그냥 넘어갈 수는 없는 모양이다."
                )
            },
            MoveToNextPassenger
        );
    }

    private void MoveToNextPassenger()
    {
        currentPassengerIndex++;

        if (currentPassengerIndex < passengers.Length)
        {
            Debug.Log(
                "다음 승객: " + (currentPassengerIndex + 1)
            );

            ShowCurrentPassenger();
        }
        else
        {
            FinishInspection();
        }
    }


    private void FinishInspection()
    {
        SetButtonsInteractable(false);
        ticketInspectionPanel.SetActive(false);

        Debug.Log("스테이지 1 검표 완료!");

        Debug.Log(
            "탑승 인원: " + boardedPassengerCount +
            "명 / 탑승 거부 인원: " + rejectedPassengerCount + "명"
        );


        if (stage1Manager != null)
        {
        GameEvents.RaiseTicketingFinished();

            // 튜토리얼 씬에서만 열차 출발 대사 재생
            if (stage1Manager != null)
            {
                stage1Manager.OnTicketInspectionFinished();
            }

        }
        else
        {
            Debug.LogWarning("Stage1Manager가 연결되지 않았습니다!");
        }
    }


    private void SetButtonsInteractable(bool value)
    {
        approveButton.interactable = value;
        rejectButton.interactable = value;
    }


    private void SetPassengerPortrait(bool visible)
    {
        if (dialogueManager.portraitImage != null)
        {
            dialogueManager.portraitImage.SetActive(visible);
        }

        if (dialogueManager.portraitBackground != null)
        {
            dialogueManager.portraitBackground.SetActive(visible);
        }
    }


}
