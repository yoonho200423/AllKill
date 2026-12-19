# Stage01 → Stage02 전환 보고서

2026-12-13 / Unity 6000.4.1f1

## A. 변경 파일

이번 작업에서 수정:
- `Assets/Scripts/StageManager.cs`: 선택적 다음 씬 경로, 다음 스테이지 로드, 공통 Single 비동기 로더, 로딩 상태/중복 호출 방지.
- `Assets/Scripts/StageHUD.cs`: 기존 uGUI 패널에 다음 버튼 추가, 다시 하기 문구, 상태별 표시·배치·입력 잠금. 앞선 작업의 stageTitle 변경 보존.
- `Assets/Scenes/SampleScene.unity`: nextStageScenePath를 `Assets/Scenes/Stage02.unity`로 지정. 저장 시 기존 기본 제목 `STAGE 01`도 직렬화됨. 씬 diff는 이 두 줄뿐이다.
- `AgentScripts/BuildStage02.cs`: 향후 Stage01 복제로 Stage02를 다시 생성할 때 다음 씬 경로를 빈 값으로 초기화. 기존 제작 코드를 보존한 한 줄 보완.

신규:
- `AgentScripts/VerifyStageTransition.cs`
- `AgentScripts/VerifyTransitionLayout.cs`
- `StageTransitionEvidence.txt` (51 PASS)
- `StageTransitionLayoutEvidence.txt` (10 PASS)
- `Screenshots/Transition_SampleScene_{640x480,1280x720,1920x1080,2520x1080}.png`
- `Screenshots/Transition_Stage02_{640x480,1280x720,1920x1080,2520x1080}.png`
- `StageTransitionReport.md`

작업 전 존재했던 Stage02 제작 결과, StageHUD·빌드 목록 미커밋 변경, `.claude/` 등은 보존했다. Git reset/clean/커밋 없음. 이번 작업에서는 Stage02 씬 파일·NavMesh·프리팹·전투 및 오디오 설정을 변경하지 않았다.

## B. Stage01 클리어 UI

Stage01의 실제 씬은 `Assets/Scenes/SampleScene.unity`. 기존 STAGE CLEAR 패널 아래 왼쪽 `다시 하기`, 오른쪽 `다음 스테이지`를 표시한다. 두 버튼은 300×76 기준 크기, 중심 X=-165/+165, Y=-100으로 배치한다. 기존 CanvasScaler를 그대로 사용한다. 클리어 전에는 다음 버튼이 표시되지 않는다.

## C. Stage02 클리어 UI

Stage02의 다음 씬 경로는 기본 빈 값이다. STAGE CLEAR에서는 중앙 `다시 하기`만 표시한다. 다음 씬 로드 메서드를 직접 호출해도 아무 동작을 하지 않는다. Stage03 경로·오브젝트·기능은 추가하지 않았다.

## D. 전환 방식

StageManager의 직렬화 필드 `nextStageScenePath`로 씬별 진행 대상을 지정한다. 이후 추가 스테이지는 실제 씬과 빌드 등록을 준비한 뒤 해당 필드에 경로를 연결할 수 있다.

다음 버튼은 Cleared 상태에서만 유효하다. SceneUtility.GetBuildIndexByScenePath와 Application.CanStreamedLevelBeLoaded로 현재 빌드 목록의 실제 로드 가능 여부를 확인한다. 자기 자신을 다음 씬으로 지정한 경우도 거부한다. 실패 시 기존 결과 패널에 오류 문구를 표시하고 재시도/재시작이 가능하다.

로드 전 동기적으로 LoadingNextStage 상태로 바꾸고 두 버튼을 비활성화한다. 기존 결과 상태에서 전투 입력은 이미 잠겨 있다. LoadSceneAsync(index, LoadSceneMode.Single)로 로드하여 이전 씬의 플레이어·적·HUD·오디오를 제거하고 새 씬의 Awake/OnEnable/Start로 초기화한다. 새 전역 매니저나 DontDestroyOnLoad 오브젝트는 추가하지 않았다. 빌드 목록은 기존 SampleScene index 0 / Stage02 index 1을 그대로 사용한다.

StageManager 공용 코드 수정 이유: UI 버튼에서 안전하게 다음 씬으로 이동하려면 클리어 상태 검사·빌드 경로 검증·중복 호출 잠금이 필요하기 때문이다. 기존 재시작도 같은 로더를 사용하도록 묶었으며, 적 집계·목표 활성화·클리어 조건·사망 우선 처리 코드는 바꾸지 않았다.

## E. 다시 하기

기존 RestartStage가 활성 씬의 buildIndex를 사용한다. Stage01/Stage02 및 각 씬의 클리어/GAME OVER에서 모두 현재 씬으로 복귀한다. HP 100, 탄약 30, 적 7/10기, 초기 목표/HUD, 활성 플레이어 이동·무기·카메라를 확인했다. Stage01의 기존 시작 위치와 카메라 설정은 그대로 보존했다.

## F. GAME OVER

기존 패널과 사망 우선순위를 유지한다. 양쪽 스테이지 모두 다음 버튼을 숨기고 다시 하기만 제공한다. 같은 프레임에 클리어 요청과 플레이어 사망을 발생시킨 검사에서도 GAME OVER만 표시됐다.

## G. Play Mode 검증

**자동 검사 61 PASS / 0 FAIL. 실제 마우스 클릭 5개 경로 PASS.**

|검사|결과|방법|
|---|---|---|
|Stage01 로드·7기·조기 탈출 차단·목표 활성화·클리어|PASS|실제 Play Mode에서 피해 API 및 물리 트리거 진입|
|Stage01 클리어의 두 버튼·한국어 문구|PASS|런타임 UI 검사 및 실제 화면 확인|
|Stage01 클리어 → 다시 하기|PASS|onClick 자동 검사 + OS 마우스 클릭|
|Stage01 GAME OVER → 다시 하기|PASS|onClick 자동 검사 + OS 마우스 클릭|
|Stage01 다음 스테이지 → Stage02|PASS|onClick 자동 검사 + OS 마우스 클릭|
|Stage02 로드·시작 위치·10기·HP/탄약/HUD 초기화|PASS|전환 직후 상태 검사|
|Stage01 오브젝트 잔류 없음|PASS|기존 플레이어 파괴와 Stage01 루트 제거 확인|
|중복 로드 방지|PASS|연속 Next/Restart 호출 시 sceneLoaded 1회, 버튼 잠금|
|누락된 다음 씬 대응|PASS|시험용 잘못된 경로를 런타임에 주입, 로드 없이 오류 UI 유지|
|Stage02 전멸·목표 진입·클리어·다음 버튼 없음|PASS|물리 진입 자동 검사 및 실제 UI 확인|
|Stage02 클리어 → 다시 하기|PASS|onClick 자동 검사 + OS 마우스 클릭|
|Stage02 GAME OVER → 다시 하기|PASS|onClick 자동 검사 + OS 마우스 클릭|
|사망/클리어 동시 처리|PASS|같은 프레임 사망 우선 검사|
|반복 진행 시나리오|PASS|Stage01 클리어→Stage02→사망→재시작→클리어→재시작|
|중복 플레이어 진행/UI/오디오 소유자|PASS|각 초기화마다 StageManager/HUD/EventSystem/AudioListener/출력 제한기 각각 1개 확인|
|로드 후 전투/사운드/이펙트 간단 검사|PASS|두 씬에서 기존 Fire 메서드 호출, 사격 수·총구 이펙트·총기 오디오 재생 이벤트 확인|
|해상도 변경|PASS|실제 Game View 640×480, 1280×720, 1920×1080, 2520×1080에서 두 씬 버튼 경계·화면 이탈·겹침 검사|
|전체 전투·애니메이션·사운드 청감|미검증|요청한 범위에 따라 전체 재검증 제외|
|별도 실행 파일 빌드|미검증|Editor Play Mode 및 빌드 등록을 이용한 로드만 검사|

실제 클릭 검증은 computer-use의 Windows 마우스 입력으로 실행했다. 결과 상태를 만드는 적 처치/플레이어 사망은 시험 API로 준비했으며, 수동 전투로 각 씬을 클리어한 것은 아니다. 실제 클릭은 3840×2160 Game View가 Editor 창 안에 축소 표시된 상태에서 수행했다. 다른 4개 해상도는 레이아웃 자동 검증이다.

## H. 기존 기능 충돌

검증 범위에서 충돌 없음. Stage01 적 7기 / Stage02 적 10기 및 클리어 조건 그대로. 이동·카메라·무기·AI·피격·애니메이션·이펙트·소리·NavMesh·구조물 코드를 변경하지 않았다. 출력 제한기 값 .89 / 5ms / 80ms 보존 및 매 로드 1개 확인.

프로젝트 내 DontDestroyOnLoad 호출은 기존 검증용 스크립트들에 있으며 이 검사에서 씬에 붙이지 않았다. 실제 유지 루트에는 Unity의 `[Debug Updater]`만 있었다. 게임용 영구 객체와 별도 이벤트 버스를 새로 만들지 않았다. StageManager의 기존 Unsubscribe와 HUD 버튼 리스너 해제를 유지하고 다음 버튼 해제를 추가했다.

## I. 오류·경고

스크립트 컴파일 성공. 최종 Unity 콘솔 오류 0 / 경고 0. NullReferenceException 및 중복 AudioListener 경고 없음. Git 전역 ignore 접근 권한 및 줄바꿈 안내는 기존 환경 메시지이며 Unity 오류가 아니다.

## J. 남은 사항

확인한 범위에서 미해결 결함 없음. 독립 빌드에서의 입력 및 장시간 반복 플레이는 미검증이다. 추가 스테이지·메인 메뉴·저장 시스템·새 전투 기능은 구현하지 않았다. Editor는 작업 종료 시 SampleScene을 열어 둔 Play Mode 종료 상태이며 씬 저장 완료다.
