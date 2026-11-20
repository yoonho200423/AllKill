# AllKill — TestTarget 제거 및 적 시야각 탐지·표시
검증일: 2026-11-20 (Asia/Seoul)
Unity 6000.4.1f1 / AI Navigation 2.0.11 / URP
현재 씬: Assets/Scenes/SampleScene.unity

## A. 수정 및 삭제한 파일과 오브젝트

본 씬에서 제거:
- Stage01_TestTargets/TestTarget 3개
- 비어 있는 Stage01_TestTargets 루트
플레이어 1개, 실제 EnemyAI 3개, EnemySpawn 마커 7개는 유지했다. 실제 적 Capsule은 삭제하지 않았다.

테스트 보존:
- Assets/Scenes/WeaponTestScene.unity 신규 생성: 기존 TestTarget 3개, 플레이어, 카메라, 지형을 보존한 별도 사격 테스트 씬.
- 테스트 씬에는 실제 적과 NavMeshSurface가 없다. 사격 시험에는 NavMesh가 필요하지 않다.
- TargetHealth.cs와 IDamageable.cs는 삭제하거나 변경하지 않았다.
- 파일 자체의 삭제는 없으며, 본 씬의 테스트 오브젝트만 제거했다.

신규:
- Assets/Scripts/EnemyVisionDisplay.cs
- Assets/Scripts/EnemyVisionPlayVerification.cs
- Assets/Editor/AllKillVisionSetup.cs
- Assets/Materials/EnemyVision.shader
- Assets/Materials/EnemyVision.mat
- Assets/Scenes/WeaponTestScene.unity
- 해당 Unity .meta 파일

수정:
- Assets/Scripts/EnemyStats.cs — fieldOfView 추가
- Assets/Scripts/EnemyAI.cs — 전방 각도 검사, 표시용 차폐 거리 계산, 발사 시 시야각 재검사
- Assets/Data/BasicEnemyStats.asset — 시야각 90도 직렬화
- Assets/Prefabs/BasicRangedEnemy.prefab — EnemyVisionDisplay와 재질 연결
- Assets/Editor/AllKillStage1Builder.cs — TestTarget 보존 루트 생성 경로 제거
- Assets/Editor/AllKillEnemySetup.cs — 새로 만들거나 기존에 있는 적 프리팹에 표시 연결
- Assets/Scripts/EnemyPlayVerification.cs — 전방 시야에 맞춘 초기 방향 및 본 씬 타깃 제거 정책 검증
- Assets/Scripts/WeaponPlayVerification.cs — 본 씬 0개 / 별도 사격 씬 3개 정책 검증
- Assets/Scenes/SampleScene.unity
- Assets/Data/Stage01_NavMesh.asset — Stage Builder 실제 재실행에 따른 재베이크
- Logs의 검증 결과 및 Screenshots의 Game View 이미지

PlayerWeapon.cs, PlayerMovement.cs, AllKillCameraRig.cs, PrototypeRifle.asset, PlayerStats.asset는 작업 전후 SHA256이 같다. 조준 계산을 변경하지 않았다.

## B. 적 탐지 구현 방식

0.1초마다 다음 순서로 검사한다.
1. 실제 PlayerHealth가 활성 상태이며 살아 있는지 확인.
2. 적과 플레이어 Transform의 거리 확인.
3. 수평면에 투영한 적 전방과 플레이어 방향의 내적을 시야각 절반의 cos 값과 비교.
4. 범위와 각도를 모두 통과한 경우 눈 높이에서 플레이어 AimPosition으로 Raycast.
5. 첫 유효 Collider의 부모 PlayerHealth가 실제 대상일 때만 발견.

총 90도이므로 좌우 각각 45도다. 후방/측면의 플레이어는 거리 안에 있어도 새로 발견하지 않는다.
자신과 자식 Collider를 제외하고 Trigger를 무시한다. 플레이어의 자식 Collider도 GetComponentInParent<PlayerHealth>로 인식한다.
탐지는 눈에서, 실제 공격은 기존 총구에서 별도로 판정한다. 사격 직전에 각도·거리·시야를 다시 확인하여 감지 주기 사이에도 시야각 밖으로 발사하지 않는다.
기존 3초 마지막 위치 추적 정책을 유지했다. 시야 상실 시 현재 발견 상태는 해제되지만 기억한 위치를 추적하며, 기억 시간이 끝나면 Idle로 복귀한다. 추적 중 적이 회전하여 플레이어가 다시 전방에 들어오면 재발견할 수 있다.

## C. 시야각 및 탐지 거리 수치

| 설정 | 값 | 위치 |
|---|---:|---|
| fieldOfView | 90도 | EnemyStats |
| detectionRange | 15m | EnemyStats |
| senseInterval | 0.1초 | EnemyStats |
| memoryDuration | 기존 3초 | EnemyStats |
| opacity | 0.25 | EnemyVisionDisplay |
| segments | 60 | EnemyVisionDisplay |
| groundOffset | 0.07m | EnemyVisionDisplay |

각도·거리·검사 간격을 EnemyStats에서 변경하면 탐지와 메시가 같은 설정을 사용한다.
Inspector에서 showVision과 opacity를 별도로 조절할 수 있다.
HP/이동/공격력/공격 주기는 기존 100/3m/s/10/1초로 유지했다.

## D. 시야각 표시 방식

- 실제 Game View에서 그리는 절차적 삼각형 부채꼴 Mesh.
- 적의 자식 Transform으로 생성되어 이동·회전에 따라 움직인다.
- 기본/현재 시야 없음: 반투명 노랑.
- 현재 거리+각도+Raycast로 플레이어 확인: 반투명 빨강.
- 기억만으로 Chase 중인 경우: 노랑. 빨강을 '현재 보임'으로 일관되게 사용.
- 사망 또는 표시 비활성화: 렌더러 숨김.
- URP 투명 Unlit 셰이더. ZWrite Off, 양면 렌더링, 지면 높이 오프셋 및 depth offset 적용.
- 그림자를 만들지 않으며 Collider/NavMeshObstacle이 없다. Ignore Raycast 레이어 사용.
- 메시 배열은 세그먼트 수가 변경될 때만 다시 할당하며, 위치·각도·능력치 변경 또는 감지 주기마다 차폐 형태를 갱신한다.

차폐 표현 정책:
전체 부채꼴을 벽 너머까지 그대로 칠하지 않는다. 각 방향의 눈 높이(1.4m) 및 기본 플레이어 조준 높이(1m) 수평 Raycast 중 가까운 장애물에서 부채꼴을 자른다. 플레이어 Collider는 표시를 자르는 장애물에서 제외한다.
표시는 보수적인 지면 투영 근사다. 최종 발견 판정은 플레이어 실제 AimPosition을 향한 Raycast이며, 높이차·좁은 기둥·모서리에서는 표시와 경계가 조금 다를 수 있다. 기본 각도 샘플 간격은 1.5도다. '색칠된 지면이면 무조건 발견'이라는 의미가 아니다.
현재 스테이지의 평평한 지면을 기준으로 하며 임의의 경사 지형에 메시를 밀착시키는 기능은 추가하지 않았다.

실제 Game View 스크린샷:
- Screenshots/AllKill_EnemyVision_Top_Detected.png — 빨간 부채꼴, 플레이어, 엄폐물 잘림
- Screenshots/AllKill_EnemyVision_Top_Idle.png — 노란 부채꼴
- Screenshots/AllKill_EnemyVision_Shoulder.png — 숄더뷰의 노란 부채꼴과 기존 원형 조준선

탑뷰 발견 상태와 숄더뷰 이미지를 직접 열어 메시 표시를 확인했다. 스크린샷은 실제 스테이지의 검증용 임시 적(실제 프리팹 복제)을 촬영했다. 영구 배치를 변경하지 않았다.

## E. PASS / FAIL / 미검증 결과

최종 실제 Unity Play Mode 자동 검증: **143 PASS / 0 FAIL**.

| 묶음 | PASS |
|---|---:|
| EnemyVisionPlayVerification | 27 |
| EnemyPlayVerification | 22 |
| WeaponPlayVerification — WeaponTestScene에서 실행 | 34 |
| IntegratedAimPlayVerification | 36 |
| TopVerticalAimPlayVerification | 8 |
| MovementPlayVerification | 16 |

요청 항목별:
1. 본 스테이지 TestTarget 제거 — PASS (0개)
2. Stage Builder 실제 재실행 후 재생성되지 않음 — PASS
3. 플레이어/실제 적 유지 — PASS (1/3개, 기존 참조 보존)
4. 정면 탐지 — PASS
5. 후방 미탐지 — PASS
6. 거리 밖 미탐지 — PASS
7. 벽 뒤 미탐지 — PASS
8. 회전에 따라 표시 회전 — PASS
9. 이동에 따라 표시 이동 — PASS
10. 발견 시 빨강 — PASS
11. 사망 시 표시 숨김 — PASS
12. 실제 Game View 표시 — PASS (탑뷰/숄더뷰 캡처를 직접 확인)
13. 적 추적/공격 유지 — PASS (실제 컨테이너 우회, 1초 공격, 피해, 사망 중단 포함)
14. 기존 플레이어 시스템 유지 — PASS (4/6.5/사격 4m/s, 점프 없음, Q/뷰 전환, 원형 조준선, 상하 조준, 탄퍼짐 0, 탄약/재장전/엄폐)
15. 컴파일 오류·경고 없음 — PASS (최종 컴파일 및 검증 Play 세션 오류 0/경고 0)

추가 확인:
- 44도 안쪽/45도 경계/46도 바깥쪽
- 자신의 자식 Collider 제외, 플레이어 자식 Collider 인식, Trigger 무시
- Inspector 각도/거리/표시 여부/투명도 실시간 변경
- 시야 상실 후 공격 차단, 3초 기억 만료
- 별도 사격 씬에 원래 타깃 3개와 플레이어 1개, 실제 적 0개
- 본 씬 NavMesh 194 triangles 유지
- 최종 SampleScene 저장 완료(dirty=false), Play Mode 종료, 임시 검증 컴포넌트 0개

아카이브 첫 복제 중 공유 NavMeshSurface 경고가 발생했다. 테스트 씬의 불필요한 NavMeshSurface를 제거했고, 설치 코드도 복사할 때 NavMeshData를 공유하지 않도록 수정했다. 이후 테스트 씬과 본 씬의 Play 실행에서 오류·경고는 없었다.

로그:
Logs/EnemyVisionVerification.txt
Logs/EnemyVerification.txt
Logs/WeaponVerification.txt
Logs/IntegratedAimVerification.txt
Logs/TopVerticalAimVerification.txt
Logs/MovementVerification.txt

미검증:
- 독립 실행/IL2CPP 빌드
- 장시간 또는 대규모 적 수에서의 성능
- 모든 경사·고저차·극도로 얇은 차폐물에서의 표시 정밀도
- 전체 해상도와 수동 조작 감각

## F. 기존 시스템 충돌 및 남은 리스크

- 플레이어 이동·회전·카메라·무기 조준 코드는 변경하지 않았다. 기존 탑뷰 탄착 문제를 이번에 수정했다고 주장하지 않는다.
- 부채꼴은 수평 경고 영역의 샘플링 표현이다. 높은 지형이나 매우 좁은 차폐물의 정확한 판정은 실제 대상 Raycast가 우선한다.
- 표시는 감지 주기마다 장애물을 갱신하므로 움직이는 차폐물과 표시 사이에 최대 약 0.1초 차이가 있을 수 있다.
- 이전에 발견된 플레이어는 3초 기억 추적 정책에 따라 적이 회전한 뒤 다시 시야에 들어올 수 있다. 단순 후방 진입만으로 처음 발견되는 것은 차단했다.
- 별도 WeaponTestScene은 원래 지형의 복사본이다. 본 스테이지를 나중에 바꾸어도 테스트 씬 지형은 자동 동기화하지 않는다.
- 기존 EnemyAIImplementation.md의 TestTarget 유지 기록은 이전 단계의 이력이다. 현재 스테이지 구성은 본 보고서를 따른다.
- 새로운 적 종류, 보스, 웨이브, 무기 기능은 추가하지 않았다.

재실행:
- 시야 설정/테스트 분리 설치: SampleScene에서 AllKill/Apply Vision And Archive Test Targets.
- 기존 테스트 씬은 설치 도구가 덮어쓰지 않는다.
- 검증 컴포넌트는 새 Play 세션의 임시 GameObject에 하나씩 붙이고, Game View에 포커스를 둔다.
- 일반 사격 테스트는 WeaponTestScene에서 WeaponPlayVerification으로 실행 가능하다.