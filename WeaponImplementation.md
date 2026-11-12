# AllKill 총기 발사 시스템

## 프로젝트 확인과 연결

작업 전 기존 PlayerMovement, AllKillCameraRig, CameraStats, InputSystem_Actions와 Player.prefab을 확인했다. 1스테이지는 별도 Stage01_Prototype.unity가 아니라 SampleScene.unity 안의 Stage01_Prototype 루트이다. 기존 WeaponStats/총기/체력/피해 시스템은 없었으며 EnemySpawn_*는 시각용 마커였다. 기존 커서 잠금 코드는 없었다.

기존 Player.prefab에 PlayerWeapon, WeaponSocket, 임시 총기 시각물과 Muzzle을 추가했다. 플레이어는 추가 생성하지 않았다. PrototypeRifle.asset을 프리팹에 연결했다. 기존 EnemySpawn_A1/A2/B1의 자식으로 TargetHealth가 달린 TestTarget을 배치했다. 마커와 지형, 기존 카메라 및 이동 데이터는 유지했다.

## 파일

생성: Assets/Scripts/WeaponStats.cs, PlayerWeapon.cs, IDamageable.cs, TargetHealth.cs, WeaponPlayVerification.cs, Assets/Data/PrototypeRifle.asset 및 해당 .meta. WeaponImplementation.md는 구현/검증 보고서이다.

수정: Assets/Scripts/PlayerMovement.cs, Assets/Scripts/AllKillCameraRig.cs, Assets/InputSystem_Actions.inputactions, Assets/Prefabs/Player.prefab, Assets/Scenes/SampleScene.unity.

## 데이터 및 입력

WeaponStats: damage=10, fireRate=5발/초, range=100m, magazineSize=30, reloadTime=2초, automatic=true. 추가로 hitMask, 조준 평면 높이, 총구 겹침 검사 반경, 이펙트 시간/크기를 Inspector에서 수정한다. 별도 예비 탄약 제한은 요구사항에 없어 재장전 시 탄창을 가득 채운다.

기존 PlayerMovement 소유 런타임 InputActionAsset을 공유한다. Attack(좌클릭)을 재사용하고 Reload(R), ReleaseCursor(ESC)를 추가했다. ToggleView(우클릭), RotateView(Q), Point, Look은 기존 액션을 유지한다.

탑뷰는 커서 표시, 숄더뷰는 커서 잠금/숨김이다. ESC/포커스 이탈/Time.timeScale<=0은 사격을 차단하고 커서를 해제한다. 게임으로 돌아오는 첫 좌클릭은 커서 복귀에만 사용하며, 버튼을 놓고 새로 눌러야 사격한다. 커서 해제 중 카메라 회전/전환도 차단한다. 숄더 조준점은 AimHUD 프리팹의 Unity UI로 제공하고 탄약 표시는 기존 IMGUI를 사용한다.

## 조준 및 판정

탑뷰는 커서 Ray, 숄더뷰는 Camera.pixelRect 중앙 Ray로 조준 지점을 구한다. 가장 가까운 비자기 Collider를 사용한다. 대상이 없으면 탑뷰는 플레이어 높이 기준 설정 평면, 교차가 없거나 숄더뷰이면 최대 조준 거리 지점을 사용한다. 최종 사거리 제한은 총구 기준 range이다.

실제 탄환 Ray는 총구에서 조준 지점 방향으로 발사한다. 트리거와 플레이어 자식 Collider는 제외한다. 가장 가까운 충돌 대상만 IDamageable.TakeDamage로 처리한다. 총구가 벽 안에 있거나 몸통에서 총구까지 얇은 벽을 뚫고 나온 경우도 추가로 검사하여 벽 너머에서 탄환이 시작되지 않도록 막는다. hitMask에서 제외한 레이어는 엄폐 판정에도 제외되므로 벽/적 레이어를 포함해야 한다.

카메라 LateUpdate 후 조준을 확정하고 PlayerMovement.RotateForWeapon으로 캐릭터를 한 번만 회전시킨 뒤 사격한다. 탑뷰는 발사하지 않아도 커서를 향하고, 숄더뷰에서는 카메라 수평 방향을 향한다. 회전은 PlayerMovement 한 곳에서 PlayerStats.rotationSpeed를 적용한다. WeaponSocket은 같은 조준점을 향해 총구를 기울여 실제 총구 전방과 탄환 방향을 맞춘다. 시점 변경 프레임에는 사격을 건너뛰고 다음 프레임부터 해당 조준 방식을 사용한다. 사격 중에는 별도 무기 조준 상태를 통해 기존 2.5m/s를 적용하고, 트리거 해제 후 원래 이동 상태로 복귀한다. 시점 전환이나 탑뷰 커서 추적만으로 이동 조준 상태를 켜지 않는다. 기존 SetAiming 상태는 덮어쓰지 않는다.

연사는 double 정밀도의 예정 발사 시간을 발사 간격(1/fireRate)만큼 누적한다. 프레임 사이의 나머지 시간을 버리지 않고, 낮은 fps에서 필요한 발사 횟수를 탄약 한도 안에서 처리한다. 입력 해제/차단 후에는 밀린 사격을 재생하지 않는다. 반자동은 WasPressedThisFrame으로 새 누름당 1회만 처리한다.

## 효과와 확장

기본 Light 총구 섬광, Collider 없는 짧은 Sphere 피격 표시, Debug.DrawLine, 발사/명중/피해 로그를 제공한다. 이펙트 시간/크기를 0으로 설정해도 판정과 피해는 작동한다. PlayerWeapon.debugLogging과 TargetHealth.debugLogging으로 로그를 끌 수 있다. Scene 뷰 Gizmos에서 디버그 선을 확인한다.

Inspector UnityEvent: firingStarted, firingStopped, reloadStarted, reloadCompleted, ammoDepleted. 개별 발사는 C# ShotFired(ShotRecord) 이벤트로 제공하며 총구/방향/명중점/Collider/예정 시간을 전달한다. 애니메이션 에셋이나 기존 캐릭터 모델은 교체하지 않았다. TargetHealth는 체력/피해/사망 이벤트만 제공하며 AI 및 사망 연출은 구현하지 않는다.

## 검증

WeaponPlayVerification은 에디터 전용 컴포넌트이며 저장된 프리팹/씬에 부착하지 않는다. 기본 데이터로 새 Play Mode에 들어간 뒤 임시 GameObject에 붙이면 가상 Input System 장치를 통해 검증하고 Logs/WeaponVerification.txt를 쓴다. 테스트 동안 플레이어/임시 표적은 별도 공간으로 이동하며, WeaponStats는 복제본으로 테스트한다. 영구 데이터는 바꾸지 않는다. 포커스가 Unity Game 뷰에 있어야 한다.

최신 통합 구현 및 검증 결과는 IntegratedAimImplementation.md와 Logs/IntegratedAimVerification.txt를 참조한다. 이전 WeaponVerification.txt는 앞선 작업의 검증 기록이며 최신 통합 검증 결과가 아니다.

## 직접 확인할 사항

- 실제 마우스의 숄더뷰 커서 잠금, ESC 해제/재획득 감각과 HUD 가독성.
- 임시 총기/섬광/명중 표시의 배치와 크기. 아트/사운드/반동/탄퍼짐/탄피/애니메이션은 범위에 포함하지 않았다.
- 모든 실제 적의 IDamageable 연결, 자식 히트박스 및 벽/엄폐 레이어의 hitMask 포함 여부.
- 빌드 환경과 실제 맵 모서리/총구의 엄폐 충돌 체감. 빌드 실행은 별도 검증이 필요하다.
