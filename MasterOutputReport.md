# AllKill 오디오 혼합 포화 해결

2026-12-13 KST / Unity 6000.4.1f1 / SampleScene. 기존 단일 AudioListener에 출력 제한기 1개를 추가했다. 사용자 개별 Volume·Gain·AudioClip과 기존 런타임 스크립트 66개는 그대로다.

**최종 Play Mode 출력 17/17 시나리오 PASS, 실제 전투·이동 회귀 35 PASS, 별도 DSP 검사 19 PASS. 총 71 PASS / 0 FAIL.** 변경 전 포화는 재현했고, 변경 후 최종 Unity 디지털 출력은 Peak 0.89 이하, 상한 초과 샘플 0이다. 청취 품질은 미검증이다. Play Mode 종료, sceneDirty=false.

## A. 기존 FAIL 재현

이전 기록은 `FootstepEvidence/AdditionalChecks.txt` 및 `PreclipMix.txt`에 남아 있었다. 당시 소총 1 + 권총 7 + 플레이어 피격 7, 여기에 발소리 8개를 추가한 경우 모두 Listener.GetOutputData Peak 1.0이었다. 원본 PCM 합산 계산에서는 시점에 따라 2.609까지 가능했다.

이번에는 동일 구성/동시 시작 조건을 실제 Play Mode에서 다시 재생했다. 기존 파일과 볼륨을 사용했고, 거리 변수를 제거한 2D 스트레스 조건이다. 현재 에디터의 실제 리샘플링 결과는 이전 오프라인 원본 계산과 조금 다르다.

| 기존 FAIL 조건 | 제한 전 합산 Peak | 기존 최종 Peak | 합산의 ±1 초과 샘플 수 | 제한 후 최종 Peak | 제한 후 초과 샘플 |
|---|---:|---:|---:|---:|---:|
| 소총 + 권총 7 + 플레이어 피격 7 | 2.482679 | 1.000000 | 1,886 | 0.890000 | 0 |
| 위 조건 + 발소리 8 | 2.391930 | 1.000000 | 1,865 | 0.890000 | 0 |

발소리를 더했을 때 피크가 낮아진 것은 특정 시점의 위상 상쇄다. 발소리가 항상 피크를 줄인다는 뜻이 아니다. 별도 확장 조건(적 피격 추가, 발소리 30ms 시차)에서도 합산 2.556343을 0.89 이하로 처리했다.

증거: [기존 조건 A/B](MixOutputEvidence/LegacyFailComparison.csv), [17개 시나리오](MixOutputEvidence/ScenarioOutputs.csv).

## B. 실제 원인과 측정 위치

### 실제 클리핑 확인

기존 `AudioListener.GetOutputData`만으로는 내부 부동소수점 합산이 얼마나 초과했는지 알 수 없었다. 이번에는 Listener의 `OnAudioFilterRead` 입력에서 **최종 제한 이전의 연속 PCM**을, 제한기 출력에서 **처리 후 연속 PCM**을 측정했다. 동시에 기존 GetOutputData로 Unity의 이후 출력도 확인했다.

알려진 1kHz 사인 0.6을 두 번 합산한 교차 검사:

| 항목 | 변경 전 | 변경 후 |
|---|---:|---:|
| Listener 필터 입력 Peak | 1.2 | 1.2 |
| 이후 GetOutputData Peak | 1.0 | 0.89 |
| 2,048샘플 버퍼의 ±1 도달 샘플 | 766 | 0 |
| 동일 값의 최대 평탄 구간 | 9샘플 | 1샘플 |

따라서 이번 환경의 기존 출력은 단순히 미터를 1.0으로 표시하는 문제가 아니라, 파형의 상단/하단이 평탄하게 잘리는 현상이었다. 변경 후 사인 파형은 평탄한 클리핑 구간 없이 크기만 줄었다. [측정 기록](MixOutputEvidence/NativeSine.txt).

최종 확인 범위는 Unity 내부의 디지털 출력까지다. OS 믹서·오디오 장치·DAC·스피커의 아날로그 출력은 측정하지 않았다. GetOutputData 버퍼는 프레임마다 겹칠 수 있어 그 누적 rail 수를 고유 클리핑 샘플 수로 보고하지 않았다. 위 A 표의 초과 샘플 수는 오디오 스레드의 연속 입력에서 센 고유 샘플 수다.

### 중복 Gain·이벤트 조사

- 소총: `AudioSource.volume 0.60 × PlayOneShot gain 0.50`.
- 권총: `0.75 × 0.09`, 그 후 기존 3D 거리 감쇠.
- 플레이어 피격: `0.75 × 0.905994952`, 2D.
- 적 피격: `0.65 × 1.4433732`, 기존 3D 감쇠.
- 캐릭터 피격 Gain은 표면 공통 Gain을 **대체**하며 공통 0.1을 다시 곱하지 않는다.
- 벽/바닥: 각 Volume × 공통 Gain 0.1.
- 발소리: Source Volume 0.45/0.35 × OneShot 기본 1.
- MixerGroup 연결 없음, 기존 Listener Gain 1. 별도 숨은 Mixer 보정 없음.

소총 1.5초 잔향이 0.2초 간격으로 정상 중첩되고, 적 7기의 권총과 실제 피격 요청이 함께 더해지는 것이 원인이다. 실제 승인 발사 수와 총성 요청 수, 실제 HP 감소와 피격 요청 수는 일치했다. 불필요한 중복 이벤트는 확인되지 않았다.

기존 ImpactAudioPool은 64 Source, Unity Real Voices 32 / Virtual Voices 512다. 검증 중 풀 VoiceSteals 0, 결정적 동시 재생 검사에서 재생 중 Source의 가상화 0이었다. 음원을 누락시켜 피크를 낮추지 않았다.

## C. 수정 전후 신호 경로

기존: `AudioClip → Source Volume × OneShot Gain → 기존 공간화/거리 감쇠 → Listener 합산 → Unity 출력 범위 제한 → GetOutputData`

변경: `동일한 기존 경로 → Listener 합산 → MasterOutputLimiter(5ms 선행 분석, 채널 공통 Gain) → Unity 출력 → GetOutputData`

Source 라우팅을 바꾸거나 Weapon/Hit/Footstep용 새 관리자를 만들지 않았다. 모든 소리가 이미 단일 Listener로 합산되므로 그 위치의 최소 동적 제어로 충분했다. AudioMixer 에셋은 추가하지 않았다. 필터는 Unity DSP 체인에서 실행되며 오디오 스레드에서는 Unity 객체 API, 파일 쓰기, 매 샘플 메모리 할당, 잠금을 사용하지 않는다. [Unity OnAudioFilterRead 설명](https://docs.unity3d.com/kr/2022.3/ScriptReference/MonoBehaviour.OnAudioFilterRead.html).

## D. 파일

- 신규 `Assets/Scripts/MasterOutputLimiter.cs` 및 meta: Listener용 제한기와 오디오 스레드 미터.
- 수정 `Assets/Scenes/SampleScene.unity`: 기존 `Gameplay Audio Listener`에 위 컴포넌트 1개만 추가. 기존 씬과 비교해 다른 변경 없음.
- 신규 `AgentScripts/MasterOutputSetup.cs`: 기존 Listener에 중복 없이 구성.
- 검증 도구: `MixTapProbe`, `MasterLimiterDspChecks`, `MasterMixVerification`, `MasterNativeOutputProbe`, `MasterClippedComparison`, `MasterLegacyFailProbe`, `MasterLimiterTuning`, `MasterLiveVerification`, `MasterMovementOutputProbe` (모두 AgentScripts/*.cs, 빌드에 포함하지 않음).
- 증거 `MixOutputEvidence/`, 본 보고서.

기존 런타임 스크립트 66개 해시 동일. Player/Enemy 프리팹, 개별 오디오 컴포넌트, AudioClip, Stats, 이동·AI·전투 코드는 수정하지 않았다. [코드 감사](MixOutputEvidence/CodeAudit.json).

## E. 개별 설정 보존

| 항목 | 변경 전 = 변경 후 |
|---|---:|
| 소총 Volume / Gain | 0.60 / 0.50 |
| 권총 Volume / Gain | 0.75 / 0.09 |
| 플레이어 피격 Volume / Gain | 0.75 / 0.905994952 |
| 적 피격 Volume / Gain | 0.65 / 1.4433732 |
| 플레이어 / 적 발소리 Volume | 0.45 / 0.35 |
| 적 발소리 거리 / 공간화 | 2–15m / 1.0 |
| 재장전 Volume / Gain | 0.70 / 0.50 |
| 벽 / 바닥 Volume, 공통 Gain | 0.45 / 0.40, 0.10 |
| Listener 정적 Gain | 1 |

[저장값 Before](MixOutputEvidence/Before.json), [After](MixOutputEvidence/After.json).

## F. Peak / RMS 비교

17개 동일 조건 전후 표는 [OutputTable.md](MixOutputEvidence/OutputTable.md)에 있다. 결정적 비교는 기존 Clip을 같은 2D 조건과 동일 예약 시점으로 재생했다. 실제 이동/AI 이벤트 검사는 별도로 진행했다.

대표 결과:

| 조건 | 기존 최종 Peak → 변경 후 | 합산 입력 RMS → 제한 후 RMS¹ |
|---|---:|---:|
| 소총 단발 | 0.271065 → 동일 | 0.024312 → 동일 |
| 소총 5Hz | 0.280304 → 동일 | 0.054283 → 동일 |
| 권총 7기 | 0.427808 → 동일 | 약 0.0333 → 동일 수준 |
| 플레이어 피격 | 0.295263 → 동일 | 0.018612 → 동일 |
| 적 피격 | 0.373019 → 동일 | 0.018602 → 동일 |
| 권총 7 + 플레이어 피격 7 | 1.0 → 0.89 | 0.137405 → 0.062550 |
| 소총 + 권총 7 + 양측 피격 + 발소리 | 1.0 → 0.89 | 0.147473 → 0.064783 |

¹ RMS는 약 2.67초의 연속 처리 버퍼 전체 기준(앞뒤 무음 포함), 가중치 없는 선형 RMS다. 입력 RMS는 클리핑 이전 값으로, 이미 잘린 기존 최종 출력 RMS와 같지 않다. 반복 간 DSP 블록 수가 최대 한 블록 달라 RMS에 약 0.4% 수준의 차이가 있을 수 있다. 제한이 동작하지 않은 실행에서는 동일 실행의 inputSquares와 outputSquares가 일치한다.

기존 최종 출력 GetOutputData를 따로 프레임 샘플링한 확장 혼합 비교에서는 RMS 약 **0.10494 → 0.06116**이었다. 이는 포화 순간을 줄인 결과로, 그 순간의 절대 음량은 낮아진다. 모든 소리의 정적 마스터 음량을 계속 낮춘 것은 아니다. [후단 프레임 샘플 비교](MixOutputEvidence/ClippedComparison.csv).

실제 전투에서는 소총 9발, 권총 7발, 플레이어 피격 7회, 적 피격 3회, 플레이어 발소리 7회가 발생한 구간을 검사했다. 입력 Peak **2.569006 → 출력 0.89**, RMS **0.208764 → 0.126222**, 상한 초과 **0**, 풀 음원 교체 **0**이었다. [실제 이벤트 출력](MixOutputEvidence/LiveOutputs.csv).

## G. 동시 재생 판정

단독 9종(소총 단발/연사, 권총 단발/7기, 양측 피격, 플레이어 걷기/달리기, 적 7기 이동)과 혼합 8종을 모두 검사했다. **17/17 PASS**: 출력 Peak ≤0.891, ±1 초과 0, 설정 ceiling 초과 0, 재생 중 Source 가상화 0, 유효 출력 존재.

1kHz 과입력의 flat-top 제거와 돌발 큰 피크/잡음 입력도 검사했다. 단순히 최종 Peak만 낮아진 것을 근거로 판정하지 않았다. 저레벨 신호는 지연을 제외하고 샘플 단위로 bit-identical임을 44.1/48/96kHz 및 1/2/8채널에서 확인했다. 원래 클립의 샘플을 계속 잘라내는 방식이 아니다.

[출력 검사](MixOutputEvidence/MatrixChecks.txt), [DSP 19건](MixOutputEvidence/DspChecks.txt).

## H. 제한기 설정과 선택 근거

- **정적 Master Gain 변경 없음**. Listener Gain 1 유지.
- Linear ceiling **0.89**, 약 **-1.012dBFS**. 요청 초기 목표 -1dBFS에 소량의 수치 여유를 둠.
- Lookahead **5ms** = 48kHz에서 240프레임. 기존 입력/판정/Source 이벤트는 그대로이고 출력 오디오에만 5ms가 추가됨.
- Release **80ms** 시간상수. 매 순간 모든 채널에 같은 Gain을 적용해 스테레오 위치와 같은 순간의 소리 간 비율을 보존.

1/3/5/10ms 선행 분석과 40/80/160ms 복귀를 측정했다. 확장 스트레스 파형에서 1ms의 최대 샘플 간 Gain 변화는 약 0.00497, 3ms 0.00250, 5ms 0.00179, 10ms 0.00104였다. 5ms는 짧은 지연으로 변화를 완화하며, 10ms보다 작은 지연과 적은 RMS 감소를 보였다. Release 80ms는 40ms보다 완만하고 160ms보다 빨리 복귀하는 절충으로 선택했다. 이 선택을 청취 최적값이라고 주장하지 않는다. [튜닝 비교](MixOutputEvidence/Tuning.csv).

실제 과밀 전투의 최저 Gain은 약 **0.346**(약 9.2dB 감소)이었다. 이 감소는 큰 순간 합산 피크에 대한 것이다. 모든 단독 기준음 및 여유 있는 혼합 조건은 Gain 1로 통과했다. 피격음 단독의 RMS/Peak는 그대로다. 피격음만 따로 낮추지 않았다.

출력은 지연 버퍼와 미래 피크의 제한 Gain을 평활화해 만든다. 어떤 입력 샘플이 출력될 때 그 샘플에 필요한 제한 Gain이 평활화 구간 전체에 반영되도록 구성해, 샘플별 hard clamp 없이 ceiling을 지킨다. 급격한 무음 전환/소스 정지 없음. 심한 펌핑이 들리지 않는지는 청취 미검증이다.

## I. 전투·이동 회귀

실제 Play Mode 회귀 **35 PASS**:

- 소총 약 1.02초에 6발(경계 프레임 포함), 발사 수와 총성 요청 수 동일. 연사 잔향 Source 유지.
- 실제 명중 4회, HP 40 감소 및 피격 요청 4회. 처치탄 피격 요청도 유지.
- 권총 실제 사격 시점 간격 **1.00207초**, 7기 각 1회 발사와 플레이어 HP 70 감소/피격 요청 7회 유지.
- 재장전 2초, 네 단계 큐, 탄창 30 복귀 확인.
- 플레이어 실제 걷기 10회, 달리기 11–12회 발소리 재생. 해당 출력은 input/output RMS 동일. 적 7기 모두 이동 발소리 요청 유지.
- 사망 후 발소리 중단, GAME OVER, STAGE CLEAR, 재시작 정상. 재시작 후 Listener/제한기 각각 1개.
- 기존 설정, AI/애니메이션/IK/파티클/HUD/StageManager 코드 변경 없음.

추가 이동 검사 초기에 엄폐물과 Editor 포커스 때문에 충분히 이동하지 못한 실행이 있었다. 이를 출력 실패나 정상 지속 이동으로 간주하지 않고 열린 경로에서 다시 검사했다. 검사 전용 InputSettings 복제본에서 가상 키보드 포커스 제한을 해제한 뒤 **원본 설정으로 복원**했다. 제품 입력 설정 변경 없음. [최종 이동 결과](MixOutputEvidence/MovementOutputs.csv), [회귀 결과](MixOutputEvidence/LiveChecks.txt).

최종 컴파일 오류 **0**, 경고 **0**, 신규 게임 NullReferenceException **0**. 임시 검사 코드의 잘못된 필드 참조는 dry-run 단계에서 수정했다. 검사용 객체·음원은 저장하지 않았고 Play Mode를 종료했다.

## J. 실제 청취 미검증

실제 헤드폰/스피커 청취는 하지 않았다. 펌핑, 음색 변화, 순간 감쇠의 체감, 군중 소리 속 피격음의 구분 가능성은 **미검증**이다. PCM/파형/이벤트 검사 PASS를 청취 PASS로 취급하지 않는다.

## K. 남은 리스크

- 과밀 전투 순간에는 전체 합산 신호의 크기가 줄어든다. 같은 순간의 상대 비율은 보존하지만, 소리별 시간적 겹침이 다르므로 긴 구간의 각 음원 RMS 비율까지 고정되는 것은 아니다.
- Unity 샘플 피크 기준 검증이다. 인터샘플 true-peak 및 OS/장치 후단의 재증폭은 미검증이다.
- 새 씬에 별도의 Listener를 만들 경우 해당 출력 경로에도 구성이 필요하다. 현재 SampleScene 및 재시작 경로는 검증했다.
- 32개 Real Voice 설정 자체는 변경하지 않았다. 이번 지원 시나리오에서는 누락이 없었지만 향후 음원 수가 크게 늘면 별도 음원 예산 검토가 필요하다.
- 기존 피격음의 체감 크기와 발 접지 자연스러움 문제는 이번에 수정하지 않았다.
