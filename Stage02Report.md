# Stage02 제작 및 검증 보고서

작업일: 2026-12-13 / Unity 6000.4.1f1

Stage02는 `Assets/Scenes/Stage02.unity`를 열고 Play로 실행한다. 현재 Editor에 이 씬이 저장된 상태로 열려 있으며 Play Mode는 종료했다. 빌드 목록은 SampleScene(index 0)을 유지하고 Stage02(index 1)를 추가했다. 스테이지 간 전환은 구현하지 않았다.

## A. 생성·수정 파일

신규:
- `Assets/Scenes/Stage02.unity` 및 `.meta`
- `Assets/Data/Stage02_NavMesh.asset` 및 `.meta`
- `Assets/Materials/Stage02_A_Lobby.mat`, `Stage02_B_Office.mat`, `Stage02_C_SecurityCorridor.mat`, `Stage02_D_CentralHall.mat`, `Stage02_Walls.mat`, `Stage02_Cover.mat`, `Stage02_Exit.mat` 및 각각의 `.meta`
- `AgentScripts/BuildStage02.cs`: 일회성 제작 도구. 기존 Stage02가 있거나 활성 씬이 미저장 상태이면 중단한다. 기존 씬을 덮어쓰지 않는다.
- `AgentScripts/VerifyStage02.cs`: 진행·적·Stage01 회귀 검증
- `AgentScripts/Stage02CombatChecks.cs`: 이동·카메라·사격·이펙트·오디오 이벤트 검증
- `Stage02PlayModeEvidence.txt`, `Stage02CombatEvidence.txt`: 최종 실제 실행 결과
- `Screenshots/Stage02_Start.png`, `Screenshots/Stage02_Overview.png`
- `Stage02Report.md`

수정:
- `Assets/Scripts/StageHUD.cs`: 하드코딩된 제목을 `stageTitle`로 변경. 기본값 `STAGE 01` 유지, Stage02만 `STAGE 02` 지정. 결과 화면 동작 변경 없음.
- `ProjectSettings/EditorBuildSettings.asset`: 기존 항목 다음에 Stage02 추가.

작업 전 Git 상태는 미추적 `.claude/`만 존재했다. 해당 폴더를 보존했다. reset/clean 및 커밋은 수행하지 않았다. 최종 Git diff에서 기존 추적 파일의 실질 변경은 위 두 파일뿐이다.

## B. 맵 구성

바닥 60m(X) × 40m(Z), X=-30~30, Z=-20~20. 외벽 두께 1m, 높이 4m. 제안 크기를 변경하지 않았다. 외벽 안쪽은 59m × 39m이며 장식용 천장은 없다.

|구역|위치와 구성|연결|
|---|---|---|
|A 로비|남서쪽, 시작점 (-24, 0.1, -17), 안내 데스크, 진입 차폐벽, 기둥|서쪽 4m 통로로 B|
|B 사무실|북서쪽, 책상 4개, 중앙 파티션, 좌우 이동 통로|중앙 8m 개구부로 C|
|C 보안 복도|북동쪽, 직선 벽을 따라 이동하는 통로와 양끝 측면 연결, 기둥·낮은 엄폐물|동쪽 6m 개구부로 D|
|D 중앙 홀|남동쪽, 넓은 공간, 기둥 2개와 엄폐물 2개|남동쪽 E|
|E 탈출|중심 (25, 1, -17), 6×3×4m 트리거, 녹색 바닥 표시|전멸 후 진입|

기본 Cube와 기존 목표 비콘을 사용했다. 구역별 임시 머티리얼만 추가했다. 외부 다운로드·신규 캐릭터·무기·AI·스킬·최종 아트 작업은 없다.

## C. 적 배치

기존 `BasicRangedEnemy.prefab` 인스턴스 10기. 아래는 설계 X/Z 좌표이며 실제 Y는 새 NavMesh에 샘플링했다. 생성 마커를 씬에 보존했다.

|구역|적|X/Z|
|---|---|---|
|A|A1, A2|(-21,-5), (-5,-5)|
|B|B1, B2, B3|(-24,10), (-8,10), (-5,17)|
|C|C1, C2, C3|(6,12), (19,12), (24,4)|
|D|D1, D2|(10,-6), (23,-7)|

A의 두 적은 북쪽을 향하며 시작점과 분리했다. 시작 직후 두 적 동시 공격이 없음을 검사했다. 순찰이 진행되면 기존 AI 규칙대로 탐지·접근한다. HP 100, 순찰 반경 5m, FOV 50°(좌우 25°), 공격 거리 8m, 간격 1초, 피해 10은 기존 공유 설정 그대로다.

## D. NavMesh·장애물

`Stage02_Facility_60x40` 아래 물리 Collider를 수집하는 독립 NavMeshSurface를 사용한다. voxel 0.1m, 데이터는 Stage02 전용 에셋이다. Stage01 데이터는 수정하지 않았다.

- 10기 모두 NavMesh 위 초기화 및 순찰 경로 선택 PASS.
- 시작점에서 모든 적 및 A~E 대표 지점까지 완전한 NavMesh 경로 PASS.
- 실제 CharacterController.Move로 B→C→D→E 경로를 따라 이동 PASS.
- 서쪽 외벽 충돌로 플레이어 통과 차단 PASS.
- 안내 데스크에 대한 소총 hitMask 가슴 높이 ray 차단 PASS.
- 어깨 카메라 기존 충돌 계산이 외벽 앞에서 수축 PASS.
- 추적 후 공격 거리 진입 PASS.

전체 벽면·모든 카메라 각도·장시간 순찰 조합을 전수 검사한 것은 아니다. 엄폐물 차단은 대표 물리 ray 및 경로 검사로 확인했다. 새 바닥/벽에는 기존 ImpactAudioSurface 분류를 지정했다.

## E. StageManager

기존 StageManager가 씬의 EnemyHealth 배열을 구독하므로 코드 수정 없이 10기를 연결했다. 플레이어·카메라·HUD·오디오 구성은 기존 씬 복제본을 사용한다. 기존 씬의 실제 이름은 `SampleScene`이며 루트가 `Stage01_Prototype`, `Stage01_Enemies`, `Stage01_Progression`이다.

적 생존 중 실제 트리거 진입 차단, 전멸 시 목표 전환, 전멸 이후 실제 탈출 트리거 진입에 의한 STAGE CLEAR, 클리어 중복 방지, 같은 프레임의 GAME OVER 우선, 클리어/사망 후 실제 재시작 버튼 이벤트를 통한 씬 재로드 및 10기 복원 모두 PASS.

## F. 실제 Play Mode 결과

최종 실행: 진행 검증 63 PASS + 전투 추가 검증 15 PASS = **78 PASS / 0 FAIL**.

|분류|결과|검증 방식|
|---|---|---|
|씬·플레이어·카메라·HUD·10기|PASS|실제 씬 로드, 런타임 상태와 화면 캡처|
|전 구역 이동|PASS|NavMesh 경로 + CharacterController 물리 이동|
|10기 순찰|PASS|각 에이전트 바인딩 및 실제 순찰 경로 선택 확인|
|10기 공격·피격·사망|PASS|각 적 앞 유효 시험 위치로 플레이어 이동, 실제 AI 사격, 피해 API와 사망 상태 확인|
|추적|PASS|11m 이격 상태에서 실제 이동 후 공격 확인|
|소총 사격·처치|PASS|기존 Fire 경로 호출로 실제 ray 피해 10회, 적 HP 0 확인|
|재장전|PASS|기존 BeginReload 호출 및 실제 시간 경과 후 탄창 복원|
|이펙트|PASS|소총 총구/캐릭터 피격 및 권총 총구 이벤트 카운터|
|전투 사운드|부분 PASS|기존 소총·권총 오디오 재생 이벤트 확인. 청감 검증 미실시|
|클리어·사망·재시작|PASS|실제 트리거, 결과 UI, 씬 재로드|
|Stage01 영향 항목|PASS|7기·HUD·조기 탈출 차단·전멸 목표·클리어·재시작|
|수동 WASD/마우스 연속 플레이|미검증|자동화는 이동·사격 API와 런타임 상태를 이용함|
|모든 벽/엄폐물/카메라 각도|미검증|대표 지점 검사만 수행|
|사운드 청감·전체 애니메이션/IK 품질|미검증|기존 자산/코드 보존, 전체 기능 재검증 범위 제외|
|독립 실행 빌드|미검증|씬 등록과 Editor 재시작 로딩 확인, 실행 파일 빌드는 미실시|

초기 검사에서 A2 시험 위치가 장애물에 가려 공격을 확인하지 못했다. 유효 시야의 시험 위치를 탐색하도록 검증 코드를 조정 후 통과했다. 소총 검사도 기존 피해량(발당 10)에 맞춰 100 HP를 소진하도록 조정했다. 재장전 검사에서 시험용으로 껐던 PlayerMovement를 정상 활성 상태로 복원하여 통과했다. 이 과정에서 AI·무기 스펙을 변경하지 않았다.

검증 도구는 `AgentScripts`에 있어 게임 빌드에 포함되지 않는다. 테스트 시의 무적·이동·피해 주입·카메라 변경은 Play Mode에만 적용됐고 씬에 저장하지 않았다.

## G. Stage01 보존

Git diff로 `SampleScene.unity`, `Stage01_NavMesh.asset`, `Player.prefab`, `BasicRangedEnemy.prefab`, `StageManager.cs` 변경 없음 확인. Stage01 빌드 순서 유지. HUD 기본 제목도 STAGE 01 유지. 기존 클리어 화면 및 전환 버튼을 변경하지 않았다. 기존 미해결 C-1 이동 애니메이션과 피격음 가청성은 수정하지 않았다.

## H. 신규 오류·경고

최종 Unity 콘솔: 오류 0, 경고 0, 컴파일 실패 없음. Git CLI에서는 사용자 전역 ignore 파일 접근 권한과 LF/CRLF 안내가 출력됐으나 프로젝트 조회·diff에는 성공했다. Unity CLI는 PATH에서 발견되지 않아 연결된 Unity 도구로 Editor를 제어했다.

## I. 기존 시스템 충돌

검증 범위에서 신규 충돌 없음. 출력 제한기, 전투 오디오, 애니메이션, IK, 무기 및 AI 코드는 그대로 유지. 공용 런타임 변경은 StageHUD 제목을 씬별로 지정하는 필드뿐이다.

## J. Blender 교체 대상과 계층

`Stage02_Facility_60x40` 아래 A_Lobby / B_Office / C_SecurityCorridor / D_CentralHall을 구분하고 각각 Collision_PrimitiveBlockout / Decoration_VisualOnly를 분리했다. E_Exit에는 시각 표시, Boundary_Collision에는 외벽과 구역 분리벽이 있다. 적과 진행 오브젝트는 별도 루트다.

교체 대상: 바닥 타일/슬래브, 외벽·내벽·출입 통로 프레임, 로비 기둥·안내 데스크·진입 차폐벽, 사무실 책상·파티션, 보안 복도 벽·기둥·측면 엄폐물, 중앙 홀 기둥·엄폐물, 탈출 바닥 표시·비콘. 모델은 Decoration_VisualOnly 아래 배치하고 기존 충돌체를 유지하거나 새 충돌체로 명시적으로 교체한 뒤 Stage02 NavMesh만 재베이크한다. PlayerSpawn, EnemySpawnMarkers, Stage02_ExitTrigger 및 진행 참조는 보존한다.
