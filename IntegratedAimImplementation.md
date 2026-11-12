# AllKill 통합 조준·사격 구현

## 기존 프로젝트 확인

- Unity 6000.4.1f1, Input System 1.19.0, Unity UI 2.0.0 사용. Cinemachine은 설치/사용하지 않음.
- 기존 PlayerMovement, AllKillCameraRig, PlayerWeapon, IDamageable, TargetHealth, 세 Stats 에셋과 기존 Player 프리팹을 확장.
- Stage01_Prototype은 Assets/Scenes/SampleScene.unity 내부 루트. 지형/표적/플레이어를 중복 생성하지 않음.
- 공유 InputActionAsset의 Attack/Reload/ToggleView/RotateView/Look/Point/ReleaseCursor를 유지. 조작키 변경 없음.

## 생성 파일

- Assets/Scripts/AimReticleUI.cs
- Assets/Scripts/IntegratedAimPlayVerification.cs (UNITY_EDITOR 전용, 저장된 씬/프리팹에 미부착)
- Assets/Prefabs/AimHUD.prefab
- 해당 .meta 및 본 보고서

## 수정 파일

- Assets/Scripts/AllKillCameraRig.cs, CameraStats.cs
- Assets/Scripts/PlayerMovement.cs, PlayerWeapon.cs, WeaponStats.cs
- Assets/Data/CameraStats.asset, PrototypeRifle.asset
- Assets/Prefabs/Player.prefab (기존 WeaponSocket을 aimPivot으로 연결)
- Assets/Scenes/SampleScene.unity (CombatHUD 인스턴스/카메라 참조, nearClipPlane=0.1)
- WeaponImplementation.md

PlayerStats.cs 및 PlayerStats.asset의 확정 수치는 변경하지 않았다. 기존 InputSystem_Actions.inputactions도 이번 작업에서는 변경하지 않았다.

## 동작 및 소유권

탑뷰는 마우스 위치에서 카메라 Ray로 목표를 계산하고, 발사 여부와 무관하게 캐릭터가 목표의 수평 방향을 향한다. 마우스 이동만으로 카메라는 회전하지 않는다. 기존 Q의 단발 목표 캡처/최단 Yaw 보간/플레이어 중심 추적/거리와 Pitch 유지 동작은 유지했다.

숄더뷰는 Look의 x/y를 감도에 곱해 카메라 Yaw/Pitch에 적용한다. CameraStats의 mouseSensitivity=0.12, shoulderMinPitch=-45, shoulderMaxPitch=65가 적용되며 초기 Pitch는 기존 12도다. 커서는 숨겨 잠그며 화면 중앙 Ray로 목표를 구한다. 캐릭터는 수평 카메라 방향을, 총기는 입체 목표 지점을 향한다.

실행 순서는 카메라 LateUpdate(-200) → 무기 LateUpdate(-100)의 목표 확정 → PlayerMovement.RotateForWeapon의 캐릭터 회전 → WeaponSocket 조준 → 총구 Raycast이다. 캐릭터 회전은 PlayerMovement에서만 적용한다. 무기가 회전을 소유하는 동안 이동 Update의 회전은 건너뛴다. 그래서 두 회전이 같은 프레임에 720도/초 제한을 두 번 적용하지 않는다.

총구는 기존 WeaponSocket/Muzzle을 사용한다. 같은 목표를 향해 WeaponSocket의 회전을 맞추므로 숄더뷰 상하 조준에서도 총구 전방과 실제 탄환 방향이 일치한다. 향후 실제 무기/리깅의 조준 피벗을 PlayerWeapon.aimPivot에 연결할 수 있다.

조준 회전과 이동 조준 상태는 분리된다. 상시 커서 추적이나 시점 변경만으로 걷기/달리기를 제한하지 않는다. 발사 중에는 기존 조준 이동 2.5m/s가 적용된다. PlayerStats는 걷기4, 달리기6.5, 조준2.5m/s, 가감속0.1초, 회전720도/초, 중력-20m/s², 점프없음을 유지한다.

우클릭 토글 프레임은 Look 델타와 사격을 건너뛰어 커서 잠금에 따른 순간 방향 변경이나 이전 커서 위치 발사를 방지한다. 연사 홀드는 다음 프레임부터 이어간다. ESC/포커스 이탈/일시정지 사격 차단은 기존 동작을 유지한다.

## 충돌 및 타깃 정책

CameraStats.collisionMask/collisionRadius(0.2)/collisionPadding(0.03)을 사용하는 SphereCast로 머리 높이 피벗부터 숄더 카메라 위치까지 확인한다. Near Clip Plane을 둘러싸는 크기도 고려해 벽 앞에서 카메라 거리를 줄이고, 벽이 사라지면 원래 거리로 복귀한다. 플레이어 자식 Collider와 Trigger는 제외한다. 벽 때문에 카메라가 플레이어 시각물 가까이 들어오면 해당 시각물만 일시적으로 숨겨 내부 메시가 화면을 가리는 것을 방지하고 복구한다.

WeaponStats.aimMask는 카메라 조준 선택, hitMask는 실제 탄환/엄폐 판정이다. 기본은 Ignore Raycast 레이어와 Trigger, 플레이어 자신의 Collider를 제외한 모든 충돌체다. 벽/바닥은 기본적으로 유효한 조준 표면이며 관통해서 적을 선택하지 않는다. 장식 레이어는 Aim Mask에서 제외할 수 있다. 해당 레이어가 Hit Mask에 포함되어 있으면 탄환은 여전히 막힌다. 대상이 없으면 기존 조준 평면/최대 거리 대체 지점을 사용한다.

총구 Raycast의 첫 충돌 대상에만 기존 IDamageable/TargetHealth로 피해를 준다. 기존 총구 내부/몸통에서 총구까지의 엄폐 검사도 유지했다. 적 HP와 발사·피해 디버그 로그, Scene Ray를 그대로 사용할 수 있다.

WeaponStats 기존 값 유지: damage10, fireRate5발/초, range100m, magazineSize30, reloadTime2초, automatic=true.

## UI 연결

씬 CombatHUD는 AimHUD.prefab 인스턴스이며 AimReticleUI.cameraRig가 Main Camera의 기존 AllKillCameraRig를 참조한다. Canvas는 Screen Space Overlay, CanvasScaler는 1920×1080 기준 Scale With Screen Size다. 흰색 Image 2개로 십자선을 표시하고 중앙 앵커를 사용한다. 카메라 viewport가 달라져도 해당 화면 중앙에 맞춘다.

숄더뷰에서만 표시하며 탑뷰/커서 해제 중에는 숨긴다. CanvasGroup.blocksRaycasts=false, interactable=false, 각 Image.raycastTarget=false이며 GraphicRaycaster를 추가하지 않아 마우스 입력을 가로채지 않는다. 색·길이·굵기·확장값은 AimReticleUI에서 바꿀 수 있다. 기존 IMGUI 십자선은 제거했다.

## 검증 방법과 범위

새 Play Mode에서 임시 GameObject에 IntegratedAimPlayVerification을 추가하여 가상 Input System Keyboard/Mouse 입력으로 실제 Update/LateUpdate, CharacterController, Physics, UI를 검증한다. 테스트는 Unity Game 뷰 포커스를 요구하며 포커스 차단 조건을 우회하지 않는다. 별도 테스트 공간과 복제 WeaponStats를 사용하고 영구 에셋을 바꾸지 않는다. 결과는 Logs/IntegratedAimVerification.txt이다.

실제 Play Mode 통합 항목: 탑뷰 무입력 커서 회전, 커서/UI 상태, 마우스 이동만으로 카메라 회전 없음, 걷기4/달리기6.5, 탑뷰 3회 발사/피해/탄약/0.2초 간격, 재장전 중 차단 및 2초 후 보충, Q 이후 명중, 조준 제외 레이어의 엄폐 차단, 우클릭 전환/커서 잠금, Unity UI 중앙/입력 비차단, 숄더 마우스 Yaw/Pitch 및 상하 제한, 중앙 명중/피해와 총구 시작점, 총구 전방 일치, 카메라 벽 충돌 및 거리 복구, viewport 변경에 따른 UI 추적, 숄더 Q 비활성, 사격 스트레이프2.5/회전, 탑뷰 복귀 UI 상태, 전환 프레임 사격 없음, 회전 제한 및 PlayerStats 유지.

최종 코드와 WeaponSocket 참조 연결 상태로 다시 실행한 결과 총 30개 PASS, 0개 FAIL이었다. 걷기 실제 변위4.000m/s, 탑뷰 3발 후 HP70/탄약27, 숄더뷰 중앙 명중 후 HP90을 확인했다. 중간 재실행 중 포커스 이탈로 입력이 차단된 실행은 성공으로 집계하지 않았고, Unity Game 뷰 포커스를 복구한 뒤 새 Play Mode에서 전체를 재실행했다. 검증 후 Play Mode를 종료했다. 임시 검증 오브젝트/입력 장치/복제 Stats는 저장된 씬이나 프리팹에 남기지 않았다.

십자선의 실제 Game 뷰 렌더를 Logs/IntegratedAim_Shoulder.png로 캡처해 중앙 흰색 십자선 표시를 시각 확인했다.

## 남은 직접 확인

- 실제 마우스 감각, 고감도와 모서리 지형의 카메라 충돌 체감, 복잡한 오목 Collider/지형의 시작 겹침 사례.
- 여러 실제 해상도에서의 플레이. 중앙 앵커/CanvasScaler와 viewport 변경은 검증했으나 해상도별 반복 플레이는 실행하지 않았다.
- 실제 무기 모델/애니메이션/AI 연결과 아트 조정. 현재 기존 임시 총기/TargetHealth를 사용한다.
- 독립 실행 빌드 검증은 미실행. 반동·탄퍼짐·사운드·애니메이션 에셋 제작은 이번 통합 범위에 포함하지 않았다.
