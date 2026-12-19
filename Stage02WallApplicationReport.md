# Stage02 수정 일반 벽 적용 보고서

2026-12-13 / Unity 6000.4.1f1

## 모델 확인

적용 파일: `Assets/Art/Stage02/Models/AllKill_Wall_4x4x1.fbx`.

기존 `AllKill_Wall_4x3.fbx`를 덮어쓴 것이 아니라 새 이름의 파일이 추가돼 있었다. Unity AssetDatabase Refresh 및 ForceUpdate 임포트 후 실제 Renderer bounds를 다시 측정했다.

- 크기 X/Y/Z = **4.0000 / 4.0000 / 1.0000m**.
- bounds 중심 (0,2,0), min(-2,0,-0.5). 피벗은 하단 중앙, 바닥 Y=0.
- 임포트 root 회전 (270,0,0)°: Blender 축 변환 유지. 기본 scale (1,1,1).
- 연결 머티리얼 `S02_trim`, `S02_wall`, Universal Render Pipeline/Lit. mainTexture 연결 없음.
- 모델에 Collider 없음. 임포터 스케일·원본 메시·머티리얼을 변경하지 않았다.
- 기존 4×3×0.215m 파일 및 출입구 벽 FBX는 사용하지 않았다.

## 적용한 일반 벽 5개

루트: `Stage02_Facility_60x40`. 기존 오브젝트 이름과 Transform은 유지했다.

|경로|적용 전후 위치|적용 전후 회전|적용 전후 기존 scale|4m 모듈 수|
|---|---|---|---|---|
|Boundary_Collision/West|(-30,2,0)|(0,0,0)|(1,4,40)|10|
|Boundary_Collision/East|(30,2,0)|(0,0,0)|(1,4,40)|10|
|Boundary_Collision/North|(0,2,20)|(0,0,0)|(60,4,1)|15|
|Boundary_Collision/South|(0,2,-20)|(0,0,0)|(60,4,1)|15|
|C_SecurityCorridor/Collision_PrimitiveBlockout/CorridorWall|(12,2,6)|(0,0,0)|(16,4,1)|4|

합계 **기존 벽 5개 / FBX 인스턴스 54개**. 각 기존 벽의 Cube MeshRenderer만 비활성화하고 `Visual/WallModule_XX` 자식으로 FBX를 추가했다.

Visual localPosition=(0,-0.5,0), localRotation=identity, localScale은 기존 부모 scale의 역수다. 부모의 비균일 Cube scale을 상쇄하므로 Visual 및 각 FBX의 월드 scale은 1이다. 벽 길이를 늘리기 위한 FBX 비균일 확대는 없다.

X 방향 벽 모듈은 임포트 회전 그대로, Z 방향 West/East는 월드 Y 회전 90°를 더해 배치했다. 각 모듈 중심은 긴 축을 따라 `-길이/2 + 2 + 4×인덱스`, 하단 Y=0이다. 원본 피벗을 그대로 이용했다.

## Collider·NavMesh·바닥 보호

- 기존 BoxCollider: center=(0,0,0), size=(1,1,1), enabled=true, isTrigger=false 유지.
- 각 벽의 시각 모델 전체 bounds와 기존 Collider 중심/크기가 0.001m 허용 오차 안에서 일치한다. 하단 Y=0, 상단 Y=4.
- 새 Visual 아래 Collider는 0개다.
- `Assets/Data/Stage02_NavMesh.asset` 바이트 전후 동일. 재베이크 없음.
- NavMeshSurface 설정과 기존 충돌체를 변경하지 않았다.
- 적용 전 모든 기존 씬 컴포넌트를 직렬화 비교했다. 변경 허용 대상인 벽 5개의 Renderer와 새 자식 목록 외의 컴포넌트는 모두 동일하다.
- 기존 바닥 150개 FBX의 Transform·개수·머티리얼, 기존 Floor Collider/Renderer 상태 모두 보존했다.
- 출입구 인접 벽 AB_West/East, CentralDivider_South/North, CD_West/East 6개는 변경하지 않았다. EntryScreen, 기둥, 데스크, 파티션, 기타 구조물도 그대로다.

상세 보존 증거: `Stage02WallPreservationEvidence.txt`.

## 시각적 정렬 확인

실제 Play Mode Game View를 캡처해 다음을 확인했다.

- 숄더뷰에서 새 벽 면과 트림 표시, 모듈 세로 경계, 바닥 접합 확인. 확인한 위치에서 벽이 뜨거나 열린 틈이 보이지 않았다.
- 탑뷰에서 복도 벽과 외벽, 모서리 연결, 열린 측면 통로 확인.
- 시각 벽은 기존 Collider 외곽을 넘지 않는다. 외벽 모서리의 기존 Cube 간 겹침 범위는 그대로이며 추가로 통로를 좁히지 않았다.
- 모듈 경계 및 트림 선은 원본 디자인으로 남아 있다.
- 숄더뷰 카메라가 복도 벽 가까이에서 기존 약 3.081m boom을 약 0.700m로 줄였고, 카메라 위치는 벽 bounds 바깥이었다.
- 탑뷰의 특정 위치에서는 기존 높이 4m 벽이 플레이어를 가린다. 캡처 `Stage02_Wall_Top.png`에서는 특히 변경하지 않은 CD 분리벽의 가림이 보인다. 기존 벽 범위/카메라 설계를 보존했으며, 이를 새 가림 방지 기능으로 해결하거나 탑뷰 전역 가림 없음으로 PASS 처리하지 않았다.

이미지:
- `Screenshots/Stage02_Wall_Shoulder.png`
- `Screenshots/Stage02_Wall_ShoulderCollision.png`
- `Screenshots/Stage02_Wall_Top.png`
- `Screenshots/Stage02_Wall_TopPassage.png`

## Play Mode 결과

**최종 자동 검사 90 PASS / 0 FAIL**, 별도로 위 Game View 이미지의 외형을 직접 확인했다.

|항목|결과|검증 방식|
|---|---|---|
|FBX 임포트·4×4×1m|PASS|임포트 후 실측|
|5개 벽 적용·스케일·정렬|PASS|54개 모듈, 각 벽의 시각/물리 bounds 비교|
|기존 Collider·NavMesh·바닥|PASS|적용 전후 컴포넌트 및 NavMesh 파일 비교|
|벽 통과 불가|PASS|서쪽 벽에 CharacterController 이동 시도|
|출입구·구역 이동|PASS|A에서 B/C/D/E까지 기존 NavMesh 경로를 따라 실제 CharacterController.Move 실행|
|벽 사격 차단|PASS|기존 소총 Fire 경로가 CorridorWall에 충돌, 뒤쪽 적 HP 불변|
|벽 뒤 적 시야/공격|PASS|벽 사이에 둔 플레이어/적 배치에서 HasLineOfSight=false, 사격 0회|
|적 10기 순찰·공격·피격·사망|PASS|각 NavMeshAgent 및 순찰 경로, 실제 AI 사격, 피해/사망 상태|
|추적|PASS|떨어진 플레이어에게 실제 이동 후 사격|
|숄더뷰 충돌|PASS|기존 충돌 해법 및 실제 카메라 위치/boom 검사, 화면 확인|
|탑뷰 표시/조준/발사|PASS — 제한적|실제 화면, InputSystem 커서 위치 주입 및 ResolveAimPoint/Fire 경로 검사|
|클리어·GAME OVER·재시작|PASS|생존 적 진입 차단, 전멸 목표, 실제 탈출 트리거, 동일 프레임 사망 우선, 적10기 복원|
|Stage01→Stage02|PASS|Stage01 클리어 후 기존 다음 버튼 onClick으로 Stage02 실제 로드|
|Stage01 영향 항목|PASS|7기/HUD/조기 탈출 차단/목표/클리어/재시작|
|Unity 콘솔|PASS|최종 오류 0, 경고 0, 컴파일 실패 없음|
|모든 카메라 각도·장시간 수동 플레이|미검증|대표 위치 검사만 수행|
|실제 OS 마우스 클릭·키보드 전투|미검증|이번 작업은 기존 API/버튼 이벤트 기반 자동 검증|
|독립 실행 파일 빌드·성능 최적화|미검증|범위 제외|

증거 파일: `Stage02WallPlayEvidence.txt` 63개, `Stage02WallCombatEvidence.txt` 15개, `Stage02WallFocusedEvidence.txt` 12개.

벽 사격 전용 첫 시도는 앞쪽 SidePassageCover에 먼저 맞았다. 벽 자체 검증을 위해 다른 엄폐물이 없는 동일 복도 내 위치(X=16)로 시험 배치를 이동한 뒤 CorridorWall 충돌 및 뒤 적 피해 차단을 확인했다. 실제 씬의 엄폐물/적 배치를 수정한 것은 아니다.

## 변경 범위와 종료 상태

이번 콘텐츠 변경은 `Assets/Scenes/Stage02.unity`의 일반 벽 시각 구성뿐이다. 사용자가 추가한 `AllKill_Wall_4x4x1.fbx`를 임포트했고 Unity의 해당 `.meta`가 생성됐다. 신규 문서/증거는 본 보고서, 텍스트 증거 4개 및 이미지 4개다. 기존 미커밋 작업은 보존했다.

Stage01 씬, StageManager/HUD/전환 코드, 적 배치 2/3/3/2, 플레이어/적 프리팹, 카메라 설정, 전투/오디오/이펙트/출력 제한기는 수정하지 않았다. 기존 C-1/피격음 가청성 및 바닥 경계선 문제는 수정하지 않았다.

이번 적용·검증 스크립트는 Temp에서 메모리 컴파일로 실행했고 완료 후 모두 제거했다. 테스트용 위치·무적·카메라 상태는 Play Mode에서만 변경했으며 저장하지 않았다. 종료 후 씬 상태를 임시 사본과 비교해 디스크의 저장된 Stage02와 동일함을 확인했다. 임시 비교 사본도 제거했다. Stage02 저장 완료, Play Mode 종료, dirty=false.

남은 사항은 기존 탑뷰 가림과 원본 모듈 경계 표현, 렌더링 비용 측정이다. 출입구 벽·기둥·데스크 등 다음 종류의 교체는 진행하지 않았다.
