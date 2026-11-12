# AllKill 플레이어 이동

## 기존 구성 확인

- Unity 6000.4.1f1 / Input System 1.19.0, activeInputHandler=1.
- 기존 Player/Move(WASD, 방향키 등), Player/Sprint(왼쪽 Shift 등) 액션 재사용. 오른쪽 Shift 바인딩 추가.
- 기존 게임플레이 이동, 플레이어 프리팹, PlayerStats, Rigidbody 플레이어, 무기/사격, 시점 전환 스크립트 없음.
- 1스테이지는 Assets/Scenes/SampleScene.unity의 Stage01_Prototype. 기존 지형과 생성기는 유지.

## 생성 및 연결

- Assets/Scripts/PlayerStats.cs: 이동 수치 데이터.
- Assets/Scripts/PlayerMovement.cs: CharacterController 이동 및 독립적인 SetAiming(bool).
- Assets/Scripts/AllKillCameraRig.cs: 기존 Main Camera에 연결. 기본 탑뷰, 우클릭 토글, 탑뷰 Q 커서 방향 Yaw 회전. 숄더뷰 마우스 수평 회전.
- Assets/Scripts/CameraStats.cs 및 Assets/Data/CameraStats.asset: 카메라 오프셋, 초기 Yaw, Q 회전 시간(기본 0.3초), 숄더 Pitch, 마우스 감도. Main Camera에 에셋 연결.
- Assets/Scripts/CameraQPlayVerification.cs: Q 회전 및 이동/조준/발사 Ray 연동을 실제 Play Mode에서 확인하는 에디터 전용 임시 검증 컴포넌트.
- Assets/Scripts/MovementPlayVerification.cs: UNITY_EDITOR에서만 컴파일되는 명시 실행용 통합 검증 컴포넌트. 저장된 씬/프리팹에는 연결하지 않음.
- Assets/Data/PlayerStats.asset: 걷기 4, 달리기 6.5, 조준 2.5m/s, 가감속 각각 0.1초, 회전 720도/초, 중력 -20m/s², canJump=false.
- Assets/Prefabs/Player.prefab: PlayerStats/InputActionAsset 연결, CharacterController + 시각용 Capsule. Rigidbody 없음.
- SampleScene: PlayerSpawn 위치에 단일 Player 프리팹 인스턴스, 카메라/이동 참조 연결. 씬 밖 프리팹 인스턴스도 Camera.main에서 카메라 참조를 찾음.
- Unity가 생성한 .meta 및 폴더 메타 파일 포함.

## 이동 규칙

스칼라 수평 속도를 현재 속도에서 새 목표 속도까지 지정 시간 동안 선형 보간한다. 방향 입력은 길이를 1 이하로 제한한다. 카메라 pitch는 이동 속도에 영향을 주지 않으며, 이동 및 조준 방향은 현재 카메라 Yaw를 따른다. 무입력 감속은 마지막 이동 방향을 유지한다.

Q는 탑뷰에서 누른 순간에만 플레이어 높이의 수평 평면에 커서 Ray를 투영하여 플레이어→커서 방향을 계산한다. 해당 방향의 절대 Yaw로 최단 각도 경로를 SmoothStep 보간한다. 높이/거리/Pitch와 플레이어 중심 추적은 유지한다. Q를 누르고 있거나 놓아도 목표를 다시 계산하지 않으며, 새 누름에서만 갱신한다. 플레이어 바로 위의 커서나 평면과 교차하지 않는 Ray는 무시한다. 회전 시간은 CameraStats.topRotationTime에서 변경하며 0이면 즉시 회전한다. 숄더뷰에서는 Q를 무시한다. 시점 토글 시 진행 중인 Q 회전을 취소하고 현재 보이는 Yaw를 이어받는다. 커서 좌표로 시야 중심을 옮기던 pan/maxPanDistance는 제거했다.

중력은 수평 보간과 분리된다. 접지 중에는 수직 속도를 0으로 유지하고, 하향 밀착은 별도의 거리 제한 스냅(SphereCast로 stepOffset/skinWidth 이내 지면 확인 시에만 이동)으로 처리한다. 따라서 모서리에서 걸어 나가면 낙하가 정지 상태에서 시작되며 프레임레이트와 무관하다. 충돌 이후 수직 속도를 초기화한다.

속도 보간은 목표 변화 시 (|목표-현재|/지정 시간) 속도율로 선형 이동한다. 같은 방향으로 목표가 연속 변하는 아날로그 입력은 속도율을 재시작하지 않아 지정 시간을 넘기지 않는다.

카메라 입력(우클릭 시점 전환, Q 회전, 커서 위치, 숄더뷰 회전)은 Player 맵의 ToggleView/RotateView/Point/Look 액션을 사용한다. PlayerMovement가 소유한 입력 인스턴스를 AllKillCameraRig.BindInputs로 전달한다. 점프 동작은 구현하지 않고 Jump 액션도 활성화하지 않는다. canJump를 변경해도 이 컨트롤러는 점프하지 않는다.

무기 시스템은 PlayerMovement.SetAiming(true/false)를 호출한다. 조준은 카메라 토글이나 우클릭 홀드에 연결하지 않는다. 조준 중 Shift는 무시되며, 해제 시 현재 Shift 상태에 따른 속도로 보간한다. 무기 발사 방향에는 AllKillCameraRig.GetFireRay(screenPosition)를 두 시점 모두에서 사용할 수 있다. 기존 무기가 없어 실제 발사/피해 기능은 이번 이동 구현에 포함하지 않았다.

## 실제 검증

Unity Editor Play Mode에서 가상 Input System Keyboard/Mouse를 사용해 실제 Update/CharacterController 이동 측정. 최초 이동 구현 결과: Logs/MovementVerification.txt (14개 통과). 아래 최초 측정 중 기존 Q 이동 검사는 정정된 요구사항으로 대체되었다.

- 걷기 실제 변위 4.000m/s, 대각선 달리기 실제 변위 6.500m/s.
- 조준 시 Shift 무시 2.500m/s, 조준 해제 및 Shift 해제 후 4.000m/s.
- 가속 0.1007초, 감속 0.1001초 (프레임 단위 오차 허용).
- Inspector 데이터 변경 반영, 정지 Shift, Space 점프 없음.
- 프레임 회전량 720×deltaTime, 공중 중력 -20.000m/s².
- 우클릭 탑뷰→숄더뷰→탑뷰, 숄더뷰 이동. 최초 Q 방향 유지 검사는 아래 새 회전 검사로 대체.
- 탑뷰 발사 Ray 유효성. 무기 발사 자체를 검증한 것은 아님.

검증 후 Play Mode 종료. 테스트용 입력 장치/오브젝트는 씬에 저장하지 않음.

Q 수정 후 실제 Play Mode 검증: Logs/CameraQVerification.txt (14개 통과). 커서로 계산한 90도 목표, 중간 보간, Q 홀드 중 커서 이동 시 목표 유지, 높이/거리/Pitch 유지, Q 해제 후 방향 유지, 플레이어 중심 추적, 두 번째 Q의 180도 목표 갱신, 숄더뷰 Q 차단, 시점 토글 시 방향 유지, 회전 후 W 실제 이동 4.000m/s, 조준 방향과 속도 2.5m/s, 양 시점 발사 Ray, PlayerStats 수치 유지를 확인했다. 실제 무기 발사/피해는 무기 시스템 부재로 미검증이다.

## 추가 확인

- 실제 마우스로 카메라 구도와 조준 스트레이프 체감 확인.
- 경사면, 계단, 모서리, 지면 이탈/착지의 밀착 정도와 controller slopeLimit/stepOffset 조정.
- 30/60/120fps 환경의 반복 측정. 구현에 deltaTime을 적용했으나 이 프레임레이트별 실측은 미실행.
- 무기 구현 후 두 시점의 실제 발사 및 SetAiming 상태 연결 확인.

검증 재실행: 기본 PlayerStats 값을 유지한 SampleScene의 Play Mode에서 임시 GameObject에 MovementPlayVerification을 추가하고 Logs/MovementVerification.txt 확인. 테스트 도중 저장하지 말 것.

Q 검증 재실행은 별도 새 Play Mode에서 CameraQPlayVerification을 임시 GameObject에 추가한다. 실행 중 기본 CameraStats(초기 Yaw 0, 회전 시간 0.3초)와 PlayerStats를 사용한다. 검증 컴포넌트는 저장된 씬/프리팹에 연결하지 않는다.
