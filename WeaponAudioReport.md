# AllKill 총기 사운드 구현·검증

2026-12-13 (한국 시간), Unity 6000.4.1f1, `SampleScene`.

소총 발사음·적 권총 발사음·소총 재장전음을 구현했다. 최종 집중 검증은 **기능/오디오 출력 데이터 53개 PASS, FAIL 0개**다. **직접 청취는 이 환경에서 불가능하여 미검증**이다. 재생 횟수뿐 아니라 Unity AudioListener의 실제 렌더링된 PCM 출력도 측정했지만, 이를 사람의 청취 PASS로 간주하지 않았다. 검증 후 Play Mode를 종료했다.

## A. 사용한 AudioClip과 선정 이유

프로젝트에 임포트된 오디오 **47개**의 실제 경로·길이·채널·샘플레이트를 조사했다. 전체 목록: [AudioInventory.csv](AudioEvidence/AudioInventory.csv).

사용한 원본은 모두 프로젝트의 FreeWeaponSFX_v1.1에 있던 44.1kHz 스테레오 WAV다. 다운로드·합성·파일 자르기·시간 늘리기를 하지 않았다.

| 용도 | 파일 경로 | 실제 길이 |
|---|---|---:|
| 소총 단발 | `Assets/FreeWeaponSFX_v1.1/AssaultRifle/Gunshots/sfx_wpn_ar_gunshot_01.wav` | 1.500000초 |
| 권총 단발 | `Assets/FreeWeaponSFX_v1.1/Handgun/Gunshots/sfx_wpn_hgn_gunshot_01.wav` | 1.000000초 |
| 소총 탄창 제거 | `Assets/FreeWeaponSFX_v1.1/AssaultRifle/Reload/sfx_wpn_ar_reload_01_magOut.wav` | 0.624989초 |
| 소총 탄창 꺼내기 | `Assets/FreeWeaponSFX_v1.1/AssaultRifle/Reload/sfx_wpn_ar_reload_02_magDraw.wav` | 0.500000초 |
| 소총 탄창 삽입 | `Assets/FreeWeaponSFX_v1.1/AssaultRifle/Reload/sfx_wpn_ar_reload_03_magIn.wav` | 0.624989초 |
| 소총 장전 | `Assets/FreeWeaponSFX_v1.1/AssaultRifle/Reload/sfx_wpn_ar_reload_04_charge.wav` | 0.750000초 |

선정 근거:

- 파일의 무기 종류·동작 구분이 요청과 일치한다. 소총과 권총의 01은 각 종류의 단발 클립이며, 해당 종류의 02/03도 동일 길이다. 청취로 01의 음색이 더 좋다고 판단한 것은 아니다.
- 단발 파일 자체에 잔향이 있다. 별도 소총 tail 4.75초·권총 tail 4초를 추가하지 않아 불필요한 잔향 중첩을 피했다.
- 소총 재장전이 네 단계로 분리되어 있어 기존 애니메이션 손 움직임에 맞출 수 있다. 무관한 권총·산탄총 재장전음은 사용하지 않았다.
- 선택한 클립은 로드 완료/Decompress On Load 상태에서 재생했다. 필요한 파일 누락으로 보류한 항목은 없다.

## B. 신규·수정 스크립트 및 프리팹

신규 런타임 스크립트와 `.meta`:

- `Assets/Scripts/PlayerWeaponAudio.cs`: `PlayerWeapon.ShotFired`, `reloadStarted`, `reloadCompleted` 구독. 2D 총성과 단계별 재장전음, 취소·종료 정리.
- `Assets/Scripts/EnemyWeaponAudio.cs`: `EnemyAI.ShotDischarged` 구독. 확정된 총구 원점에서 3D 총성 재생, 사망·공격 중단·결과 화면 정리.
- `Assets/Scripts/PlayerAudioListenerFollow.cs`: 단일 Listener를 플레이어의 AimPosition으로 이동하고 카메라 yaw를 따른다. 카메라나 플레이어 Transform은 변경하지 않는다.

수정 에셋:

- `Assets/Prefabs/Player.prefab`: PlayerWeaponAudio, 소총/재장전용 AudioSource 자식 2개와 클립 참조.
- `Assets/Prefabs/BasicRangedEnemy.prefab`: EnemyWeaponAudio, 권총용 AudioSource 자식 1개와 클립 참조. 씬의 7기에 상속된다.
- `Assets/Scenes/SampleScene.unity`: Main Camera의 AudioListener를 제거하고 `Gameplay Audio Listener` 오브젝트의 Listener로 대체했다. **활성 Listener는 1개**다. 탑뷰 카메라 높이가 적 거리 감쇠를 왜곡하지 않게 하기 위한 오디오 변경이다.

편집/검증용 파일:

- `AgentScripts/WeaponAudioSetup.cs`
- `AgentScripts/WeaponAudioVerification.cs`
- `AgentScripts/EnemyAudioVerification.cs`
- `AgentScripts/WeaponAudioIntegrationChecks.cs`
- 이 보고서와 `AudioEvidence/`.

기존 게임 스크립트를 수정하지 않았다. PlayerWeapon, EnemyAI, 애니메이션, 이펙트 등을 포함한 기존 스크립트 **58개 SHA-256이 작업 전과 동일**하다. [최종 감사 기록](AudioEvidence/FinalAudit.json).

## C. 플레이어 소총 검증

- 단발 1회당 총성 1회·화염 1회 PASS.
- 5발/초 연사에서 발사 수와 총성/화염 수 일치 PASS. 1.03초 측정 구간에 첫 발을 포함하여 6발/6회.
- `PlayOneShot`으로 1.5초 클립의 음성들을 겹쳐 재생한다. 다음 발에서 이전 클립을 Stop/재시작하지 않는다. 연사 종료 0.45초 후에도 잔향 음성이 유지되고 이후 정상 종료하는 것을 확인했다.
- 빈 탄창·재장전·GAME OVER·STAGE CLEAR에서는 새 총성 없음.
- 탑뷰·숄더뷰·이동 사격 PASS. 2D 설정으로 시점 거리 변화의 영향을 받지 않는다.
- 실제 PCM 신호 확인: 최종 소총 단발 측정 피크 **0.36142**.
- 발사 이벤트와 오디오 호출은 같은 프레임이며, 총구 정렬 오차 0cm.

소리 끊김에 대한 구현·음성 수명 검증은 PASS지만, 귀로 듣는 끊김/음질 평가는 미검증이다.

## D. 적 권총 검증

- 실제 적 7기 각각 공격 1회당 총성 1회, 화염 1회, 피해 10, 피격 효과와 Tracer 유지 PASS.
- 기존 `ShotFired`는 차단된 시도도 기록하므로 사용하지 않았다. 실제 발사를 나타내는 `ShotDischarged`에만 연결했다.
- 총구 차단·사망 후·GAME OVER 후 새 총성 없음. 재생 중 음성도 결과/사망 시 정리된다.
- 7기 모두 **같은 프레임에 실제 발사**하여 7개 AudioSource가 재생되는 것을 확인했다.
- 공격 간격 측정 **1.00117초**, 공격력 10·사거리 8m 유지.
- 재시작 후 첫 공격에 총성 1회·피해 10으로 정상 복구.
- 최종 적 7기 동시 발사 PCM 측정 피크 **0.41603**.

## E. 재장전음 검증

기존 PlayerRifleAnimation/RifleActionMotion의 손 위치 샘플을 조사하고, 애니메이션과 동일한 `1 - ReloadRemainingFraction`을 읽는다. 새로운 재장전 판정이나 게임 타이머는 없다.

| 단계 | 진행률 | 기존 2초 동작에서 시작 | 원본 끝까지 재생 시 종료 |
|---|---:|---:|---:|
| 탄창 제거 | 0.10 | 0.20초 | 약 0.825초 |
| 탄창 꺼내기 | 0.35 | 0.70초 | 1.20초 |
| 탄창 삽입 | 0.60 | 1.20초 | 약 1.825초 |
| 장전 | 0.75 | 1.50초 | 2.25초 |

- `reloadStarted`로 승인된 시퀀스만 시작한다. 첫 기계음은 손이 이동하는 진행률 10%에 발생한다.
- 재장전 한 번에 각 단계 1회씩, 총 4회. 최종 실제 호출 진행률: **0.100646 / 0.350334 / 0.600602 / 0.750288**.
- 탄창이 가득 찼거나 이미 재장전 중이면 새 시퀀스/소리가 발생하지 않는다.
- 사망, 무기 비활성화, 씬 재시작 시 진행 중 소리가 정리된다. 재시작 후 4개 단계 정상 복구.
- 재장전 게임 시간은 2초 그대로다. 마지막 클립의 절대 샘플 진폭 0.01 초과 신호는 시작 후 약 0.453초까지라서 시퀀스 시점 약 **1.953초**까지다. 작은 나머지 잔향을 위해 2.25초까지 원본 재생을 허용한다. 완료 시 잘라내거나 pitch를 바꾸지 않는다.
- 실제 재장전 PCM 측정 피크 **0.15715**.

애니메이션 진행률과 단계 호출의 동기화는 PASS. 실제 청취로 판단하는 기계음의 자연스러움은 미검증이다.

## F. 3D 오디오·볼륨·합산 출력

| 설정 | 소총 | 재장전 | 적 권총 |
|---|---:|---:|---:|
| AudioSource 볼륨 | 0.8 | 0.7 | 0.6 |
| Spatial Blend | 0 | 0 | 1 |
| Min / Max Distance | 해당 없음 | 해당 없음 | 3m / 25m |
| Roll-off | 해당 없음 | 해당 없음 | Linear |
| Pitch / Doppler | 1 / 0 | 1 / 0 | 1 / 0 |
| 별도 mixGain | 0.5 | 0.5 | 0.09 |

AudioClip, 볼륨, mixGain, 적 거리/감쇠 설정, 재장전 클립/진행률은 인스펙터에서 변경할 수 있다. 실제 PlayOneShot 배율은 Source 볼륨과 mixGain의 곱이며, 적은 여기에 3D 감쇠가 적용된다. 요청한 Source 볼륨은 유지했지만 합산 출력 보호를 위해 실효 게인을 낮췄다는 점을 명시한다.

합산 조정 근거:

1. 같은 권총 파형 7개가 같은 프레임에 겹쳐 최초 출력 피크가 **1.0에 포화**됐다.
2. 권총 mixGain 0.18에서 7기 단독 피크는 약 0.832였으나, 플레이어 소총까지 함께 발사하면 다시 1.0에 닿았다.
3. 총기 전체에 추가 6dB 여유를 두어 소총/재장전 mixGain 0.5, 권총 0.18 × 0.5 = **0.09**로 구성했다. 파형을 잘라내는 리미터나 범용 AudioManager는 추가하지 않았다.
4. 최종 소총 7발과 적 7발이 겹치는 집중 검사에서 피크 **0.73995**, AudioSource 가상화 없음. 시스템 볼륨과 Unity 전역 오디오 설정은 변경하지 않았다.

거리 검증은 실제 AI 사거리 8m를 변경하지 않고, 같은 설정을 복사한 임시 음향 시험 Source로 추가 측정했다. 이 시험은 AI 공격 판정 검증과 구분된다.

| Listener와 거리 | 최종 PCM 측정 피크 |
|---:|---:|
| 3m | 0.068885 |
| 12m | 0.040705 |
| 24m | 0.003131 |
| 26m | 0 |

## G. Play Mode PASS / FAIL / 미검증

| 범위 | 결과 |
|---|---|
| 소총 단발·연사·빈 탄창·재장전·두 시점·이동 | 기능/PCM PASS |
| 적 7기·1회당 1음·차단·사망·GAME OVER·재시작 | 기능/PCM PASS |
| 3D 감쇠·7기 동시·소총 포함 합산 출력 | 측정 PASS |
| 재장전 승인·4단계 시점·거부·취소·재시작 | 기능/PCM PASS |
| 피해·화염·피격·충돌·히트 마커·총구 정렬 | 집중 통합 PASS |
| GAME OVER·STAGE CLEAR·Listener 중복 방지 | PASS |
| 최종 컴파일 오류·경고 | 0 / 0 |
| 신규 런타임 NullReferenceException | 0 |
| 실제 스피커/헤드폰 청취, 주관적 음색·AV 자연스러움 | **미검증** |

총 **53개** 집중 기능/출력 검사 PASS. [플레이어 22개](AudioEvidence/PlayerChecks.txt), [적 24개](AudioEvidence/EnemyChecks.txt), [통합 7개](AudioEvidence/IntegrationChecks.txt).

초기 합산 출력 실패는 게인 조정 후 다시 검증했다. [초기 적 7기 결과](AudioEvidence/EnemyChecksBeforeHeadroom.txt), [추가 여유 적용 전 소총 합산 결과](AudioEvidence/IntegrationBeforeFinalHeadroom.txt)를 남겼다. 첫 플레이어 검증의 후반은 Game View 포커스 상실로 입력이 차단되어 실패했다. 기존 포커스 정책을 바꾸지 않고 정상적인 입력 재개 후 최종 검사를 다시 수행했다. 이전 전투 이펙트 46개 전체 회귀는 반복하지 않았다.

## H. 기존 시스템 충돌 여부

이번 집중 검사에서 충돌 없음. 기존 58개 스크립트 무수정. 사격 판정·데미지·사거리·발사 속도·탄창·재장전 시간·AI·애니메이션·IK·VisualMuzzle·Tracer·StageManager·HUD·이펙트 풀링을 변경하지 않았다. 오디오 이벤트 구독은 OnEnable/OnDisable에서 대칭적으로 등록/해제한다. 런타임 재생 시 오브젝트를 생성/파괴하지 않는다. 씬에는 9개 AudioSource(플레이어 2 + 적 7)와 활성 Listener 1개가 있다. 검증용 오브젝트는 씬에 저장하지 않았다.

## I. 남은 오디오 품질 문제

- 실제 청취가 불가능하므로 체감 음량, 음색, 잔향의 자연스러움, 재장전의 주관적 시청각 일치는 확정하지 않았다.
- 동일 총성 클립을 반복하므로 음색 변주가 없다. 임의 pitch 변조는 추가하지 않았다.
- 혼합 여유를 위해 적 단독 총성은 초기 실효 음량보다 낮다. 최종 볼륨 균형은 실제 장치에서 청취할 필요가 있다.
- Linear 감쇠만 적용하며 벽 차폐 음향이나 환경별 잔향은 구현하지 않았다.
- 발소리·피격음·충돌음·사망음·배경음악은 추가하지 않았다.
