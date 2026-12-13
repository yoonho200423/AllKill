# AllKill 전투 이펙트 구현·검증 보고

검증일: 2026-12-13 (한국 시간). Unity 6000.4.1f1, SampleScene.
최종 Play Mode 집중 검증: **46개 기능 검사 PASS, FAIL 0개**. Game View 캡처도 별도로 직접 확인했다. 검증 후 Play Mode를 종료했으며 씬은 수정되지 않은 상태다.

## A. 추가·수정 파일

추가:

- `Assets/Scripts/CombatParticleEffect.cs`: 단일 Particle System 버스트, 총구 추적, 수명 종료·정리.
- `Assets/Scripts/WeaponCombatEffects.cs`: 기존 실제 발사 이벤트 구독, 피해/표면 효과 분류, 사전 생성 풀.
- `Assets/Prefabs/CombatEffects/`: 아래 네 프리팹.
- `Assets/Materials/CombatEffects/Burst.mat`, `SoftBurst.png`: URP 기본 파티클 셰이더와 코드로 만든 방사형 텍스처. 외부 다운로드 없음.
- 위 Unity 에셋의 `.meta` 파일.
- `AgentScripts/CombatEffectsSetup.cs`: Edit Mode 에셋 구성 스크립트.
- `AgentScripts/CombatEffectsVerification.cs`, `CombatEffectsEnemyChecks.cs`, `CombatEffectsVisualChecks.cs`, `CombatEffectsGateChecks.cs`: 임시 Play Mode 검증 스크립트. Assets 밖에 있어 게임 빌드에 포함되지 않음.
- 이 보고서와 `Screenshots/CombatEffects/`의 검증 기록·대표 캡처.

수정:

- `PlayerWeapon.cs`: 기존 `ShotRecord`에 normal, hasSurfaceHit, damageApplied를 추가. 기존 Raycast 결과를 그대로 전달하며, 실제 EnemyHealth 감소를 기록한다. 기존 Light/구체 임시 효과를 제거했다.
- `EnemyAI.cs`: 기존 공격 결과를 `LastShot`에 보관한다. 기존 `ShotDischarged` 이벤트·발사 순서는 그대로다.
- `Player.prefab`, `BasicRangedEnemy.prefab`: WeaponCombatEffects와 네 효과 참조를 추가했다. VisualMuzzle의 위치·회전·참조는 변경하지 않았다.

## B. 프리팹 구성

모두 `ParticleSystem + ParticleSystemRenderer + CombatParticleEffect`로 구성된다. 자동 재생·반복 방출은 꺼져 있으며 전용 컴포넌트가 필요한 순간에만 Emit한다. 로컬 +Z가 방출 방향이다.

| 프리팹 | 설정 수명 | 입자 수 | 색상·형태 |
|---|---:|---:|---|
| RifleMuzzle | 0.08초 | 12 | 주황/노랑, 좁은 전방 원뿔 |
| PistolMuzzle | 0.10초 | 9 | 밝은 노랑, 더 작은 전방 원뿔 |
| CharacterHit | 0.15초 | 12 | 적색, 넓게 퍼지는 입자 |
| SurfaceImpact | 0.25초 | 16 | 청백색, 더 작고 빠른 표면 파편 |

총구 효과는 원점에 놓인 뒤 VisualMuzzle을 추적한다. 충돌 효과는 실제 충돌점에 고정되며 표면 normal을 +Z로 사용한다. 발사 승인 단계가 LateUpdate이므로 Emit 직후 짧은 시뮬레이션으로 같은 렌더 프레임에 입자 데이터를 갱신한다.

## C. 플레이어 소총 결과

- 단발 1회당 화염 1회, 자동 연사 발사 수와 화염 수 일치. 1.03초 구간에서 6발/6회(즉시 첫 발 포함).
- 탄약 0, 재장전, GAME OVER, STAGE CLEAR에서 새 발사·화염 없음.
- 탑뷰, 숄더뷰, Q 회전 후, 이동 중 사격 PASS.
- 발사 프레임 최종 총구와 실제 발사 원점 차이 **0cm**.
- 기존 총구 매몰 정책 유지: 막혀도 탄약을 소모하는 소총은 화염을 표시한다. 이 경우 Overlap에는 Raycast normal이 없으므로 가짜 표면 효과를 만들지 않는다.

대표 화면: [탑뷰](Screenshots/CombatEffects/Top_Single.png), [숄더뷰](Screenshots/CombatEffects/Shoulder_Shot.png), [이동 사격](Screenshots/CombatEffects/Moving_Shot.png).

## D. 적 권총 결과

- 실제 경호원 7기 각각 피해 10, 화염 1회, 피격 효과 1회, 기존 Tracer를 확인했다.
- 실제 AI 공격 간격 **1.0011초**. 기존 설정 1초 유지.
- **7기가 같은 프레임에 실제 사격**했으며 모두 효과 발생, 원점 오차 0cm.
- 막힌 공격에는 화염·가짜 피격 없음. 사망 후 발사 없음.
- GAME OVER 이후 새로운 효과 없음, 기존 Tracer 잔류 없음.
- 재시작 후 첫 발에 효과 1회·피해 10으로 정상 복구.
- EnemyShotAfterPose의 순서와 EnemyPistolPose는 수정하지 않았다.

대표 화면: [7기 동시 공격](Screenshots/CombatEffects/Seven_Volley.png).

## E. 충돌·피격 결과

- 적 일반 명중과 처치 명중 모두 실제 HP 감소 후 적색 효과 발생.
- 사망한 적에 중복 효과 없음. 엄폐물 뒤 적에 가짜 피해·피격 효과 없음.
- 기존 히트 마커 이벤트와 실제 표시 유지.
- 벽·바닥의 실제 Raycast 점과 normal 사용. 허공에는 충돌 효과 없음.
- 적 권총의 플레이어 명중 효과 확인.
- 적의 시야/기존 총구 검사는 통과하지만 최종 VisualMuzzle Raycast만 가로막는 얇은 엄폐물에서 표면 효과 1회와 플레이어 무피해를 확인했다.
- 효과용 Raycast는 추가하지 않았다. 기존 접촉 명중 분기는 기존 접촉 위치를 사용한다.

실제 Game View 확인: [벽](Screenshots/CombatEffects/Wall_Visible.png), [바닥](Screenshots/CombatEffects/Floor_Impact.png), [일반 명중](Screenshots/CombatEffects/Enemy_Hit_Visible.png), [처치](Screenshots/CombatEffects/Enemy_Kill_Visible.png), [플레이어 피격](Screenshots/CombatEffects/Enemy_Shot_Player_Hit.png).

## F. 수명·성능 처리

- 소총: 종류별 30슬롯. 기존 발사 시계가 한 프레임에 탄창 분량을 따라잡는 경우에도 슬롯을 덮어쓰지 않도록 상한을 맞췄다.
- 권총: 개체당 종류별 2슬롯. 기본 씬 총 **132개**의 가벼운 단일 Particle System 인스턴스이며, 평소에는 비활성이다.
- 사격 중 Instantiate/Destroy 없음. 장면 초기화 시 생성, 장면 종료 시 정리.
- 수명은 unscaled time으로 관리한다. 피해/종료 이벤트에서 즉시 Clear하며, 발사 주체 비활성 상태도 확인한다.
- OnEnable/OnDisable 구독·해제 대칭. 씬 재시작으로 풀을 새로 생성한다. 재시작 후 8개 구독 컴포넌트, 활성 효과 0개 확인.

## G. Play Mode PASS / FAIL / 미검증

| 범위 | 결과 |
|---|---|
| 소총 단발·연사·빈 탄창·재장전·두 시점·Q·이동 | PASS |
| 적 7기 개별·동시 발사·공격 간격·사망·재시작 | PASS |
| 적 일반/처치·플레이어 피격·벽·바닥·허공·엄폐물 | PASS |
| 총구 원점 0cm·피해량·차단 정책·Tracer·히트 마커 | PASS |
| GAME OVER/STAGE CLEAR 입력 차단·수명 종료·잔류 정리 | PASS |
| 실제 Game View에서 네 종류 효과 표시 | PASS |
| 최종 프로젝트 컴파일 오류/경고 | 0 / 0 |
| 신규 NullReferenceException | 0 |
| 전체 게임 대규모 회귀·별도 Player 빌드·저사양 장치 성능 | 미검증 — 이번 집중 검증 범위 밖 |

기능 기록: [주 검증](Screenshots/CombatEffects/Verification.txt), [적 집중 검증](Screenshots/CombatEffects/EnemyChecks.txt), [종료·총구 차단](Screenshots/CombatEffects/GateChecks.txt), [시각 캡처 조건](Screenshots/CombatEffects/VisualChecks.txt).

초기 검사에서는 스크린샷 저장 지연으로 순간 효과/Tracer를 놓치거나 입력 해제가 늦어지는 문제가 있었다. 발사 프레임 캡처와 즉시 입력 해제로 검증 코드를 수정하고 다시 실행했다. 초기에 발견된 obsolete API 컴파일 경고도 수정했다. 위 기록은 수정 후 최종 결과다. 대표 PNG는 Game View 원본을 1280×720으로 축소한 것으로, 원본은 `Logs/CombatEffects/`에 남아 있다.

## H. 기존 시스템 충돌 여부

이번 집중 검증에서 충돌 없음. 소총 10/5발·초/30발/2초/100m/탄퍼짐 0도, 적 10/1초/8m 에셋 값 유지. AI 탐지·추적·순찰, 양손 IK, VisualMuzzle, 발사 확정 순서, 애니메이션, 사망 처리, StageManager, HUD, 재장전 링은 수정하지 않았다. 기존 소총 임시 Light/구체 효과만 새 전용 효과로 교체했다. 씬에 검증용 오브젝트를 저장하지 않았다.

## I. 남은 시각적 품질 문제

- 탑뷰의 먼 줌에서는 효과가 작고 짧다. 숄더뷰에서는 더 명확하다.
- 기본 파티클 기반의 단순한 화염이며 사실적인 화염 텍스처나 조명 번쩍임은 없다.
- 충돌점은 실제 위치를 유지하므로 벽 반대편이나 모델에 가려지면 보이지 않는 것이 정상이다. 조준점과 겹친 피격은 처음 몇 프레임 가독성이 낮다.
- 각 효과는 프리팹 참조만 바꿔 교체할 수 있다. 사운드·탄피·폭발·카메라 흔들림은 추가하지 않았다.
