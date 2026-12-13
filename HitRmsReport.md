# AllKill 캐릭터 피격음 RMS 조정 결과

2026-12-13 KST. 실제 Unity Play Mode 실행 및 종료 완료. 캐릭터 Gain은 측정값으로 변경했다. 전투 검사 **30 PASS / 2 FAIL**. 혼합 포화는 최종 설정에서 해결되지 않았다. 실제 청취는 미검증이다.

## A. 소총 기준 RMS

동일한 1.5초 구간(소총 클립 길이), 스테레오 전체 샘플을 사용했다. 짧은 피격 클립의 나머지 구간은 무음으로 계산했다. 클립마다 다른 길이로 RMS를 계산하는 오류를 피하기 위한 기준이다. 주파수 가중치 없는 선형 RMS이며 체감 음량/LUFS를 뜻하지 않는다.

- 소총: `Assets/FreeWeaponSFX_v1.1/AssaultRifle/Gunshots/sfx_wpn_ar_gunshot_01.wav`, 1.5초, 44100Hz stereo.
- 원본 PCM RMS **0.110760551**, Peak **0.9071655**.
- Volume **0.60**, 기존 Gain **0.50**, Mixer 없음, Listener Gain **1**.
- 적용 출력 계산 RMS **0.033228166**. 목표 RMS = 기준 × 0.75 = **0.024921125**.
- 실제 Play Mode에서 동일한 임시 2D AudioSource로 3회 측정한 평균 RMS **0.032364520**, Peak **0.271065**.

실제 출력 측정은 AudioSource.GetOutputData의 프레임별 2048샘플 버퍼를 수집했다. 프레임 간 중복/누락 때문에 정확한 오프라인 적분과 약간 차이가 있으므로 Gain은 원본 PCM 전체 샘플에 기반해 산출하고 실제 출력으로 교차 확인했다. 측정용 Source는 Volume/Gain 외 설정이 같고 pitch 1, 거리 감쇠 없음, Mixer 없음이었다. 측정 Source는 제거했다.

## B. 플레이어 피격 RMS 및 비율

- `Assets/RegularImpactsSFX/ImpactPunchBag01/SFX_impactpunchbag02.wav`, 0.913039초, 44100Hz stereo.
- 동일 1.5초 기준 원본 RMS **0.036675884**, Peak **0.43460083**.
- Volume **0.75 유지**, Gain **0.905994952**.
- 계산 출력 RMS **0.024921124**, 소총의 **75.00%**; 계산 Peak **0.2953096**.
- 실제 재생 평균 RMS **0.024593492**, 측정 소총의 **75.99%**; Peak **0.2952634**.
- 실제 플레이어 피격 재생도 기존 2D 설정을 유지한다.

## C. 적 피격 RMS 및 비율

- `Assets/RegularImpactsSFX/ImpactPunchBag01/SFX_impactpunchbag03.wav`, 0.653787초, 44100Hz stereo.
- 동일 1.5초 기준 원본 RMS **0.026562911**, Peak **0.398162842**.
- Volume **0.65 유지**, Gain **1.4433732**.
- 계산 출력 RMS **0.024921126**, 소총의 **75.00%**; 계산 Peak **0.3735534**.
- 실제 동일 2D 조건 평균 RMS **0.024280180**, 측정 소총의 **75.02%**; Peak **0.3730193**.
- 실제 전투에서는 기존 3D Linear 감쇠 2–20m가 적용된다. 거리와 공간화에 따라 출력이 달라지므로 모든 거리에서 소총의 75%라는 뜻은 아니다.

## D. Gain 변경 전후 및 파일

| 대상 | Volume 유지 | Gain 전 → 후 |
|---|---:|---:|
| 플레이어 피격 | 0.75 | 0.4 → **0.905994952** |
| 적 피격 | 0.65 | 0.4 → **1.4433732** |

계산식: `Gain = 소총 기준 RMS × 0.75 / (피격 원본 RMS × 기존 Volume)`.

- `Assets/Prefabs/Player.prefab`, `Assets/Prefabs/BasicRangedEnemy.prefab`: 피격 Gain만 변경.
- `Assets/Scripts/DamageImpactAudio.cs`: 캐릭터 Gain 인스펙터 범위 0–4로 확장. 기존 이벤트/피해 로직 유지.
- `Assets/Scripts/ImpactAudioPool.cs`: 캐릭터 override Gain만 0–4 허용. 표면 기본 Gain 경로는 기존 0–1 clamp 유지. Gain 중복 적용 없음.
- `AgentScripts/ImpactAudioSetup.cs`: 재설정 시에도 측정 Gain을 유지.
- 새 검증 도구: `HitRmsCalibration.cs`, `HitRmsOutputProbe.cs`, `HitRmsCombatVerification.cs`, `HitRmsHeadroomProbe.cs` (모두 AgentScripts 아래, 빌드/씬에 포함하지 않음).
- 원시 증거: [HitRmsEvidence](HitRmsEvidence/Calibration.txt), [실제 RMS](HitRmsEvidence/RenderedRms.txt), [전투 검사](HitRmsEvidence/CombatChecks.txt).

## E. 혼합 Peak 및 포화

| 실제 Play Mode 조건 | Peak | 결과 |
|---|---:|---|
| 소총 단발 + 적 피격 1회 | 0.596929 | PASS |
| 소총 5발/초 + 적 연속 피격 | 0.602776 | PASS |
| 권총 1기 + 플레이어 피격 | 0.295263 | PASS |
| 권총 7기만, 피격음 제외 | 0.520034 | PASS |
| 권총 7기 + 플레이어 피격 7회 | **1.000000** | **FAIL** |
| 소총 + 권총 7기 + 플레이어 피격 | **1.000000** | **FAIL** |

기존에 더해진 피격음들이 동시에 합산되는 경우 출력 상한에 도달한다. 원래도 포화된 조건에서는 1.0에 잘린 값만으로 초과량이 얼마나 늘었는지는 판단할 수 없다.

최종 출력 관리 가능성도 실제 검사했다. 임시 `AudioListener.volume=0.25`에서 마지막 혼합 조건 Peak는 **0.612269**로 포화가 없었다. 모든 소리에 동일한 감쇠를 적용하므로 상대 비율은 유지하지만 소총·권총·재장전·벽·바닥의 실제 출력까지 줄어든다. 다른 출력 유지 조건을 위해 이 전역 감쇠는 제품 설정에 저장하지 않았고 **Listener=1로 복원**했다. 새 Mixer/AudioManager/리미터는 만들지 않았다. 따라서 **최종 상태의 혼합 포화 방지는 FAIL**이다.

## F. Play Mode 결과

전투 검사 **30 PASS / 2 FAIL**(DONE 표식 제외). 동일 조건 RMS 목표는 별도 출력 검사에서 PASS.

- 기존 소총 출력, 5Hz 이벤트 및 잔향 유지.
- 권총 출력 및 3D 감쇠 유지, 막힌 총구에서 미재생.
- 실제 HP 감소당 피격 요청 1회, 실제 소총 연속 명중, 처치탄, 사망 후 추가 피격 미재생 PASS.
- GAME OVER 이후 추가 피격 차단, 재시작 시 Gain 보존 및 피격 요청 1회 PASS.
- 벽·바닥 출력 비교 동일, 재장전 4단계 및 출력 유지 PASS.
- 최종 Unity Console 기준 컴파일 오류 **0**, 경고 **0**, 신규 NullReferenceException **0**. 임시 검증 코드에서 나온 obsolete/미사용 필드 경고는 수정 후 dry-run diagnostics=[]로 확인했다.
- Play Mode 종료, sceneDirty=false, Listener Gain=1.

## G. 기존 시스템 변경 여부

소총 Volume 0.60/Gain 0.50, 권총 Volume 0.75/Gain 0.09, 재장전 Volume 0.70 유지. 벽 Volume 0.45, 바닥 0.40, 표면 Gain 0.10 유지. 오디오 클립 교체 없음. Mixer 연결 없음.

전체 런타임 스크립트 해시 비교에서 위 두 피격 오디오 스크립트만 변경됐다. 사격 판정·피해·속도·재장전·AI·애니메이션·파티클·HUD·StageManager 코드 변경 없음. 씬 저장 변경 없음.

## H. 실제 청취 미검증

실제 스피커/헤드폰 청취는 하지 않았다. 총성이 겹칠 때 피격음을 귀로 구분할 수 있는지, 체감 75%인지, 음색/잔향/왜곡 품질은 **미검증**이다. RMS 비율 및 재생 이벤트 PASS를 청취 PASS로 취급하지 않았다.
