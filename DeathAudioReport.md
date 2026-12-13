# AllKill 사망 사운드 구현·검증 — 2026-12-13

## A. AudioClip

임포트된 Effort Sounds 남성 음성 41개와 Regular Impact Sounds 108개, 총 149개를 조사했다. 전체 파일 경로·길이·Peak·RMS는 [ClipInventory](DeathAudioEvidence/ClipInventory.txt)에 있다. Angry Barbarian Voice Pack Lite는 프로젝트에서 발견되지 않았다. 외부 다운로드는 하지 않았다.

| 용도 | Assets 기준 경로 | 길이(s) | 원본 Peak | 원본 RMS |
|---|---|---:|---:|---:|
| 적 신음 | NPC or Player/Effort Sounds/04. Effort Grunt (Male).wav | 0.771293 | 0.655548 | 0.064527 |
| 플레이어 사망 | NPC or Player/Effort Sounds/15. Effort Grunt (Male).wav | 1.418571 | 0.654511 | 0.111204 |
| 적 바닥 충돌 | RegularImpactsSFX/ImpactPunchBag01/SFX_impactpunchbag04.wav | 1.129161 | 0.421112 | 0.052521 |

짧은 남성 비언어 신음과 둔탁한 충격 계열이라는 메타데이터를 기준으로 선정했다. 기존 탄환 피격의 punchbag02/03과 다른 파일이다. 직접 청취하지 않았으므로 자연스러운 사망 음색이라고 확정하지 않는다. 원본 파일은 편집하지 않았다.

## B. 추가·수정 파일

- 추가: `Assets/Scripts/CharacterDeathAudio.cs` 및 Unity `.meta`.
- 수정: `Assets/Prefabs/Player.prefab`, `Assets/Prefabs/BasicRangedEnemy.prefab`.
- 재현 도구: `AgentScripts/DeathAudioSetup.cs`, `DeathContactProbe.cs`, `DeathAudioVerification.cs`, `DeathAudioFinalChecks.cs`.
- 증거: `DeathAudioEvidence/`의 목록, 접촉 프레임 CSV, 검사 결과, 출력 측정, 화면 캡처. 검증 스크립트는 Assets 밖에 있으며 제품 빌드에 들어가지 않는다.

전용 컴포넌트가 실제 `EnemyHealth.died` / `PlayerHealth.died`를 구독한다. 적에는 신음·충돌용 자식 AudioSource 2개, 플레이어에는 음성용 자식 AudioSource 1개를 추가했다. 새 AudioListener나 AudioManager는 없다. Clip·Volume·거리·접촉 진행률은 Inspector에서 교체 가능하다.

## C. 적 사망 신음

PASS: 실제 HP 0에서 1회, 사망 애니메이션 시작과 같은 프레임, 추가 피해 및 구독 재활성화 후 중복 없음, 7기 독립/동시 재생, 재시작 후 재생. AI의 실제 Dead 상태와 NavMeshAgent·Collider 중단을 확인했다. AI 컴포넌트 자체를 새로 끄는 변경은 하지 않았다. 애니메이터가 종료되어도 신음 꼬리는 유지된다.

Volume 0.65, Spatial Blend 1, Linear rolloff 2–20m, Loop/Play On Awake Off. 단일 사망 혼합 출력 Peak 0.595215, 제한기 최소 Gain 1. 음성 Source PCM Peak 0.592908. 3D 독립 검사 2/10/19/21m 출력 Peak는 0.600636 / 0.333687 / 0.033369 / 0으로 감소했다.

## D. 적 바닥 충돌음

PASS: 사망당 1회, 접촉 전 미재생, 시체 유지 중 반복 없음, 실제 Hips의 수평 위치를 바닥 높이에 투영해 재생, 7기 동시 사망 및 재시작, 애니메이션 조기 취소 시 지연 충돌음 없음. 총알 충돌 이벤트와 별도인 `CharacterDeathAudio.bodyContact`에서 재생한다.

Volume 0.45, Spatial Blend 1, Linear rolloff 2–20m, Loop/Play On Awake Off. 전체 충돌 구간 Source PCM Peak 0.270629, 측정창 RMS 0.025797. 애니메이터 정지 후에도 충돌 잔향이 재생됐다. 거리 검사는 신음 경로로 수행했으며 충돌 Source의 동일 거리 설정은 확인했다.

## E. 플레이어 사망음

PASS: 실제 사망 프레임 1회, 추가 피해 중복 없음, GAME OVER 진입 후 0.8초 시점에도 재생 지속, 재시작 중 이전 Source 제거, 재사망 시 정상. Volume 0.75, Spatial Blend 0, Loop/Play On Awake Off.

Source PCM Peak 0.487949, 혼합 출력 Peak 0.487430, 제한기 최소 Gain 1. 새 음성은 기존 리스너·최종 출력 제한기를 통과한다.

## F. 사망 애니메이션 동기화

`HumanM@Death02` 길이 0.666667초, 기존 접촉 이벤트 없음. 실제 Play Mode에서 몸통 mesh 정점 2,420개의 이동을 BakeMesh로 추적했다. 몸통 첫 접촉은 약 0.204–0.207초였으며 이를 근거로 진행률 0.31을 사용했다. 원본 FBX와 기존 애니메이션 코드/속도는 변경하지 않았다.

최종 실행: 충돌 요청은 사망 후 0.206923초, 별도 측정한 몸통 접촉보다 3.379ms 뒤, 몸통 최저점 0.002m, 설정한 충돌 위치 오차 0m. 이전 실행에서도 0.207540초 / 5.328ms 뒤였다. 이는 프레임별 재생 요청 동기화이며, 스피커에서 들리는 음향의 시작 지연을 측정한 값은 아니다. 현재 캐릭터·클립·평평한 스테이지에 대한 보정이며 모델/애니메이션 교체 시 재측정해야 한다.

## G. 출력 제한기·혼합 출력

기존 ceiling 0.89 / lookahead 5ms / release 80ms 유지. 단일 AudioListener 유지.

| Play Mode 조건 | 제한 전 Peak | 제한 후 Peak | 최소 Gain | 상한 초과 샘플 |
|---|---:|---:|---:|---:|
| 적 7기 동시 사망·치명타 피격 | 3.580133 | 0.89 | 0.248594 | 0 |
| 위 조건 + 소총 5발/초 + 권총 7기 | 3.610959 | 0.89 | 0.246472 | 0 |

혼합 스트레스는 기존 총기 Clip/Volume/Gain을 사용하는 임시 Source의 실제 시점 재생과 실제 Health 피해/사망을 결합했다. AI의 일제 사격 전술을 새로 구현하거나 변경한 검사는 아니다. 사망 음원 가상화 0, 사망/충돌 요청 누락 0. PCM 제한 후 1.0 초과도 0.

첫 스트레스 도구는 미래 소총 음원 5개를 예약하여 기존 real voice 32개 예산을 미리 점유했고 사망 음원 1개 가상화로 FAIL이었다. 해당 결과는 `InitialScheduledStressChecks.txt`에 보존했다. 실제 방식처럼 소총 Source 1개에 0.2초 간격 PlayOneShot을 호출하도록 검증 도구만 수정한 재검사에서 PASS했다. 제품 오디오 예산·우선순위는 바꾸지 않았다.

동시 사망의 제한기 순간 감쇠는 약 -12.2dB까지 발생한다. 최종 출력 포화는 방지했으나 사망음의 청감상 가청성이 충분한지는 미검증이다. 물리 출력 장치의 별도 증폭/클리핑까지 검증한 것은 아니다.

## H. Play Mode PASS / FAIL / 미검증

- 최종 집중 자동 검사 35개 PASS, 최종 FAIL 0. `Checks.txt` 30개 + `FinalChecks.txt` 5개(DONE 제외).
- 실제 피해·사망 이벤트, 중복 방지, 7기 사망, 시체 유지, 음성 잔향, 충돌 위치/시점, PCM, 재시작, 재사망, 목표 개방 검증.
- 같은 프레임 목표 진입 요청과 플레이어 사망 시 GAME OVER 우선 처리 PASS.
- GAME OVER와 STAGE CLEAR 중 7기 사망음/충돌음 지속 및 자연 종료 PASS.
- 컴파일 상태 up_to_date, 실패 없음. 마지막 Unity Console ground truth 오류 0 / 경고 0, 신규 NullReferenceException 관측 없음. 도구의 누적 과거 버퍼 카운터와 현재 Console 상태를 구분했다.
- Game View에서 STAGE CLEAR 화면 확인. 캡처만으로 음향 품질을 PASS 처리하지 않았다.
- 종료 시 Play Mode 해제, sceneDirty false.

직접 청취, 자연스러움, 음성과 애니메이션의 주관적 조화, 충돌음 타격감, 총성 속 가청성은 모두 미검증이다. 기존 총기·발소리 전체 청취 회귀는 반복하지 않았다.

## I. 기존 시스템 충돌 여부

기존 스크립트 67개의 작업 전후 SHA-256 일치(변경 0). 사망/피해/AI/StageManager/HUD/총기/파티클/발소리/출력 제한기 코드를 수정하지 않았다. 기존 사망 애니메이션, 시체 유지, 권총 장착 참조와 사망 후 발소리 중단 확인.

소총 Volume 0.60, 권총 0.75, 플레이어 피격 Gain 0.90599495, 적 피격 Gain 1.4433732 유지. 재장전·벽·바닥·발소리 설정도 기존 값을 유지했다. 이번 프리팹 변경은 전용 사망 컴포넌트와 자식 Source 추가다.

## J. 남은 청각적 품질 문제

현재 음성은 Effort Grunt 후보이므로 실제 플레이에서 사망 신음으로 자연스러운지 사용자 청취가 필요하다. 7개의 동일 음성이 같은 시점에 겹치면 합성 레벨이 커져 제한기 감쇠가 증가한다. 출력 상한은 유지되지만 소리의 구분감·밀도는 청취 전 확정할 수 없다. 기존 피격 가청성 문제나 사운드 밸런스는 이번 범위에서 변경하지 않았다.
