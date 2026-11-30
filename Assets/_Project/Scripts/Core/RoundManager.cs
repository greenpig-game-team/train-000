using System;
using System.Collections.Generic;
using System.Linq;
using GreenPig.Shared;
using GreenPig.World;
using UnityEngine;

namespace GreenPig.Core
{
    /// <summary>
    /// 열차 순회 판정 (8번 출구 방식). 기준: 스크립트(스테이지 1 튜토리얼) + 11/27 문 구조 확인.
    ///
    /// - 열차 = 0번 칸(기준, 이상현상 없음) + 1~n번 칸. n = 이상현상 수. 칸 사이에 문 없음, 일자로 이어짐.
    /// - 아직 못 찾은 칸 중 가장 앞 칸(target)에 이상현상이 하나 켜져 있음. 이미 찾은 칸은 정상.
    /// - 정답: target 칸에 들어가서 이상현상을 봤고 → 뒤돌아 앞문(0번 칸 끝)까지 돌아옴
    ///         → 그 이상현상 해결, 다음 칸에 새 이상현상
    /// - 오답 ① 있는데 지나침: target 칸을 지나 다음 칸으로 넘어감 → 페이드 후 0번 칸으로 되돌림
    ///   오답 ② 없는데 뒤로: target 칸에 가기 전에(또는 다 찾은 뒤에) 앞문으로 돌아옴
    ///   → 둘 다 정신력 −2는 0번 칸 복귀 후 "다음 칸 진입 즉시" 적용, 틀린 이상현상은 그대로 다시 등장
    /// - 이상현상을 다 찾은 뒤 뒷문(마지막 칸 끝)으로 나가면 StageCompleted
    ///
    /// 칸 판정은 Trigger 대신 플레이어 x 위치로 계산 (칸 경계에서 왔다 갔다 해도 오판정 안 나도록 여유 margin).
    /// </summary>
    public class RoundManager : MonoBehaviour
    {
        [SerializeField] TrainBuilder train;
        [SerializeField] SanitySystem sanity;
        [SerializeField] PlayerController player;
        [Tooltip("이상현상 후보들 (씬의 Anomalies 오브젝트). 비우면 씬에서 자동 수집")]
        [SerializeField] List<AnomalyBase> anomalies = new();

        [Tooltip("'이상현상을 봤다' 판정에 쓰는 카메라. 비우면 Camera.main")]
        [SerializeField] Camera viewCamera;

        [Header("판정 여유 (units)")]
        [Tooltip("이상현상 위치가 화면 가장자리에서 이만큼 안쪽에 들어와야 '봤다'로 인정")]
        [SerializeField] float viewInset = 0.5f;
        [Tooltip("이상현상 위치를 모를 때만 사용: target 칸에 이만큼 들어가야 '봤다'로 인정")]
        [SerializeField] float seeMargin = 1.5f;
        [Tooltip("다음 칸으로 이만큼 넘어가야 '지나쳤다'로 판정 (경계에서 실수로 한 발 넘어간 건 봐줌)")]
        [SerializeField] float passMargin = 1.0f;

        [Header("개발용")]
        [Tooltip("에디터/개발 빌드에서 F3 = 현재 이상현상 위치 표시 켜기/끄기 (테스트용, 정식 빌드에는 안 나옴)")]
        [SerializeField] bool devHintKey = true;
        bool showHint;
        static GUIStyle hintStyle, hintShadowStyle;

        /// <summary>이상현상을 다 찾고 뒷문으로 나감 → GameManager가 스테이지 클리어 처리</summary>
        public event Action StageCompleted;

        /// <summary>판정 결과 (디버그 · 연출용, A 내부)</summary>
        public event Action<bool> Judged;

        readonly List<AnomalyBase> pool = new();
        readonly Dictionary<AnomalyBase, int> useCount = new();

        // 이번 판 배치표: 찾을 순서대로 이상현상이 들어갈 칸 번호 (예: 1, 3, 3, 4, 5 → 2번 칸은 정상, 3번 칸은 2개)
        readonly List<int> plan = new();
        int slot;                 // plan에서 지금 찾아야 하는 순서
        AnomalyBase lastPicked;   // 같은 칸에 연달아 같은 이상현상이 나오지 않게

        bool running, resetting, pendingPenalty;
        bool leftCar0;      // 이번 회차에 1번 칸 이상으로 나갔는지 (출발 직후 앞문에 닿는 건 무시)
        bool seenTarget;    // 이번 회차에 target 칸의 이상현상이 화면에 보였는지
        int target;         // 이상현상이 켜진 칸 번호. n+1이면 전부 찾음
        AnomalyBase active;

        public int CarCount => train != null ? train.AnomalyCarCount : 0;
        public int FoundCount { get; private set; }
        public int TargetCar => target;
        public bool AllFound => target > CarCount;

        void Awake()
        {
            if (train == null) train = FindAnyObjectByType<TrainBuilder>();
            if (sanity == null) sanity = FindAnyObjectByType<SanitySystem>();
            if (player == null) player = FindAnyObjectByType<PlayerController>();
            if (anomalies.Count == 0) anomalies.AddRange(FindObjectsByType<AnomalyBase>(FindObjectsSortMode.None));
            if (viewCamera == null) viewCamera = Camera.main;
        }

        void OnEnable() => TrainEndTrigger.Reached += OnDoorReached;
        void OnDisable() => TrainEndTrigger.Reached -= OnDoorReached;

        /// <summary>순회 시작 (검표가 끝난 뒤 GameManager가 호출). 열차는 이미 Build된 상태여야 함.</summary>
        public void Begin(StageConfig stage)
        {
            Stop();
            pool.Clear();
            useCount.Clear();
            var ids = stage != null ? stage.anomalyIds : null;
            foreach (var a in anomalies)
            {
                if (a == null) continue;
                if (ids != null && ids.Length > 0 && !ids.Contains(a.Id)) continue;
                pool.Add(a);
                useCount[a] = 0;
            }
            if (pool.Count == 0)
            {
                // 그대로 진행하면 모든 칸을 건너뛰어 바로 클리어되므로 순회를 시작하지 않음
                Debug.LogError("[Round] 사용할 이상현상이 없어 순회를 시작하지 않음 (Anomalies 오브젝트 / StageConfig.anomalyIds 오타 확인)");
                return;
            }

            BuildPlan(stage);
            FoundCount = 0;
            slot = 0;
            lastPicked = null;
            target = plan.Count > 0 ? plan[0] : CarCount + 1;
            pendingPenalty = false;
            ResetRun();
            running = true;
            Debug.Log($"[Round] 순회 시작 — 0번 칸 + {CarCount}칸, 이상현상 {plan.Count}개");
            AssignTarget();
        }

        /// <summary>
        /// 이번 판 배치: 1번~n번 칸 중 정상 칸을 랜덤으로 1~3개(StageConfig) 고르고,
        /// 나머지 칸에 이상현상 n개를 나눠 담음 (모든 이상현상 칸에 최소 1개, 남는 건 랜덤 칸에 추가).
        /// 같은 칸에 2개 이상이면 하나 찾고 돌아온 뒤 같은 칸에 다음 이상현상이 나타남.
        /// </summary>
        void BuildPlan(StageConfig stage)
        {
            plan.Clear();
            int cars = CarCount;
            int total = cars; // 칸 수 = 이상현상 수 (StageConfig.anomalyCount)
            if (cars <= 0) return;

            int min = stage != null ? stage.normalCarMin : 1;
            int max = stage != null ? stage.normalCarMax : 3;
            if (max < min) max = min;
            int normal = Mathf.Clamp(UnityEngine.Random.Range(min, max + 1), 0, cars - 1); // 이상현상 칸은 최소 1칸

            var shuffled = Enumerable.Range(1, cars).OrderBy(_ => UnityEngine.Random.value).ToList();
            var normalCars = shuffled.Take(normal).OrderBy(c => c).ToList();
            var anomalyCars = shuffled.Skip(normal).OrderBy(c => c).ToList();

            var perCar = anomalyCars.ToDictionary(c => c, _ => 1);
            for (int extra = total - anomalyCars.Count; extra > 0; extra--)
                perCar[anomalyCars[UnityEngine.Random.Range(0, anomalyCars.Count)]]++;

            foreach (var c in anomalyCars)
                for (int i = 0; i < perCar[c]; i++) plan.Add(c);

            Debug.Log($"[Round] 배치 — 정상 칸: {(normalCars.Count > 0 ? string.Join(", ", normalCars) : "없음")} / " +
                      $"이상현상: {string.Join(", ", anomalyCars.Select(c => $"{c}번×{perCar[c]}"))}");
        }

        public void Stop()
        {
            running = false;
            if (active != null) active.Deactivate();
            active = null;
        }

        void Update()
        {
            if (devHintKey && (Application.isEditor || Debug.isDebugBuild) && F3Pressed())
            {
                showHint = !showHint;
                Debug.Log($"[Round] 이상현상 위치 표시 {(showHint ? "ON" : "OFF")} (F3)");
            }

            if (!running || resetting || player == null || train == null) return;

            float x = player.transform.position.x;
            int car = train.CarIndexAt(x);

            if (car >= 1)
            {
                leftCar0 = true;
                if (pendingPenalty)
                {
                    // 오답 페널티는 0번 칸 복귀 후 다음 칸에 들어서는 순간 적용 (스크립트 기준)
                    pendingPenalty = false;
                    sanity?.ApplyAnomalyResult(false);
                }
            }

            if (AllFound) return;

            if (!seenTarget && SeesTarget(x)) seenTarget = true;

            // 이상현상이 있는 칸을 그대로 지나침
            if (x > train.CarStartX(target + 1) + passMargin)
                Wrong($"{target}번 칸 이상현상을 지나침", sendBack: true);
        }

        void OnDoorReached(TrainEndTrigger.Side side)
        {
            if (!running || resetting) return;

            if (side == TrainEndTrigger.Side.Return)
            {
                // 출발 직후 앞문에 닿은 건 판정 안 함 (0번 칸 끝에서 1번 칸 이상현상을 보고 돌아온 경우는 판정)
                if (!leftCar0 && !seenTarget) return;

                if (!AllFound && seenTarget) Correct();
                else Wrong(AllFound ? "이상현상을 다 찾았는데 뒤로 돌아감" : "이상현상이 없는데 뒤로 돌아감", sendBack: false);
            }
            else // Exit = 뒷문
            {
                if (AllFound)
                {
                    running = false;
                    Debug.Log("[Round] 이상현상 전부 발견 + 뒷문 통과 → 스테이지 완료");
                    StageCompleted?.Invoke();
                }
                else
                {
                    Wrong("이상현상을 남긴 채 뒷문 도착", sendBack: true);
                }
            }
        }

        void Correct()
        {
            Debug.Log($"[Round] 정답: {target}번 칸 이상현상({(active != null ? active.Id : "-")}) 발견");
            if (active != null) active.Deactivate();
            active = null;

            FoundCount++;
            NextSlot();
            sanity?.ApplyAnomalyResult(true);
            Judged?.Invoke(true);
            ResetRun();

            if (AllFound)
            {
                Debug.Log("[Round] 이상현상 전부 발견 → 마지막 칸 뒷문으로 나가면 스테이지 완료");
                GameEvents.RaiseAllAnomaliesResolved();
            }
            else
            {
                AssignTarget();
            }
        }

        void Wrong(string reason, bool sendBack)
        {
            Debug.Log($"[Round] 오답: {reason} → 0번 칸, 다음 칸 진입 시 정신력 감소");
            pendingPenalty = true;
            Judged?.Invoke(false);
            ResetRun();
            // 틀린 이상현상은 같은 칸에 그대로 다시 등장 (active 유지)

            if (sendBack) SendBackToCar0();
        }

        /// <summary>
        /// 이상현상이 실제로 화면에 보였는지. 칸에 들어간 거리로 판단하면 이전 칸에서 이미 보고
        /// 돌아온 경우를 오답 처리하게 되므로, 이상현상 위치가 카메라 화면 안에 들어왔는지로 판단.
        /// 위치를 알 수 없는 이상현상만 기존 방식(target 칸에 seeMargin만큼 진입)을 사용.
        /// </summary>
        bool SeesTarget(float playerX)
        {
            if (active != null && viewCamera != null && viewCamera.orthographic
                && active.TryGetFocusPoint(out var point))
            {
                float halfWidth = viewCamera.orthographicSize * viewCamera.aspect;
                float camX = viewCamera.transform.position.x;
                return point.x > camX - halfWidth + viewInset
                    && point.x < camX + halfWidth - viewInset;
            }
            return playerX > train.CarStartX(target) + seeMargin;
        }

        // ───────── 개발용: F3 이상현상 위치 표시 ─────────

        static bool F3Pressed()
        {
#if ENABLE_INPUT_SYSTEM
            var kb = UnityEngine.InputSystem.Keyboard.current;
            return kb != null && kb.f3Key.wasPressedThisFrame;
#else
            return Input.GetKeyDown(KeyCode.F3);
#endif
        }

        void OnGUI()
        {
            if (!showHint || !running) return;
            EnsureHintStyles();

            string status = AllFound
                ? "[F3] all anomalies found -> go to the back door"
                : $"[F3] {FoundCount + 1}/{plan.Count}  anomaly: {(active != null ? active.Id : "-")} @ car {target}  |  seen: {(seenTarget ? "YES" : "no")}";
            // 위쪽은 HUD(정신력 바 · 칸 번호)가 있으니 화면 아래 가운데에 표시
            DrawHint(new Rect(0, Screen.height - 50, Screen.width, 40), status);

            // 이상현상 바로 위에 화살표 (화면 안에 있을 때만)
            if (active == null || viewCamera == null || !active.TryGetFocusPoint(out var point)) return;
            Vector3 screen = viewCamera.WorldToScreenPoint(point + Vector3.up * 1.0f);
            if (screen.z < 0) return;
            float guiY = Screen.height - screen.y;
            DrawHint(new Rect(screen.x - 150, guiY - 40, 300, 40), $"V {active.Id} V");
        }

        static void EnsureHintStyles()
        {
            if (hintStyle != null) return;
            hintStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 22,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
            };
            hintStyle.normal.textColor = new Color(1f, 0.2f, 0.2f);
            hintShadowStyle = new GUIStyle(hintStyle);
            hintShadowStyle.normal.textColor = Color.black;
        }

        static void DrawHint(Rect rect, string text)
        {
            var shadow = new Rect(rect.x + 2, rect.y + 2, rect.width, rect.height);
            GUI.Label(shadow, text, hintShadowStyle);
            GUI.Label(rect, text, hintStyle);
        }

        void ResetRun()
        {
            leftCar0 = false;
            seenTarget = false;
        }

        void SendBackToCar0()
        {
            if (SceneFader.IsTransitioning)
            {
                TeleportToSpawn(); // 이미 다른 페이드 중이면 바로 이동
                return;
            }
            resetting = true;
            player.Lock();
            SceneFader.FadeOutIn(
                onBlack: TeleportToSpawn,
                onDone: () =>
                {
                    player.Unlock();
                    resetting = false;
                });
        }

        /// <summary>플레이어를 0번 칸 출발 위치로 (GameManager도 스테이지 시작 때 사용)</summary>
        public void TeleportToSpawn()
        {
            if (player == null || train == null) return;
            var pos = new Vector3(train.SpawnX, player.transform.position.y, player.transform.position.z);
            var body = player.GetComponent<Rigidbody2D>();
            if (body != null)
            {
                body.linearVelocity = Vector2.zero;
                body.position = pos;
            }
            player.transform.position = pos;
            var cam = FindAnyObjectByType<CameraFollow2D>();
            if (cam != null) cam.SnapToTarget();
        }

        /// <summary>배치표의 다음 순서로. 다 찾았으면 target = 마지막 칸 + 1</summary>
        void NextSlot()
        {
            slot++;
            target = slot < plan.Count ? plan[slot] : CarCount + 1;
        }

        void AssignTarget()
        {
            while (slot < plan.Count)
            {
                var car = train.Cars.Count > target ? train.Cars[target] : null;
                bool sameCar = slot > 0 && plan[slot - 1] == target;
                var pick = Pick(car, sameCar ? lastPicked : null);
                if (pick != null)
                {
                    active = pick;
                    lastPicked = pick;
                    useCount[pick]++;
                    pick.Activate(car);
                    Debug.Log($"[Round] {FoundCount + 1}/{plan.Count}번째 이상현상 → {target}번 칸 ({pick.Id})");
                    return;
                }
                // 이 칸에 맞는 이상현상이 없음 → 이 순서는 건너뜀 (경고만)
                Debug.LogWarning($"[Round] {target}번 칸에 배정할 수 있는 이상현상이 없음 → 이 순서는 건너뜀");
                FoundCount++;
                NextSlot();
            }
            GameEvents.RaiseAllAnomaliesResolved();
        }

        /// <summary>
        /// 덜 나온 이상현상부터 골고루 (같은 횟수면 랜덤).
        /// avoid: 같은 칸에서 방금 나온 이상현상 — 다른 후보가 있으면 피함
        /// </summary>
        AnomalyBase Pick(TrainCar car, AnomalyBase avoid = null)
        {
            if (car == null) return null;
            var candidates = pool.Where(a => a.CanApplyTo(car)).ToList();
            if (avoid != null && candidates.Count > 1) candidates.Remove(avoid);
            if (candidates.Count == 0) return null;
            int min = candidates.Min(a => useCount[a]);
            var least = candidates.Where(a => useCount[a] == min).ToList();
            return least[UnityEngine.Random.Range(0, least.Count)];
        }
    }
}
