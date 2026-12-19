# Stage02 바닥 FBX 적용 1차

2026-12-13 / Unity 6000.4.1f1

## A. 발견한 FBX

공통 경로: `Assets/Art/Stage02/Models/`. 크기는 파일명 추정이 아니라 Unity가 임포트한 Renderer의 bounds를 모델 원점 기준으로 측정한 **X×Y×Z 미터**다. 피벗은 메시 bounds와 원점의 상대 위치를 기준으로 기술했다.

|파일명|실제 크기(m)|피벗 위치|
|---|---|---|
|AllKill_CCTV.fbx|0.140×0.205×0.350|후면 중앙 축, bounds 중심 (0,-0.032,0.175)|
|AllKill_CeilingLight_1.2x0.6.fbx|1.240×0.073×0.640|상단 중앙|
|AllKill_CeilingPanel_4x4.fbx|4.000×0.105×4.000|중앙, 하단 근처(Y min -0.005)|
|AllKill_Floor_4x4.fbx|4.000×0.200×4.000|상단 중앙|
|AllKill_InfoDesk_3x1x1.1.fbx|3.000×1.100×1.000|하단 중앙|
|AllKill_OfficeDesk_1.6x0.8.fbx|1.600×0.750×0.800|하단 중앙|
|AllKill_Partition_2x1.6.fbx|2.050×1.600×0.150|하단 중앙|
|AllKill_Pillar_0.8x3.fbx|0.800×3.000×0.800|하단 중앙|
|AllKill_Planter_0.8x1.2.fbx|0.800×1.178×0.922|하단 중앙 축, Z bounds 중심 -0.006|
|AllKill_SecurityConsole_1.4x0.7.fbx|1.400×1.450×0.720|하단 중앙 축, Z bounds 중심 0.010|
|AllKill_SecurityCrate_1.2x0.8x1.2.fbx|1.265×1.205×0.840|하단 중앙|
|AllKill_SecurityGate_1.3x0.9.fbx|1.300×2.200×0.900|하단 중앙|
|AllKill_Wall_4x3.fbx|4.000×3.000×0.215|하단 중앙|
|AllKill_Wall_Door_4x3.fbx|4.000×3.000×0.240|하단 중앙|
|AllKill_WallSign_1.2x0.4.fbx|1.200×0.400×0.055|후면 중앙|

전 모델 공통: 임포트 root 위치 (0,0,0), 회전 (270,0,0)° = X -90° 축 변환, scale (1,1,1), importer globalScale/fileScale 모두 1. 모든 Renderer 머티리얼 슬롯이 연결되어 있고 셰이더는 Universal Render Pipeline/Lit이다. 조사된 mainTexture는 모두 없음. 모델별 정확한 bounds min/center 및 머티리얼 이름 전체는 `Stage02FBXInventory.txt`에 기록했다. 임포터의 축/단위/머티리얼 설정은 수정하지 않았다.

## B. 적용 모델

`Assets/Art/Stage02/Models/AllKill_Floor_4x4.fbx` **한 종류만** 적용했다. 144 vertices, 연결 머티리얼은 `S02_floor`, `S02_trim` 두 개다. 파일 원본과 머티리얼을 수정하지 않았다.

4m 모듈을 60×40m로 한 번에 늘리는 대신 원래 크기 15열×10행, 총 150개 인스턴스로 배치했다. 전체 시각 bounds는 min(-30,-0.2,-20), max(30,0,20), 크기 (60,0.2,40)이다. 텍스처 스케일 변형을 가하지 않았다.

## C–D. 기존 바닥과 Transform

기존 경로는 `Stage02_Facility_60x40/{구역}/Collision_PrimitiveBlockout/Floor`다.

|구역|기존/적용 후 위치|기존/적용 후 회전|기존/적용 후 scale|
|---|---|---|---|
|A_Lobby|(-15,-0.5,-10)|(0,0,0)|(30,1,20)|
|B_Office|(-15,-0.5,10)|(0,0,0)|(30,1,20)|
|C_SecurityCorridor|(15,-0.5,10)|(0,0,0)|(30,1,20)|
|D_CentralHall|(15,-0.5,-10)|(0,0,0)|(30,1,20)|

네 Cube는 **MeshRenderer.enabled만 true→false**로 변경했다. Transform, MeshFilter, BoxCollider, ImpactAudioSurface는 그대로다.

새 그룹: `Stage02_Facility_60x40/FloorVisuals_FBX_4mTiles`. 그룹 위치/회전 0, scale 1. 각 `FloorTile_XX_ZZ` 위치는 (-28+4×열, 0, -18+4×행), 회전 (270,0,0), local/world scale (1,1,1)이다. 축 변환 회전은 FBX 기본값 그대로 유지했다. 기존 Cube의 비균등 scale 상속을 피하기 위해 시각 전용 형제 그룹을 사용했다.

## E. Collider·NavMesh 보존

기존 BoxCollider 4개: enabled=true, isTrigger=false, local center=(0,0,0), size=(1,1,1), 월드 크기 (30,1,20). 상단 Y=0이다. 새 FBX에는 Collider를 추가하지 않았다.

기존 NavMeshSurface/데이터/설정은 수정·재베이크하지 않았다. 기존 PhysicsColliders 기반 수집에 새 시각 모델은 영향을 주지 않는다. 적용 도구는 기존 씬 컴포넌트의 직렬화 내용을 전후 비교했다. 허용된 네 Floor Renderer와 루트의 새 자식 목록 외에 기존 컴포넌트 변경이 없음을 확인했다. 결과는 `Stage02FloorPreservationEvidence.txt`에 기록했다.

## F. Play Mode 검증

**자동 검사 30 PASS / 0 FAIL.** `Stage02FloorPlayEvidence.txt` 참조.

|요청 항목|결과|근거/방법|
|---|---|---|
|Stage02 로드|PASS|Stage01 클리어 후 기존 다음 버튼 onClick으로 Stage02 로드|
|바닥 정상 표시|PASS — 실제 화면 확인|Play Mode Game View 및 전체 조망 캡처에서 표시 확인|
|플레이어 낙하 없음|PASS|시작 후 대기 및 구역 이동 중 Y 확인|
|플레이어 이동|PASS|기존 CharacterController.Move로 A에서 B/C/D/E 경로 통과|
|적 10기 NavMesh|PASS|각 적 isOnNavMesh 및 실제 순찰 경로 선택|
|바닥 Collider|PASS|기존 4개 설정 비교 및 이동 지점 아래 ray hit|
|카메라|PASS|기존 카메라/플레이어 바인딩 및 실제 Game View 확인|
|기존 전투|PASS — 간단 검사|기존 Fire 경로·탄 발사·총구 이펙트·오디오 이벤트 확인|
|STAGE CLEAR|PASS|생존 적 있을 때 진입 차단, 전멸 시 목표 전환, 실제 트리거 진입 클리어|
|재시작|PASS|기존 다시 하기 onClick으로 HP100/탄약30/적10기/바닥150개 복원|
|Stage01→Stage02|PASS — 자동화|기존 다음 스테이지 버튼 이벤트로 실제 씬 전환|
|콘솔|최종 PASS|재검증 종료 시 Unity 오류 0 / 경고 0 / 컴파일 실패 없음|

실제 외형 확인 이미지:
- `Screenshots/Stage02_FBXFloor_Start.png`: 기존 게임 카메라, HUD 포함
- `Screenshots/Stage02_FBXFloor_Overview.png`: Play Mode 임시 조망 카메라. 카메라는 씬에 저장하지 않음

이번 작업에서 OS 마우스 버튼 클릭·키보드 연속 플레이는 재검증하지 않았다. 전환/재시작은 버튼 이벤트 호출이며, 이동·전투는 기존 API를 통한 자동 검사다. 전체 전투·애니메이션·사운드 청감 및 별도 실행 파일 빌드는 미검증이다.

## G. 기존 기능 영향 및 변경 파일

게임 콘텐츠 수정은 `Assets/Scenes/Stage02.unity`의 바닥 표시 부분뿐이다. Stage01, 플레이어/적 프리팹, StageManager, HUD, 전환 코드, HP/탄약 설정, 카메라, 오디오, 이펙트, NavMesh, 적/목표/시작 위치를 변경하지 않았다. 벽·기둥·책상·파티션·기타 구조물도 그대로다.

기존 미커밋 작업을 보존했다. FBX 조사 시 Unity Refresh로 새로 추가돼 있던 15종 FBX 및 폴더의 .meta가 자동 생성됐다. 다른 종류의 모델은 조사·임포트만 했으며 씬에 적용하지 않았다.

추가 파일: `AgentScripts/ApplyStage02Floor.cs`, `AgentScripts/VerifyStage02Floor.cs`, `Stage02FBXInventory.txt`, `Stage02FloorPreservationEvidence.txt`, `Stage02FloorPlayEvidence.txt`, `Stage02FloorConsoleEvidence.txt`, 본 보고서 및 위 이미지 2개. AgentScripts는 Assets 밖에 있어 게임 빌드에 포함되지 않는다.

## H. 남은 문제

- 원본 FBX의 타일/트림 경계가 게임 화면에서 가는 선으로 보인다. 머티리얼은 원본 색상 그대로이며, 기존 구역별 임시 바닥 색상은 표시되지 않는다. 텍스처링·경계 아트 보정은 수행하지 않았다.
- 단일 FBX 종류를 150개로 반복하므로 렌더링 비용은 기존 Cube 4개보다 늘어난다. 프레임 시간/배칭 최적화 측정은 이번 범위에서 미실시했다.
- 첫 캡처 도구 요청에서 Pipeline 서버의 HttpListenerResponse ObjectDisposedException 2건이 발생했다. 게임 코드 오류가 아닌 도구 통신 오류이며 원문을 `Stage02FloorConsoleEvidence.txt`에 보존했다. 이후 즉시 Play 진입 뒤 실행한 요청도 응답 형식 오류가 있어, Editor가 playing/ready 상태임을 확인한 다음 동일 검사를 재실행했다. 최종 30개 검사는 모두 통과했고 콘솔 오류·경고는 0건이었다. 이 때문에 작업 전체 기간 내내 오류가 0건이었다고 주장하지 않는다.
- 종료 상태: Stage02 씬 저장 완료, Play Mode 종료.
