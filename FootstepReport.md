# AllKill 플레이어·경호원 발소리 구현

2026-12-13 KST. Unity 실제 Play Mode 검사 완료 후 종료했다. **26 PASS / 2 FAIL**이며 두 FAIL은 기존 전투 혼합 출력의 포화 검사(발소리 제외/포함)다. 발소리 기능 검사는 통과했다. 실제 청취 품질과 정확한 발바닥 접촉 동기화는 미검증이다.

## A. 선택 AudioClip 및 조사

`Classic Footstep SFX`에서 실제 임포트된 AudioClip **61개**, 그중 `Floor_step` 단발 **21개**를 확인했다. 모든 파일의 실제 길이와 Peak는 [ClipInventory.txt](FootstepEvidence/ClipInventory.txt)에 기록했다. 실내 단단한 바닥에 해당하는 Floor 계열을 사용하고, 달리기 루프·숲·바위·슬라이딩 클립은 연결하지 않았다.

| 파일 경로 | 길이 | 원본 Peak | 피크 10% 도달 시작 |
|---|---:|---:|---:|
| Assets/Classic Footstep SFX/Floor/Floor_step0.wav | 0.50초 | 0.25238 | 29.73ms |
| Assets/Classic Footstep SFX/Floor/Floor_step1.wav | 0.50초 | 0.29739 | 5.17ms |
| Assets/Classic Footstep SFX/Floor/Floor_step4.wav | 0.50초 | 0.30194 | 4.66ms |
| Assets/Classic Footstep SFX/Floor/Floor_step18.wav | 0.50초 | 0.24603 | 8.39ms |
| Assets/Classic Footstep SFX/Floor/Floor_step20.wav | 0.50초 | 0.33340 | 1.36ms |

모두 48kHz stereo이며 단발 접촉 후보 중 비교적 낮고 유사한 피크를 골랐다. 5개 순환 재생, 캐릭터별 시작 인덱스 분산, pitch 1 유지. 별도 달리기 단발 세트는 사용하지 않고 기존 걷기·달리기 애니메이션의 발 접촉 간격으로 구분한다. 최종 음색 적합성은 청취 미검증이다. 다운로드·클립 편집 없음.

실제 이동 클래스는 `PlayerMovement`다. 플레이어 Controller는 `Assets/Animations/PlayerLocomotion.controller`, 적은 `Assets/Animations/EnemyLocomotion.controller`다. 두 Animator는 Humanoid이며 이동 클립에 기존 AnimationEvent는 없다. Walk 길이 0.8초, Run 0.6초를 확인하고 양발 본을 61개 지점에서 샘플링했다. 실제 재생 속도는 기존 Blend Tree TimeScale 및 WalkRate/RunRate를 따른다. 플레이어 WalkRate/RunRate는 4/6.5m/s, 적 애니메이션 기준 속도는 2.01/4.02m/s다. 실제 적 AI 속도는 순찰 1.5, 추적 3m/s로 유지한다.

## B. 신규·수정 파일

- 신규 `Assets/Scripts/CharacterFootstepAudio.cs` 및 Unity meta.
- 수정 `Assets/Prefabs/Player.prefab`, `Assets/Prefabs/BasicRangedEnemy.prefab`: 발소리 컴포넌트와 전용 자식 AudioSource 각 1개 추가.
- 신규 `AgentScripts/FootstepSetup.cs`: 반복 실행해도 컴포넌트/Source를 중복 생성하지 않는 구성 도구.
- 신규 검사 도구: `FootstepVerification.cs`, `FootstepAdditionalChecks.cs`, `FootstepTimingProbe.cs`, `FootstepBlockedPathProbe.cs`, `FootstepMixAnalysis.cs` (모두 AgentScripts 아래).
- 증거 `FootstepEvidence/`, 본 보고서.

기존 런타임 스크립트 **65개 모두 해시 동일**. FBX·Animator Controller·Blend Tree·기존 AudioClip·씬은 수정하지 않았다. 검사용 벽/장치/Source는 런타임 임시 객체이며 Play 종료로 제거됐다.

## C. 플레이어 검증

실제 InputSystem 이동 입력으로 검사했다. 조준 상태는 기존 `SetAiming(true)` API로 설정했다. 기존 게임에서 숄더뷰 전환 자체가 조준 속도 상태를 설정하는 것은 아니다.

| 항목 | 결과 및 실측 |
|---|---|
| Idle | 요청 증가 없음, Source 정지 PASS |
| Walk / 탑뷰 | 2.2초간 11회, 4.00m/s, Peak 0.15003 PASS |
| Run | 2.2초간 13회, 6.50m/s, Peak 0.15003 PASS |
| Aim Move / 숄더뷰 | 2.2초간 7회, 2.4998m/s PASS |
| Shooting Move | 실제 총 발사 수 증가 및 발소리 6회, 4.00m/s PASS |
| 이동 종료 | 감속 종료 후 추가 요청 없음, Source 중단 PASS |
| 실제 Collider 벽에 막힘 | 실제 이동 정지 후 요청 없음 PASS |
| GAME OVER / STAGE CLEAR | 발소리 중단 PASS |
| Restart | 새 컴포넌트 정상 재생, 중복 Source 없음 PASS |

걷기 출력의 프레임 샘플 RMS는 0.01544, 달리기 0.01519, 조준 이동 0.01280이었다. 실제 출력 이벤트와 PCM 양쪽을 검사했다.

## D. 적 검증

- 7기 실제 순찰: 모든 개체에서 독립적인 발소리 요청 확인 PASS. 초기 먼 거리 순찰은 Listener 출력 0이었으므로 이를 청취/출력 PASS로 취급하지 않았고 별도 근거리 검사를 수행했다.
- 실제 피해 인지 후 추적: 발소리 3회 및 Source Peak 0.05555 확인 PASS.
- 근거리 7기 동시 추적 이동: 개별 4–5회, 합산 Peak 0.08269, RMS 0.00752 PASS. 검사 구간의 다른 소리만 임시 mute하여 발소리를 분리했다.
- 정지, 사망 후 신규 요청 및 재생 중단 PASS.
- NavMesh 이동 의도/velocity가 있어도 실제 transform 이동이 없으면 무음 PASS.
- 실제 carving 장애물로 막은 경로의 PathPartial·변위 0 상태에서 무음 PASS. 이 검사는 AI의 새 경로 선택을 막고 NavMeshAgent에 직접 목적지를 준 격리 검사다.
- 실제 GAME OVER → Restart 후 7기 모두 순찰 발소리 정상, 전용 Source 총 8개 유지 PASS.

## E. 걷기·달리기 및 접지 동기화

`LateUpdate` 실행 순서 500에서 최종 애니메이션의 양발 본을 읽는다. 발이 기준 저점보다 5.5cm 이상 올라갔다가 저점 +2.5cm 접촉 구간으로 내려오면 1회 요청한다. 실제 지상 이동, 최소 이동 거리, 최소 간격을 함께 검사한다. 입력만 있거나 애니메이션만 재생되는 정지 상태는 재생하지 않는다. 본·IK·루트·Animator 파라미터는 쓰지 않는다.

실제 이동별 발 접촉 간격이 바뀌며 5종 클립을 순환한다. 정지·죽음·결과 화면·비활성화에서는 해당 캐릭터 Source만 중단한다. FBX에 이벤트를 삽입하지 않았다.

플레이어 1,038프레임의 양발 위치를 별도로 기록했다. 발소리 요청은 검출된 접촉 구간 진입과 같은 프레임이었다. 독립적으로 찾은 이후 발목 본 최저점 대비 요청 시점은 걷기 평균 **80.1ms 전**(77.0–82.5ms, 15회), 달리기 평균 **43.3ms 전**(15.7–51.9ms, 12회)이었다. 최저점은 실제 발바닥 충격 순간과 동일하지 않으므로 **정확한 접지 동기화 PASS로 해석하지 않는다**.

클립 내부 시작 지연 1.4–29.7ms 및 DSP buffer 1024/48000Hz(약 21.3ms)가 추가된다. 실제 장치 출력 지연은 측정하지 않았다. 모든 방향·경사면에서의 발바닥 접촉 오차, 적의 정확한 접지 오차, 청각적 자연스러움은 미검증이다. 기존 C-1 문제는 수정/실패 판정 대상에서 제외했다.

## F. 3D 오디오·볼륨

| 대상 | Volume | Spatial Blend | 거리 |
|---|---:|---:|---|
| 플레이어 | 0.45 | 0 | 2D |
| 적 | 0.35 | 1 | Linear, Min 2m / Max 15m |

Play On Awake Off, Loop Off, Doppler 0. 클립·Volume·거리·접촉 임계값은 Inspector에서 수정 가능하다. Source 8개를 재사용하고 PlayOneShot으로 이동 중 잔향 중첩을 허용한다. 발걸음마다 Instantiate/Destroy하지 않고 이벤트 구독도 없어 중복 등록이 없다. 기존 ImpactAudioPool과 독립적이며 AudioListener는 기존 **1개**다.

적 설정의 동일 클립 거리 검사 Peak: 2m **0.11677**, 8m **0.06288**, 14m **0.00898**, 16m **0**. PASS.

## G. 동시 재생·혼합 포화

발소리 7기 실제 이동만의 출력은 Peak 0.08269로 포화 없음.

Play Mode에서 동일 스케줄의 소총 1회 + 권총 7회 + 플레이어 피격 7회를 2D 무감쇠로 재생한 보수적인 근거리 스트레스 검사:

| 조건 | 출력 Peak | 출력 RMS | 결과 |
|---|---:|---:|---|
| 발소리 제외 | 1.0 | 0.13248 | FAIL |
| 발소리 8개 추가 | 1.0 | 0.13379 | FAIL |

이것은 기존 실제 전투에서 확인된 포화와 구분되는 **결정적 클립 합산 검사**이며, AI 이벤트 타이밍 편차 없이 추가 음원의 영향을 비교한다.

클리핑 이전 원본 PCM 계산에서는 같은 시작 시점의 경우 위상 상쇄로 Peak 2.493 → 2.419였으나, 발소리 시작 시점을 ±250ms/10ms 간격으로 바꾸면 최악 Peak **2.609**, 상한 초과 샘플 비율 **1.311% → 최대 1.378%**였다. 따라서 **발소리가 기존 혼합 포화를 악화시킬 수 있다**. 모든 실제 플레이에서 악화되지 않는다고 보장할 수 없다. 이번 범위에서 다른 소리의 Gain·Master·Mixer를 변경하지 않았다.

## H. Play Mode PASS / FAIL / 미검증

- 기록된 검사 **26 PASS / 2 FAIL**, DONE 표식 제외. PASS 중 1건은 타이밍 데이터 수집 성공이며 정확한 접지 일치 PASS가 아니다.
- FAIL 2건은 위 혼합 포화 검사. 기존 포화 미해결이며 발소리 추가 영향까지 보고했다.
- 최종 Unity Console 컴파일 오류 **0**, 경고 **0**, 신규 게임 NullReferenceException **0**. 임시 검사 스크립트의 미사용 필드 경고는 수정 후 diagnostics=[] 확인. 임시 PCM 분석의 정수 곱셈 오버플로로 생긴 IndexOutOfRange는 분석 코드의 double 변환으로 수정하고 재실행했다. 런타임 제품 코드 문제는 아니다.
- 실제 음질·반복 자연스러움·발 접촉과의 체감 동기화: 미검증.
- Play Mode 종료, sceneDirty=false.

기록: [기본 검사](FootstepEvidence/Checks.txt), [출력/거리 검사](FootstepEvidence/AdditionalChecks.txt), [경로/재시작 검사](FootstepEvidence/BlockedPathChecks.txt), [접지 측정](FootstepEvidence/TimingAnalysis.json), [포화 분석](FootstepEvidence/PreclipMix.txt).

## I. 기존 시스템 충돌 여부

기존 이동·가감속·회전·카메라·AI·사격·재장전·애니메이션·IK·파티클·HUD·StageManager 코드 변경 없음. 신규 발소리는 관찰만 하며 이동을 제어하지 않는다. Game View에서도 기존 캐릭터와 HUD 렌더링을 확인했다.

소총 Volume 0.60, 권총 0.75, 재장전 0.70, 벽 0.45/바닥 0.40/공통 Gain 0.10 유지. 피격 Gain은 이번 대화에서 사용자가 확인한 **현재 저장값 플레이어 0.905995 / 적 1.443373**을 유지했다. 0.4로 되돌리지 않았다. 기존 믹싱 구조 유지.

## J. 남은 품질 문제

- 본 높이 기반 접촉은 근사치다. 발바닥 메시 접촉과 정확히 일치하는지 및 모든 방향의 자연스러움은 추가 청취·시각 검토 대상이다.
- 기존 빠른 이동 애니메이션 배율을 그대로 따라 걷기에서도 발소리 간격이 짧다. 이번에 애니메이션 배율을 바꾸지 않았다.
- 기존 혼합 포화가 남아 있고 발소리 합산으로 증가할 수 있다.
- 실제 청취를 하지 않았으므로 소리의 적합성·자연스러움은 PASS가 아니다.
