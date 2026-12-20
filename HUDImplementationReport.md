# AllKill HUD 개선 결과

최종 판정: PASS (Unity 6000.4.1f1 Editor Play Mode 기준)

## 변경 범위

- `Assets/Scripts/StageHUD.cs`: 다섯 가지 전투 정보만 Canvas + TextMeshPro로 교체.
- `Assets/Scenes/SampleScene.unity`, `Assets/Scenes/Stage02.unity`: `hudFont` 참조 한 줄씩 추가.
- `Assets/UI/HUD/HUD SDF.asset` 및 메타 파일: 기존 OFL 나눔고딕 소스로 생성한 독립 HUD 폰트.
- `Assets/Scripts/HUDPlayVerification.cs` 및 메타 파일: 명시적으로 실행하는 Editor 전용 Play Mode 검사. 씬에는 저장하지 않음.
- `Logs/HUDVerification.txt`, `Screenshots/HUD_*.png`: 검증 증거.

## 표시와 데이터

- 좌상단: 기존 씬별 `stageTitle` (`STAGE 01` / `STAGE 02`).
- 상단 중앙: `StageManager.IsGoalReady`에 따라 `모든 적을 처치하라` / `탈출 지점으로 이동하라`.
- 우상단: `StageManager.RemainingEnemies`를 `ENEMIES 07` 형식으로 표시. 시체 오브젝트의 존재 여부로 계산하지 않음.
- 좌하단: `PlayerHealth.CurrentHealth` / `maxHealth`, 같은 비율의 붉은 HP바.
- 우하단: `PlayerWeapon.Ammo` / `stats.magazineSize`, 실제 `IsReloading`일 때만 `RELOADING`.
- 게임 데이터의 복사본이나 별도의 적 수/목표 판정 시스템을 만들지 않음. 프레임 후반에 실제 데이터를 읽어 갱신.
- 반투명 검정 패널, 붉은 상단 선, 흰색 TMP 텍스트. 기준 1920×1080, Scale With Screen Size, Match 0.5.

## 기존 UI 보호

조사 결과 기존 전투 HUD는 이미 Canvas + Unity UI Text였으며 HP/탄약 IMGUI는 `showHud` 플래그로 숨기고 있었다. 이번에는 해당 표시를 TMP로 교체하고 같은 HP/탄약 표시 플래그만 유지한다. IMGUI 전체를 제거하지 않았다.

기존 조준선, 탑뷰 커서, 재장전 링, 탈출 지점 표시를 유지했다. 결과 화면 생성 코드와 버튼은 변경하지 않았으며 결과 상태에서는 새 `Combat HUD`만 숨긴다.

## 검증

최종 `Logs/HUDVerification.txt`: 55 PASS / 0 FAIL.

- 두 스테이지 각각 HP 100, 탄약 30, 적 7/10과 올바른 스테이지·목표 표시.
- 실제 피해 API를 통한 HP 감소·HP바 감소·HP 0·GAME OVER.
- Input System 시험 장치를 통한 이동, 사격, 탄약 감소·0, R 재장전·완료, 탑뷰/숄더뷰, 기존 조준 UI.
- 실제 EnemyHealth 사망 처리 후 시체 유지와 적 수 감소·전멸 목표 변경.
- 재시작 후 HP·탄약·적 수·HUD 초기화.
- 실제 목표 콜라이더 진입 후 STAGE CLEAR 및 기존 다음 스테이지 버튼을 통한 Stage01→Stage02.
- 두 스테이지의 적 AI 순찰 이동과 NavMesh 연결.
- 기존 구조물 위치로 시험 플레이어를 옮겨 탑뷰 가림 페이드와 숄더뷰 복원을 확인.
- 두 스테이지의 전투/탈출 목표를 1920×1080, 1600×900, 1366×768, 1280×720에서 검사. 화면 경계, TMP 넘침, 패널 간 중첩, 목표 중앙 정렬, 중앙 조준 영역 비침범 확인.
- 결과 화면에서 전투 HUD 숨김, 타이틀에서 StageHUD 부재 확인.

검사는 실제 Play Mode의 자동 입력과 데이터 API를 사용한다. 반복 가능한 HUD 검사를 위해 순찰 확인 이후 적 AI를 시험 인스턴스에서 잠시 정지하고, 피해·전멸 및 목표 지점 이동을 시험 코드로 수행했다. 저장된 게임 씬/로직에는 이 시험 조건을 적용하지 않았다. 장시간 수동 전투나 Windows 독립 실행 빌드는 이번 검증에 포함하지 않았다.

첫 검사에서 입력 간섭으로 발생한 Stage01 시험 실패는 시험 장치 분리 후 해소했다. 검증 코드의 폐기 예정 검색 API 경고 2건은 최신 오버로드로 수정했다. 최종 컴파일 실패 없음, 마지막 실행 Console 오류 0 / 경고 0.

## 변경 보호 확인

- 사전 해시와 비교해 StageHUD 이외의 기존 Scripts 파일 변경 0건.
- MainMenu 씬 해시 동일.
- 두 게임 씬은 HUD 폰트 참조를 제외하면 사전 원본과 동일.
- 기존 `CreateResultPanel` 메서드 내용 동일.
- 일시정지, 사운드 설정, 결과 화면 디자인 등 추가 기능은 구현하지 않음.
