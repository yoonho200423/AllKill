# AllKill — 피격 인식 구현 및 검증
검증일: 2026-11-20 KST. Unity 6000.4.1f1, SampleScene / Stage01_Prototype.

## A. 생성 및 수정 파일
생성:
- Assets/Scripts/DamageInfo.cs (+ Unity 생성 .meta): 불변 피해 정보 및 선택적 ISourceDamageable 확장.
- Assets/Scripts/EnemyDamageAwarenessPlayVerification.cs (+ .meta): Editor 전용 Play Mode 검증 27개.
- EnemyDamageAwarenessImplementation.md: 이 보고서.

수정:
- Assets/Scripts/PlayerWeapon.cs: 발사 순간 공격자 위치 저장 및 피해 출처를 지원하는 대상에 정보 전달. 조준 계산과 탄도 계산은 변경하지 않음.
- Assets/Scripts/EnemyHealth.cs: 기존 IDamageable 호출 호환, 실제 HP 감소 후 생존 이벤트, 사망 이벤트 중복 방지.
- Assets/Scripts/EnemyAI.cs: 생존 피해 이벤트 구독, 플레이어 출처 검증, 피격 위치 기억/즉시 Chase, 피격 경계 상태, 공통 추적 경로 갱신. Unity 6 폐기 예정 GetInstanceID를 GetEntityId().GetHashCode()로 교체.
- Assets/Scripts/EnemyVisionDisplay.cs: 실제 시야 또는 피격 경계 상태일 때 빨간색.

8개 검증 로그를 최신 실행 결과로 갱신:
Logs/EnemyDamageAwarenessVerification.txt, EnemyPatrolVerification.txt, EnemyVerification.txt,
EnemyVisionVerification.txt, IntegratedAimVerification.txt, WeaponVerification.txt,
TopVerticalAimVerification.txt, MovementVerification.txt.
기존 시야 검증 실행으로 Screenshots의 EnemyVision 탑뷰/숄더뷰 캡처도 갱신됨.
씬·프리팹·무기/플레이어/적 능력치 에셋은 수정하지 않음.

## B. 공격자 정보 전달
DamageInfo는 공격자 Transform, 피해량, 명중 위치, 탄환 방향, 발사 시점 공격자 위치를 보관한다.
PlayerWeapon은 실제 첫 명중 Collider의 부모 IDamageable을 검색한다.
ISourceDamageable이면 새 정보로 한 번 호출하고, 아니면 기존 TakeDamage를 한 번 호출한다.
환경 피해를 포함한 구형 호출은 공격자가 null이므로 HP만 감소한다.

EnemyHealth는 유효한 양수 피해로 실제 HP가 감소했는지 확인한다.
사망하면 사망 이벤트만 처리하고 생존 피해 이벤트를 보내지 않는다.
생존 시 AI는 출처의 부모 PlayerHealth가 실제로 존재하고 활성/생존 상태인지 검사한다.
발사음, 근접 통과, 다른 적의 피격은 인식 경로에 포함되지 않는다.
새 피해 전달 경로는 값 형식과 재사용 이벤트 구독을 사용한다.

## C. 피격 상태 전환
- Patrol / Return → Chase: 기존 순찰 경로 중단, 공격 당시 위치 기억, NavMesh 경로 즉시 요청.
- Chase → Chase: 상태 전환 이벤트 중복 호출 없이 기억 위치와 기억 시각/경로 갱신.
- Attack: 현재 실제 시야/각도/공격 거리 조건을 만족하면 공격 간격을 유지. 아니면 Chase.
- Dead: 추가 피해/인식 없음.
- 공격자가 비활성화되거나 사망하면 기존 대상 해제 처리.
- 경로가 없거나 NavMesh 밖이면 안전하게 대기/재시도하고 기존 기억 만료 정책 적용.

피격은 시야 확보를 의미하지 않는다. 추적 목적지는 저장된 공격 당시 위치만 사용한다.
시야각·거리·장애물 검사를 다시 통과했을 때만 현재 플레이어 위치로 기억을 갱신한다.
시야 확보 또는 추가 피격 없이 3초가 지나면 Return 후 Patrol로 복귀한다.
집단 경계 전파는 없음.

## D. 시야 표시와 수치
피격 경계 상태는 빨간색이며 대상 해제 시 원래 표시로 돌아간다.
기존 일반 시야 상실 시 노란색 표시 정책은 유지했다.
빨간색은 인식 상태를 뜻하며 현재 사격 가능/실제 시야 확보를 보장하지 않는다.
부채꼴은 360도로 확장하지 않고 기존 50도(좌우25도), 15m와 장애물 클리핑을 유지한다.
사망 시 숨김, Collider 없음, 투명도/표시 여부 설정 유지.

BasicEnemyStats 확인값:
HP100 / 추적3m/s / 공격거리8m / 피해10 / 간격1초,
시야50도 / 거리15m / 탐지간격0.1초,
순찰반경5m / 속도1.5m/s / 대기1초 / 기억3초.

## E. 실제 검증
8개 스위트를 각각 새로운 Unity Editor Play Mode 세션에서 실행했다.

| 스위트 | PASS | FAIL |
|---|---:|---:|
| 신규 피격 인식 | 27 | 0 |
| 순찰 | 26 | 0 |
| 기존 적 전투 | 22 | 0 |
| 시야/표시 | 27 | 0 |
| 통합 조준 | 36 | 0 |
| 무기 | 34 | 0 |
| 탑뷰 상하 조준 | 8 | 0 |
| 이동 | 16 | 0 |
| 합계 | 196 | 0 |

신규 검증:
- 실제 PlayerWeapon 사격으로 적 자식 Collider 명중, HP100→90, 공격자/명중점/위치 정보 전달.
- 실제 뒤쪽 사격 및 15m 밖 사격 후 Chase/빨간색 인식.
- 기존 순찰 중단 및 Return에서 Chase 전환.
- 다른 적 미인식, 반복 피격 시 중복 상태 이벤트 없음.
- 기억 위치 NavMesh 목적지 적용, 시야 밖 이동 시 위치 비갱신, 재발견 시 갱신.
- 벽 차단 상태에서 피해 이벤트를 주입해 기억/반격 차단 확인.
- 실제 시야 안 Attack 상태 유지, 기존 3초 기억 만료 확인.
- 치명타/사후 추가 피해, 출처 없음/비플레이어/비활성/사망 공격자.
- NavMesh 밖 적 및 도달할 수 없는 기억 위치 처리.
- 사망 시 이동/시야 종료.

회귀 검증:
50도 경계, 15m 거리, 벽/Trigger/자식 Collider, 순찰 반경/대기/복귀/독립성,
실제 장애물 우회, 공격 간격1초, 플레이어 피해, 사격·조준·Q·시점 전환·재장전·엄폐물 차단.
통합 테스트에서 실제 설정의 걷기4 / 달리기6.5 / 사격 중4m/s, 탄퍼짐0도를 확인했다.
MovementVerification의 2.5m/s 항목은 복제된 테스트 설정에 대한 기존 검증이며 실제 PlayerStats 변경이 아니다.

최종 컴파일 오류0, 경고0. 최종 테스트 시작 이후 Console의 새 오류/경고0.
초기 컴파일에서 발견된 기존 GetInstanceID CS0618 경고는 수정 후 모든 테스트를 재실행했다.
Console의 과거 누적 오류는 이전 작업 기록이므로 이번 결과와 구분했다.

최종 씬 확인: SampleScene, dirty=false, Play Mode 종료,
PlayerHealth1 / EnemyAI3 / TestTarget0 / NavMesh194 triangles.

미검증: 독립 실행 빌드, 장시간 대규모 적 부하, 수동 장시간 플레이.
자동화된 실제 Unity Play Mode 검증을 실행했으며 이를 수동 플레이 검증으로 표기하지 않는다.

## F. 충돌 및 남은 리스크
검증 범위에서 기존 기능 충돌 없음.
PlayerMovement, AllKillCameraRig, PrototypeRifle, PlayerStats SHA256은 작업 전과 일치.
PlayerWeapon 변경은 공격자 스냅샷과 피해 전달 분기에만 한정했다.
적 능력치 및 조준 계산 변경 없음.

기존 3초 기억을 유지하므로 먼 공격자를 다시 보지 못하면 위치에 도착하기 전에 복귀할 수 있다.
추적 중 이동/회전으로 정상 시야를 확보하면 Attack으로 전환할 수 있다.
시야 부채꼴은 기존 두 높이 Raycast 기반 지면 투영 근사이며 정확한 탐지/사격 Raycast와 별도다.
기존 샘플링/경로 처리의 한계는 유지하며 새로운 탐색 행동이나 집단 경계는 추가하지 않았다.