# AllKill 피격·충돌 사운드 4종 구현 보고

2026-12-13 (한국 시간), Unity 6000.4.1f1 / SampleScene.

**4종 구현 완료. 최종 집중 기능·PCM 검사 44개 PASS, FAIL 0개. 실제 청취는 미검증.** 검증 후 Play Mode를 종료했다. 기존 총기 사운드나 기존 전투 스크립트는 수정하지 않았다.

## A. 사용한 AudioClip 이름·경로

`Regular Impact Sounds - Sound Effects`의 실제 임포트 경로는 `Assets/RegularImpactsSFX/`다. AudioClip 108개에 대해 실제 길이, 채널, 샘플레이트, PCM peak/RMS 및 잔향 신호를 조사했다.

- [전체 108개 파일·길이·파형 통계](ImpactAudioEvidence/Inventory.json)
- [선택한 네 파일의 10ms 단위 파형 envelope](ImpactAudioEvidence/SelectedWaveformEnvelope.csv)

| 용도 | 원본 AudioClip 경로 | 길이 | PCM peak / RMS |
|---|---|---:|---:|
| 플레이어 피격 | `Assets/RegularImpactsSFX/ImpactPunchBag01/SFX_impactpunchbag02.wav` | 0.913039초 | 0.434601 / 0.047009 |
| 적 피격 | `Assets/RegularImpactsSFX/ImpactPunchBag01/SFX_impactpunchbag03.wav` | 0.653787초 | 0.398163 / 0.040235 |
| 벽·엄폐물·기본 충돌 | `Assets/RegularImpactsSFX/ImpactHighDry01/SFX_impactdry02.wav` | 1.016168초 | 0.258179 / 0.025134 |
| 바닥 충돌 | `Assets/RegularImpactsSFX/ImpactSimple01/SFX_impactsimple02.wav` | 0.289637초 | 0.206146 / 0.017552 |

네 파일 모두 기존 44.1kHz 스테레오 WAV다. 다운로드·합성·원본 편집·길이 변경 없음.

선정 근거:

- 신체 피격은 PunchBag 타격 계열을 사용했다. 플레이어용 02가 적용 03보다 peak/RMS가 크고, 짧은 초기 타격 신호가 있다. 절대 PCM 진폭 0.01을 넘는 마지막 샘플은 각각 약 0.156초와 0.112초다. 파일 전체 길이는 잔향까지 포함한다.
- 벽에는 건조한 충격 계열 HighDry를 사용했다. 바닥용 Simple02는 더 짧고 peak/RMS도 낮아 상대적으로 가벼운 충돌 피드백 후보로 선정했다.
- 이는 에셋 분류와 파형 측정에 근거한 선정이다. 직접 듣고 음색의 적합성을 확정한 것은 아니다. 유리병·캔·종·시네마틱 충격처럼 용도가 다른 파일은 연결하지 않았다.

## B. 추가·수정 파일

추가 런타임 스크립트 및 `.meta`:

- `Assets/Scripts/DamageImpactAudio.cs`: 실제 HP 감소 이벤트 구독. 플레이어/적 모두 처리하며 치명타도 포함한다.
- `Assets/Scripts/ShotSurfaceAudio.cs`: 기존 `PlayerWeapon.ShotFired`, `EnemyAI.ShotDischarged` 결과 구독. 추가 Raycast 없음.
- `Assets/Scripts/ImpactAudioPool.cs`: 씬 소유 음성 64개를 사전 생성해 충돌점/캐릭터 위치에서 재생한다.
- `Assets/Scripts/ImpactAudioSurface.cs`: 명시적 Floor/Wall 분류 메타데이터.

수정 에셋:

- `Assets/Prefabs/Player.prefab`: DamageImpactAudio와 ShotSurfaceAudio 추가, 플레이어 피격 클립 연결.
- `Assets/Prefabs/BasicRangedEnemy.prefab`: 같은 구독 컴포넌트 추가, 적 피격 클립 연결. 씬의 적 7기에 상속된다.
- `Assets/Scenes/SampleScene.unity`: Combat Impact Audio 풀 오브젝트 및 기존 Floor, SpawnPlatform, ExitZone_Visual의 바닥 메타데이터 추가. Collider 형상·Layer·Tag는 변경하지 않았다.

편집/검증 파일:

- `AgentScripts/ImpactAudioSetup.cs`
- `AgentScripts/ImpactAudioVerification.cs`
- `AgentScripts/ImpactAudioAdditionalChecks.cs`
- 이 보고서와 `ImpactAudioEvidence/`.

기존 스크립트 **61개 SHA-256 모두 작업 전과 동일**하다. 여기에는 기존 총기 오디오, 사격, 건강, 애니메이션, 이펙트, HUD, StageManager 코드가 포함된다. [감사 기록](ImpactAudioEvidence/FinalAudit.json).

## C. 플레이어 피격 결과

- `PlayerHealth.damaged`에서 이전 HP와 현재 HP를 비교한다. 실제 HP 감소가 없으면 재생하지 않는다.
- 실제 적 7기 권총 공격에서 HP 100→30, 피격음 요청 7회 확인.
- 치명타를 포함해 HP 100→0의 총 10회 피해에 피격음 요청 10회.
- `BlockDamage()` 상태에서 실제 AI가 사격해도 HP 감소·피격음·가짜 표면 충돌음 없음.
- GAME OVER 이후 추가 재생 없음. 재시작 후 정상 재생.
- 2D로 플레이어가 안정적으로 인지할 수 있게 구성했다. 활성 AudioListener는 기존 1개 그대로다.
- 피격 Source PCM 측정 피크: **0.032589**.

## D. 적 피격 결과

- `EnemyHealth.damaged`의 실제 감소를 사용한다. 생존 피해만 보내는 `SurvivedDamage`나 피격 애니메이션 시작 이벤트에 연결하지 않았다.
- 실제 소총 5발 연속 명중에서 피해 5회·피격음 요청 5회 일치.
- 기존 EnemyHitAnimation의 CoalescedRequests가 증가하는 동안에도 모든 피해의 오디오 요청이 유지됐다.
- 마지막 처치탄에서 요청 발생, 사망 후 추가 피해 호출에는 요청 없음.
- 적 7기의 같은 프레임 피해에도 각자 한 번씩 처리됐다. 이 동시 피격 검사는 제어된 TakeDamage 호출로 실제 HP 감소를 발생시킨 것이며, 소총이 한 번에 7명을 맞힌 것으로 보고하지 않는다.
- 적 월드 위치 + 높이 1m에서 3D 재생한다. 단일 적 실제 피격 Source PCM 피크 **0.026394**, 가까운 적 7기 동시 피격의 혼합 PCM 피크 **0.189884**.

## E. 벽·엄폐물 충돌 결과

- 파티클과 같은 기존 ShotRecord의 collider, hasSurfaceHit, end를 사용한다. 사운드 전용 명중 판정 없음.
- 실제 스테이지 `WestBoundary`와 통제된 엄폐물에 대한 소총 충돌을 확인했다.
- 적 권총에서도 최종 VisualMuzzle Raycast만 가로막는 작은 엄폐물에 표면음 1회가 발생하고 플레이어 피해는 없음을 확인했다.
- 실제 Raycast 점, AudioSource 월드 위치, SurfaceImpact 파티클 발생점이 일치한다.
- 벽 연사에서 발사/실제 충돌 수와 요청 수가 일치했다.
- 플레이어·적 Collider는 피해 적용 여부와 무관하게 표면음에서 제외하여 이중 재생을 방지한다.
- 허공 사격에는 재생하지 않는다. 소총 총구 Overlap만 있고 실제 Raycast 표면 데이터가 없는 경우에도 가짜 충돌음을 만들지 않는다.
- 벽 Source PCM 측정 피크: **0.015681**.

## F. 바닥 충돌 결과

- 기존 스테이지 바닥·벽은 모두 Layer 0 / Untagged여서 해당 정보만으로 구분할 수 없었다.
- 확인된 바닥 3개에 `ImpactAudioSurface(Floor)`를 명시했다. 동일 메타데이터를 가진 통제된 바닥 Collider에 실제 소총을 발사해 확인했다.
- 바닥음 1회, 벽음 중복 없음, 파티클/실제 Raycast와 위치 일치 PASS.
- **표면 normal로 분류하지 않는다.** 기울어진 미분류 엄폐물은 기본 충돌음, 명시적으로 Floor로 표시한 경사면은 바닥음을 사용한다.
- 미분류 표면의 기본 충돌음은 벽 클립과 같다. 이 경우 바닥으로 추정하지 않는다.
- 바닥 Source PCM 측정 피크: **0.010934**.

## G. AudioSource 구성·볼륨·수명

| 용도 | Source Volume | Spatial Blend | Min / Max Distance |
|---|---:|---:|---:|
| 플레이어 피격 | 0.75 | 0 | 해당 없음 |
| 적 피격 | 0.65 | 1 | 2m / 20m |
| 벽·기본 충돌 | 0.45 | 1 | 2m / 20m |
| 바닥 충돌 | 0.40 | 1 | 2m / 20m |

공통: pitch 1.0, Doppler 0, Play On Awake Off, Loop Off, 3D Linear roll-off. 클립·볼륨·거리·새 효과 mixGain을 인스펙터에서 교체/조정할 수 있다.

새 효과에만 별도 **mixGain 0.1**을 적용했다. 실효 게인은 위 Source Volume × 0.1이며, 3D는 거리 감쇠가 추가된다. 기존 총기 볼륨·mixGain·감쇠는 변경하지 않았다.

- 소총 8발, 적 권총 7발, 플레이어 피격음이 겹친 최종 측정 피크: **0.888651**. 해당 구간 출력 포화·음성 가상화 없음.
- 새 3D 풀의 음향 시험 거리 2/10/19/21m에서 측정 피크: **0.016364 / 0.009091 / 0.000909 / 0**. 이 시험은 AI 사거리를 바꾸지 않고 풀로 직접 클립을 재생한 음향 검사다.
- 씬 진입 시 64개 Source를 생성한다. 실제 피해·충돌 중 Instantiate/Destroy 없음.
- 재생 중인 Source를 정상적으로 재사용하지 않아 이전 위치나 잔향이 다음 충돌점으로 이동하지 않는다. DSP 시간과 실제 isPlaying으로 빈 슬롯을 확인한다.
- 64개가 모두 점유된 비정상적 초과 상황에서는 가장 오래된 잔향만 중단하고 신규 요청을 재생한다. 무제한 중첩이나 신규 요청의 조용한 누락은 없다. 이번 지원 시나리오의 최대 동시 impact voice는 7개였고 **VoiceSteals 0**이었다.
- 파티클과 오디오 수명은 별개다. 원본 잔향을 끝까지 재생하고, GAME OVER/STAGE CLEAR에서는 새 요청만 차단한다. 씬 전환 시 풀과 Sources가 함께 제거된다.

## H. Play Mode PASS / FAIL / 미검증

| 범위 | 결과 |
|---|---|
| 실제 HP 감소·무시·치명타·사망 후 차단 | PASS |
| 5Hz 적 명중·애니메이션 억제와 독립·적 7기 동시 피해 | PASS |
| 적 7기의 실제 권총 공격·플레이어 피격 | PASS |
| 소총/권총의 벽 충돌·바닥·허공·캐릭터 이중음 방지 | PASS |
| 충돌점/파티클 일치·명시적 표면 분류·불명확한 표면 기본값 | PASS |
| PCM 출력·거리 감쇠·합산 여유·풀 수명 | PASS |
| 기존 총성·재장전 4단계·화염·피격/표면 FX·히트 마커 | 집중 검사 PASS |
| 기존 공격 수치·죽음·GAME OVER·STAGE CLEAR·재시작 | PASS |
| 최종 컴파일 오류·경고 | 0 / 0 |
| 신규 런타임 NullReferenceException | 0 |
| 실제 청취: 음질·타격감·총성과의 밸런스·충돌음 자연스러움 | **미검증** |

총 **44개 집중 검사 PASS / FAIL 0**. [기본 37개](ImpactAudioEvidence/Checks.txt), [추가 7개](ImpactAudioEvidence/AdditionalChecks.txt). 일부 조건은 통제된 임시 Collider/직접 피해 호출/음향 시험 Source로 분리 검증했으며, 실제 소총·AI 사격 검사와 구분해 위에 명시했다. 기존 대규모 회귀 검사는 반복하지 않았다.

## I. 기존 시스템 충돌 여부

이번 집중 검사에서 충돌 없음. 기존 61개 스크립트 무수정. 소총 10/5발·초/30발/2초/100m, 적 10/1초/8m 유지. 기존 총기 사운드 설정과 재장전 4단계 유지. 양손 IK, 총구 확정 순서, Tracer, 애니메이션, 이펙트 풀링, HUD, StageManager 로직은 수정하지 않았다. 스테이지의 충돌 형상이나 태그/레이어를 바꾸지 않았다. 활성 Listener 1개, 검증 후 씬 dirty=false 확인.

## J. 남은 사운드 품질 문제

- 이 환경에서는 오디오를 직접 들을 수 없어 실제 음질·타격감·밸런스·자연스러움을 확정하지 않았다. PCM 출력 성공을 청취 PASS로 표시하지 않는다.
- PunchBag 계열은 신체 타격 피드백 후보이며, 고유한 탄환 관통음/보호복 재질 표현까지 보장하지 않는다.
- 바닥과 벽은 각 1개 클립이다. 콘크리트·목재·금속별 세분화나 음색 변주는 추가하지 않았다.
- 미분류 신규 오브젝트는 기본 충돌음을 사용한다. 신규 바닥/경사면은 Floor 메타데이터를 명시해야 한다.
- 발소리·사망음·UI 효과음·배경음악은 추가하지 않았다.
