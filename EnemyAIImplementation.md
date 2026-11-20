# AllKill — 1스테이지 기본 적 AI 구현 결과

검증일: 2026-11-20 (Asia/Seoul)
프로젝트: C:\Users\82109\AllKill
Unity 6000.4.1f1 / AI Navigation 2.0.11

## A. 생성 및 수정 파일

신규 코드:
- Assets/Scripts/EnemyStats.cs — 적 전용 ScriptableObject
- Assets/Scripts/EnemyHealth.cs — IDamageable, 피격/사망 이벤트, 회색 사망 표현
- Assets/Scripts/EnemyAI.cs — 상태 머신, 탐지, 이동, 독립 원거리 공격
- Assets/Scripts/PlayerHealth.cs — 최소 플레이어 HP/사망/HUD
- Assets/Scripts/EnemyPlayVerification.cs — Editor 전용 Play Mode 자동 검증
- Assets/Editor/AllKillEnemySetup.cs — 프리팹/씬 설치, NavMesh 베이크, 중복 방지

신규 에셋:
- Assets/Data/BasicEnemyStats.asset
- Assets/Data/Stage01_NavMesh.asset
- Assets/Prefabs/BasicRangedEnemy.prefab
- Assets/Materials/BasicEnemy.mat
- Assets/Materials/EnemyTracer.mat
- 위 파일들의 Unity .meta

수정:
- Assets/Editor/AllKillStage1Builder.cs — 적 보존, 재생성 후 NavMesh 갱신, 자동 검증용 Build(bool) 추가
- Assets/Prefabs/Player.prefab — PlayerHealth 추가
- Assets/Scenes/SampleScene.unity — Stage NavMeshSurface, 별도 적 루트와 적 3개 연결

이번 실행에서 갱신한 검증 로그:
- Logs/EnemyVerification.txt
- Logs/IntegratedAimVerification.txt
- Logs/WeaponVerification.txt
- Logs/TopVerticalAimVerification.txt
- Logs/MovementVerification.txt
기존 통합 검증 스크립트가 Screenshots/AllKill_Crosshair_TopView.png 및 ShoulderView.png도 다시 출력했다.

PlayerWeapon, PlayerMovement, AllKillCameraRig, PrototypeRifle.asset, PlayerStats.asset는 작업 전후 SHA256이 동일하다. 기존 조준 계산과 수치는 변경하지 않았다.
기존 적 AI/프리팹과 플레이어 체력은 없었고, Navigation 패키지만 설치되어 있었다. 기존 TestTarget/TargetHealth/IDamageable을 확인했으며 IDamageable을 재사용했다.

## B. 실제 구현된 적 AI 기능

- Idle: 생성 직후 대기. 거리 범위 진입과 실제 시야 확보를 별도로 검사.
- Chase: 실제 PlayerHealth의 Transform을 대상으로 NavMeshAgent 이동. 목적지는 0.2초마다 갱신.
- 시야 상실: 마지막 확인 위치만 기억하며, 기본 3초 후 탐지 대상을 해제하고 대기로 전환.
- Attack: 사거리와 시야가 확보되면 경로를 비우고 Agent를 정지. 평면 방향 오차 5도 안에서 발사.
- 공격 간격: 최초 Attack 진입 후 1초부터 공격. 프레임 지연 시 한 프레임에 몰아서 공격하지 않는다.
- 공격 판정: 적 자체/자식 Collider 제외, 실제 가장 가까운 Collider를 Raycast 판정. 가림막에 피해를 관통시키지 않는다. 총구 내부/몸통-총구 사이 가림막도 차단.
- 시각 효과: 붉은 LineRenderer 탄도 0.06초, Debug.DrawRay.
- 탐지 및 공격은 NonAlloc 버퍼 사용. Raycast 버퍼가 가득 찬 경우만 전체 결과로 재검사하여 가까운 벽 누락을 막는다.
- Dead: HP 0에서 한 번만 사망. 이동/공격/탐지 중단, NavMeshAgent 비활성화, Capsule 회색 처리.
- damaged/died/attackPerformed/stateChanged 이벤트로 후속 애니메이션·정리 시스템 연결 가능.
- 플레이어: 기본 HP 100. 사망하면 기존 이동/무기 컴포넌트를 비활성화하고 적이 대상을 해제한다. PlayerWeapon 내부 계산은 수정하지 않았다.
- 자식 Body Collider에도 IDamageable 부모 검색을 통해 기존 PlayerWeapon 피해가 적용된다.

## C. EnemyStats 수치 및 적용 상태

| 항목 | 값 |
|---|---:|
| HP | 100 |
| 이동 속도 | 3m/s |
| 탐지 범위 | 15m |
| 공격 범위 | 8m |
| 공격력 | 10 |
| 공격 간격 | 1초 |

BasicEnemyStats.asset을 프리팹과 배치된 적이 공유한다. 적별 현재 HP/상태/타이머는 별도 인스턴스 상태다.
추가 Inspector 설정: 감지 주기 0.1초, 경로 갱신 0.2초, 시야 기억 3초, 회전 360도/초, 발사 허용각 5도, NavMesh 샘플 반경 2m, 장애물 LayerMask.
독립 EnemyStats만 사용하며 기존 WeaponStats/PrototypeRifle은 변경하지 않았다.

## D. NavMesh 및 스테이지 연결 상태

- SampleScene의 Stage01_Prototype에 NavMeshSurface 추가.
- CollectObjects.Children + PhysicsColliders로 실제 스테이지 바닥·벽·엄폐물·컨테이너를 수집.
- voxel size 0.1m, 베이크된 NavMesh 194 triangles.
- Assets/Data/Stage01_NavMesh.asset으로 저장되어 Play 시작 시 매번 베이크하지 않는다.
- 별도 Stage01_Enemies 루트:
  - Enemy_A1: (-13, 0.05, -12)
  - Enemy_A2: (14, 0.05, -10)
  - Enemy_B3: (2, 0.05, 17)
- EnemySpawn 마커 및 빨간 시각 표시는 유지. 적은 마커 자식이 아니다.
- Stage01_TestTargets의 TestTarget 3개도 그대로 유지.
- NavMeshAgent는 비활성 상태로 생성한 뒤 유효 NavMesh 위치를 샘플링하여 활성화. NavMesh 밖이면 1초마다 재시도하며 오류 없이 대기.
- 경로 목적지를 샘플링할 수 없거나 경로가 무효하면 이동을 중단하고 갱신 주기에 재시도.
- Stage Builder를 실제 재실행했으며 기존 적 3개·TestTarget 3개 참조가 보존됐다.
- Setup을 연속 두 번 실행해도 적은 3개로 유지됐다.

재구성 메뉴: AllKill/Setup Stage 1 Basic Enemies
기존 지형 재생성 메뉴: AllKill/Build Stage 1 Prototype
지형을 수동 수정한 뒤에는 Setup으로 NavMesh를 다시 베이크한다.

## E. PASS / FAIL / 미검증 결과

실제 Unity Editor Play Mode에서 런타임 검증 컴포넌트를 임시 생성해 수행했다.
가상 Keyboard/Mouse 입력은 기존 입력·조준·이동 코드를 통과하며 포커스 제한을 우회하지 않았다.
최종 실행 결과: **116 PASS / 0 FAIL**.

| 검증 묶음 | PASS | FAIL |
|---|---:|---:|
| EnemyPlayVerification | 22 | 0 |
| IntegratedAimPlayVerification | 36 | 0 |
| WeaponPlayVerification | 34 | 0 |
| TopVerticalAimPlayVerification | 8 | 0 |
| MovementPlayVerification | 16 | 0 |

필수 항목 대응:
1. Idle 생성 — PASS
2. 탐지 후 추적 — PASS (범위 진입만으로 벽 뒤 플레이어를 획득하지 않음)
3. 실제 장애물 우회 — PASS (Container_W1, 6개 경유점, 약 17m 이동, Collider 내부를 통과하지 않고 공격 상태 도달)
4. 사거리 내 정지 — PASS (Attack + agent.isStopped)
5. 플레이어 방향 회전 — PASS
6. 1초 공격 간격 — PASS (연속 간격 약 1.001초, 3발 HP 100→70)
7. 벽 뒤 피해 차단 — PASS
8. 실제 PlayerWeapon 사격/자식 Collider 피격 HP 100→90 — PASS
9. HP 0 사망 — PASS
10. 사망 후 이동/공격 중단, 추가 피해·사망 이벤트 중복 방지 — PASS
11. 복수 적 독립 상태 — PASS
12. 기존 이동/카메라/사격 — PASS (4/6.5/사격 4m/s, 점프 없음, Q/뷰 전환, 기존 조준선, 상하 조준, 탄퍼짐 0, 재장전, 엄폐)
13. 컴파일 오류·경고 — PASS (최종 재컴파일 및 이후 Play 세션 오류 0/경고 0)

추가 PASS:
- 마지막 확인 위치 유지와 기억 만료
- NavMesh 밖 생성 안전 대기
- 스테이지 밖 목표로 경계 관통하지 않음
- 플레이어 비활성화/사망 시 대상 해제
- 사망 모델 회색 MaterialPropertyBlock
- Stage Builder 보존 및 반복 Setup 중복 방지

개발 중 발견/수정:
- ResetPath 이후 isStopped가 풀리는 상황: 경로 초기화 후 정지 플래그를 설정하도록 수정.
- 검증 스크립트의 FindObjectsSortMode 사용 중단 경고 제거.
- 재베이크 NavMesh 에셋 이름 경고 제거.
- 사거리 이탈 테스트가 추적 후 이동한 적의 위치를 반영하도록 수정.
최종 결과는 수정 후 실행한 로그이며 이전 실패를 PASS로 계산하지 않았다.

미검증:
- 독립 실행 빌드, IL2CPP 빌드.
- 장시간 플레이, 대규모 군중 성능, 모든 해상도/플레이어 경로.
- 서로 완전히 분리된 NavMesh 섬의 부분 경로를 별도로 만드는 시험.
- 수동 마우스 조작 감각과 탑뷰 전체 화면 위치별 정밀 탄착 검수.

검증 재실행:
1. SampleScene을 열고 새로운 Play 세션 시작, Game View에 포커스.
2. 임시 GameObject에 EnemyPlayVerification 또는 원하는 기존 검증 컴포넌트를 추가.
3. Logs의 해당 결과를 확인하고 Play 종료.
각 묶음은 새로운 Play 세션에서 실행한다. 적 검증은 플레이어를 이동시키고 마지막에 사망시키므로 일반 플레이 도중 붙이지 않는다.
최종 Play Mode는 종료했고, 저장된 씬은 dirty=false, 임시 검증 컴포넌트 0개다.

## F. 기존 시스템과 충돌 가능성 및 남은 리스크

- 플레이어 사망 시 이동/사격은 의도적으로 중단된다. 부활/재시작/게임오버 화면은 범위 밖이며 새 Play 세션에서 초기화된다.
- 기본 단일 플레이어용이다. 멀티플레이어 타깃 선택 정책은 추가하지 않았다.
- NavMesh는 현재 정적 지형 기준이다. 런타임에 이동·생성되는 장애물은 향후 NavMeshObstacle carving 또는 재베이크 연결이 필요하다.
- 적 시체는 회색으로 남고 Collider도 유지한다. 자동 정리/풀링/재생성은 died 이벤트에 후속 시스템을 연결한다.
- 시야를 3초 잃으면 추적을 종료한다. 긴 우회로 추적을 원하면 memoryDuration을 조정한다.
- 테스트는 코드 기반 자동 조작을 실제 Play Mode에서 실행한 결과다. 수동 플레이 전체를 대신하지 않는다.
- 기존 탑뷰 실제 탄착 관련 문제를 이번 작업에서 수정했다고 주장하지 않는다. 조준 계산 파일은 바이트 단위로 유지했고 기존 회귀 테스트만 다시 통과했다.
- 보스, 특수 적, 웨이브, 예비 탄약, 실제 무기 모델/애니메이션은 추가하지 않았다.