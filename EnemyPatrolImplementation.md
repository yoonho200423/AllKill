# AllKill — 50도 시야 및 좁은 구역 순찰
검증일: 2026-11-20 (Asia/Seoul)
Unity 6000.4.1f1 / AI Navigation 2.0.11
현재 씬: Assets/Scenes/SampleScene.unity

## 수정한 파일

- Assets/Scripts/EnemyAI.cs: 기존 상태 머신에 Patrol/Return 확장, 순찰 중심·목적지·대기·복귀·제한 재탐색 구현.
- Assets/Scripts/EnemyStats.cs: 기본 시야각 50도, 순찰 설정 추가.
- Assets/Data/BasicEnemyStats.asset: 공유 프리팹 및 배치 적에 실제 수치 적용.
- Assets/Scripts/EnemyPlayVerification.cs: 새 기본 상태와 복귀 정책에 맞춤. 전투 검증용 런타임 복제 Stats에서 순찰 이동을 정지하여 전투 조건을 분리.
- Assets/Scripts/EnemyVisionPlayVerification.cs: 25도 경계와 50도 메시로 검증 갱신. 각도 시험에서는 런타임 복제 Stats로 이동을 고정.
- Assets/Scripts/EnemyPatrolPlayVerification.cs 및 .meta 신규: 실제 배치 적 3개의 순찰 및 엣지 케이스 검증.
- EnemyPatrolImplementation.md 신규.
- Logs/EnemyPatrolVerification.txt 및 기존 검증 로그 갱신.
- Screenshots/AllKill_EnemyVision_Top_Detected.png, Top_Idle.png, Shoulder.png 갱신. 기존 통합 검증의 조준선 스크린샷도 재출력.

기존 EnemyVisionDisplay/셰이더/재질, 적 프리팹, Stage Builder, 씬 구조, NavMesh를 재사용했다.
플레이어 및 무기 코드/수치는 변경하지 않았다. PlayerWeapon.cs, PlayerMovement.cs, AllKillCameraRig.cs, PrototypeRifle.asset, PlayerStats.asset의 작업 전후 SHA256이 동일하다.

## 적용 수치

| 항목 | 값 |
|---|---:|
| 총 시야각 | 50도 |
| 좌/우 반각 | 각각 25도 |
| 탐지 거리 | 15m 유지 |
| 탐지 간격 | 기존 0.1초 |
| 순찰 반경 | 5m |
| 순찰 이동 속도 | 1.5m/s |
| 순찰 지점 도착 후 대기 | 1초 |
| 재탐색 간격 | 1초 |
| 1회 후보 탐색 최대 횟수 | 8회 (설정 범위 1~16) |
| 이동 정체 감지 시간 | 3초 |
| 추적 이동 속도 | 기존 3m/s |
| 시야 상실 기억 | 기존 3초 |

EnemyStats Inspector에서 변경 가능하다.
HP 100, 공격 범위 8m, 공격력 10, 공격 간격 1초는 유지했다.

## 순찰 위치 선택 및 NavMesh 경로 검증

1. Awake에서 최초 생성 위치를 PatrolCenter로 한 번 저장한다. 추적·복귀·컴포넌트 재활성화로 중심을 옮기지 않는다.
2. 적마다 별도 난수 생성기를 사용해 중심 주변 원 내부의 후보를 선택한다.
3. NavMesh.SamplePosition으로 해당 Agent 타입/AreaMask에서 이동 가능한 점을 찾는다.
4. 샘플 결과가 구역 밖이거나 현재 위치에 너무 가까우면 거부한다.
5. NavMeshAgent.CalculatePath 결과가 PathComplete인지 검사한다. 부분 경로는 거부한다.
6. GetCornersNonAlloc으로 경유점을 읽고, 모든 경유점이 안전 반경 안에 있는지 확인한다. 목적지만 반경 안이고 중간 우회로가 밖으로 나가는 경로도 거부한다.
7. Agent 반경과 여유를 고려해 기본 목적지/경로 반경은 5 - 0.4 - 0.1 = 4.5m로 잡는다. 구역의 최대 반경 자체는 5m다.
8. 채택한 경로를 SetPath로 적용한다. 도착 후 경로와 이동을 정지하고 정확히 1초 이상 지난 다음 다음 후보를 선택한다.
9. 8회 안에 후보를 찾지 못하면 대기하고 1초 후 재시도한다. 무한 while 탐색을 사용하지 않는다.
10. 무효 경로/정체는 중단 후 재시도한다. 순찰 중 구역 밖으로 밀리거나 이동되면 Return으로 복귀한다.

경유점 버퍼는 64개다. 버퍼가 가득 차는 복잡한 경로는 안전하게 거부한다.
복귀 경로는 구역 밖에서 중심으로 오는 경로이므로 순찰 경로의 반경 제한을 적용하지 않으며, 완전한 경로인지 검사한다. 복귀가 불가능하면 강제 이동하지 않고 제한된 주기로 재시도한다.
NavMesh 밖 생성은 기존 샘플링/1초 재시도 정책을 유지한다.

## 상태 전환

- Patrol: 구역 안 이동과 도착 후 대기. 생성 시 기본 상태.
- Patrol/Return → Chase 또는 Attack: 기존 거리+전방 시야각+장애물 Raycast로 발견하면 순찰/복귀 경로를 즉시 취소.
- Chase ↔ Attack: 기존 사거리·시야·회전·공격 주기 유지.
- 시야 상실: 기존 3초 동안 마지막 확인 위치를 추적.
- 기억 만료/대상 무효 → Return: 생성 중심의 유효한 NavMesh 지점으로 복귀.
- Return → Patrol: 중심 근처 도착 후 새 순찰 지점을 선택.
- 모든 생존 상태 → Dead: 이동/공격/순찰/시야 표시 종료.

대기에는 별도 Idle 상태를 추가하지 않고 Patrol 안의 대기 타이머를 사용한다.
공격·추적·사망 로직을 다른 AI 시스템으로 복제하지 않았다.

## 시야 표시

기존 절차적 메시가 EnemyStats.fieldOfView/detectionRange를 읽으므로 같은 50도/15m가 자동 적용된다.
노란 반투명 표시, 현재 발견 시 빨강, 사망 시 숨김을 유지한다.
실제 이동 및 회전 방향을 따라 갱신한다. Collider/NavMeshObstacle은 없으며 기존 지면 높이 오프셋과 투명 셰이더를 유지한다.
최신 탑뷰 Game View 스크린샷을 직접 열어 50도 표시를 확인했다:
Screenshots/AllKill_EnemyVision_Top_Detected.png

시야 표시는 기존의 장애물 샘플링 기반 지면 투영이다. 최종 발견 여부는 실제 플레이어를 향한 Raycast가 결정한다.

## PASS / FAIL / 미검증

실제 Unity Editor Play Mode에서 새 세션별로 실행했다.
최종 자동 검증: **169 PASS / 0 FAIL**.

| 검증 | PASS |
|---|---:|
| EnemyPatrolPlayVerification | 26 |
| EnemyPlayVerification | 22 |
| EnemyVisionPlayVerification | 27 |
| IntegratedAimPlayVerification | 36 |
| WeaponPlayVerification | 34 |
| TopVerticalAimPlayVerification | 8 |
| MovementPlayVerification | 16 |

요청 항목:
1. 총 시야각 50도 — PASS
2. 좌우 -25/+25도 경계 포함, -25.2/+25.2도 바깥 제외 — PASS
3. 15m 거리 (14.9m 안/15.1m 밖) — PASS
4. 정면 탐지 — PASS
5. 후방 미탐지 — PASS
6. 벽 뒤 미탐지 — PASS
7. 실제 배치 적 3개가 반경 5m 이내 순찰 — PASS
8. 도착 후 1초 대기 — PASS (17회 측정)
9. 이동 중 발견 시 Chase 전환 — PASS
10. 기억 만료 후 Return 및 원래 중심 복귀 후 재순찰 — PASS
11. 실제 회전 방향과 메시 일치 — PASS
12. 복수 적 독립 순찰 — PASS (동일 위치에서 생성한 두 적도 별도 목적지 선택)
13. 사망 시 순찰/이동/시야 종료 — PASS
14. 기존 플레이어·무기·카메라 — PASS
15. 최종 컴파일 상태 및 실행 오류 0/경고 0 — PASS

측정 예:
- 실제 배치 적 3개를 18초 관찰: 최대 중심 거리 4.248m, 최대 속도 1.500m/s.
- 겹쳐 생성한 두 적: 최대 중심 거리 3.96m, 최종 서로 간 거리 1.03m.
- 작은 고립 NavMesh와 다른 분리된 섬: 완전한 경로가 없는 후보를 거부, 최대 8회 시도 후 대기, 채택 경로 0개.
- NavMesh 밖 생성 안전 대기.
- 구역 밖으로 외부 이동된 적의 Return 전환.
- 한 적 사망 후 다른 적은 순찰 지속.
- PlayerWeapon 실제 명중으로 HP 100→90, 엄폐 차단, 1초 공격, 사망 중단 회귀 통과.
- 걷기 4m/s, 달리기 6.5m/s, 사격 이동 4m/s, 점프 없음, Q/뷰 전환, 상하 조준, 탄퍼짐 0, 탄약/재장전 회귀 통과.

초기 Play 실행에서 NavMeshPath를 필드 초기화 단계에서 생성한 오류를 발견했다. Awake로 생성을 옮긴 후 새 Play 세션으로 모든 검증을 다시 실행했다. 초기 실패는 위 PASS 합계에 포함하지 않았다. 이전 오류 이력과 최종 오류 없는 세션을 구분했다.

미검증:
- 독립 실행/IL2CPP 빌드.
- 장시간/대규모 군중 성능과 모든 동적 장애물 조합.
- 모든 복잡한 지형에서의 시야 지면 투영 정밀도.

최종 상태:
SampleScene, dirty=false, 플레이어 1개, 실제 적 3개, TestTarget 0개, NavMesh 194 triangles.
Play Mode 종료, 씬에 임시 검증 컴포넌트 0개.

## 기존 기능과 충돌 여부

플레이어 코드/카메라/무기 조준 계산/WeaponStats 수치를 변경하지 않았다.
새로운 적 종류, 보스, 웨이브, 무기 기능을 추가하지 않았다.
기존 전투와 시야 표시를 그대로 재사용했으며, 기본 비전투 상태만 순찰로 확장했다.

## 남은 문제 및 리스크

- 구역이나 복귀로가 완전히 막히면 안전 대기하며 재시도한다. 도달 불가능한 장소로 강제 이동하거나 순간이동시키지 않는다.
- 좁은 구역에 매우 많은 적을 배치하면 회피 때문에 정체와 경로 재선택이 늘 수 있다. 두 적의 같은 위치 생성은 검증했지만 대규모 밀집 상황은 미검증이다.
- 현재 목적지의 NavMesh/구역 검증은 정적 스테이지 기준이다. 런타임 장애물은 기존 NavMeshObstacle carving/베이크 정책이 필요하다.
- 이전 EnemyAIImplementation/EnemyVisionImplementation 문서의 Idle·90도 기록은 이전 단계 이력이며 현재 설정은 본 보고서를 따른다.
- 이전에 발견된 플레이어는 3초 기억 추적 중 적이 돌아보면서 다시 시야에 들어올 수 있다. 후방 접근만으로 새로 발견되는 것은 차단한다.

재검증: SampleScene의 새 Play 세션에서 Game View에 포커스를 두고, 임시 GameObject에 EnemyPatrolPlayVerification을 추가한다. 결과는 Logs/EnemyPatrolVerification.txt에 기록된다. 다른 검증 묶음도 별도의 새 Play 세션에서 실행한다.