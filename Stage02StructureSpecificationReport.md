# Stage02 구조물 전체 규격 및 Blender FBX 비교 보고서

조사일: 2026-12-19 (Asia/Seoul)  
프로젝트: `C:\Users\82109\AllKill` / Unity 6000.4.1f1  
작업 범위: **읽기 전용 조사와 본 보고서 작성만**.

결론: 출입구 측벽은 기존 `AllKill_Wall_4x4x1.fbx` **19개 + 2m 보완 모듈 3개**로 채울 수 있다. 새 문틀 3종을 통째로 만드는 것보다 **2×4×1m 보완 FBX 한 종류**를 기존 일반 벽에서 파생하는 편이 효율적이다. 기둥은 두 규격, 안내 데스크/책상/파티션은 각각 한 규격으로 수정이 필요하다. **보안 장비 상자는 씬에 없으므로 목표 규격을 확정하거나 제작할 필요가 없다.**

## A. 조사 대상과 측정 기준

- 씬: `C:\Users\82109\AllKill\Assets\Scenes\Stage02.unity`
- FBX 검색 루트: `C:\Users\82109\AllKill\Assets\Art\Stage02\Models`, 하위 폴더 포함
- 출입구 측벽, 기둥, 안내 데스크, 사무용 책상, 파티션, 보안 장비 상자와 추가 구조물을 조사했다.
- FBX **16개**를 현재 Unity에 임포트된 메시로 측정했다. 파일명 숫자를 치수로 사용하지 않았다.
- 중복 계산을 제외한 기존 Primitive 구조물/표시물 **32개**: 출입구 측벽 6 + 기둥 5 + 안내 데스크 1 + 책상 4 + 파티션 1 + 기타 차폐/엄폐물 4 + 기존 바닥 Cube 4 + 일반 벽 Cube 5 + 출구 표시/비콘 2.
- 별도 시각 FBX: 바닥 150 + 일반 벽 54 = **204개**. 따라서 구조물 계층의 MeshFilter 오브젝트는 **총 236개**다. 비활성 목표 비콘 및 Renderer가 꺼진 원본 Cube도 포함했다.
- 추가로 메시 없는 탈출 트리거 1개, PlayerSpawn 1개, EnemySpawn 마커 10개를 확인했다. 캐릭터/무기는 구조물 수에서 제외했다.
- 보안 장비 상자 **0개**. 보안 콘솔/게이트/CCTV/화분/천장 패널/천장 조명/벽 표지판 FBX는 있지만 대응 배치 구조물은 없다.
- 위 구조물 루트 밖의 카메라·조명·Volume·CombatHUD·오디오 루트에서 별도 구조물 MeshFilter는 발견되지 않았다.

**단위와 축:** 모든 비교는 Unity 기준 **X(너비) × Y(높이) × Z(깊이), m**다. 방향을 바꿀 때는 별도로 설명한다. 특히 기둥 파일의 높이는 Y=3m이므로 `0.8×3×0.8`로 적는다.

**계산:** 메시 정점에 localToWorldMatrix를 적용해 월드 AABB(min/max)를 구했고, 로컬 mesh.bounds도 별도 기록했다. Collider는 실제 Collider.bounds와 BoxCollider의 local center/size를 대조했다. Transform Scale만 보고 크기를 추정하지 않았다. 회전 모델의 로컬 메시 축 치수와 Unity 축으로 변환된 치수를 구분했다. 소수 셋째 자리 반올림이며 약 10⁻⁶m의 수치 오차는 0으로 표시한다.

바닥 기준 Y=0은 현재 바닥 Collider 상면과 적용된 바닥 FBX 상면에서 확인했다. 하단 높이는 메시 world minY−0이다. 실제 셰이더 변형/애니메이션은 이번 구조물 조사 대상에 없으며, Game View 외형·Play Mode는 새로 검증하지 않았다.

현재 Stage02가 이미 열려 있고 isDirty=false, Play Mode 종료 상태였다. 씬 로드/저장, 임포트 강제 갱신, 오브젝트 생성/이동, AssetDatabase.Refresh, NavMesh 재생성은 하지 않았다.

## B. 구조물별 규격

### B-1. 종류별 요약

|구조물|구역|개수|실제 월드 크기 X×Y×Z|Collider 월드 크기|기존 피벗|
|---|---|---:|---|---|---|
|출입구 측벽|A↔B, B↔C, C↔D|6개 / 통로 3곳|4×4×1, 22×4×1, 1×4×28, 1×4×4, 18×4×1, 6×4×1|각 메시 크기와 동일|중앙|
|로비/복도 기둥|A 2개, C 1개|3|1.5×4×1.5|동일|중앙|
|중앙 홀 기둥|D|2|2×4×2|동일|중앙|
|안내 데스크|A|1|7×1.7×2|동일|중앙|
|사무용 책상|B|4|4×1.6×2, 모두 동일|동일|중앙|
|사무실 파티션|B|1|1×2.5×7; 길이 방향은 월드 Z|동일|중앙|
|보안 장비 상자|없음|0|자료 없음 — 미배치|없음|해당 없음|
|EntryScreen 진입 차폐벽|A|1|1×3.2×8|동일|중앙|
|SidePassageCover 측면 엄폐물|C|1|4×1.6×1|동일|중앙|
|HallCoverWest/East 홀 엄폐물|D|2|5×1.8×2, 모두 동일|동일|중앙|
|기존 바닥 Cube|A/B/C/D|4|각 30×1×20|동일|중앙|
|일반 벽 Cube|경계 4 + C 1|5|아래 개별 목록 참조|동일|중앙|
|ExitFloorMark|E|1|6×0.05×4|없음|중앙|
|Goal ready beacon|E|1|0.8×0.3×0.8|없음|중앙|

기둥 5개는 총 2규격이며, 책상 4개는 크기 차이가 없다. HallCover 2개도 크기가 같다. **HallCover/SidePassageCover를 보안 장비 상자로 재분류하지 않았다.** 현재 이름·형상·기존 제작 구조상 일반 엄폐물이다.

### B-2. 모든 기존 구조물의 Transform과 실제 경계

P/R/S는 각 오브젝트 Transform 값이다. 이 표의 원본 Primitive는 **local Position=world Position, local Rotation=world Rotation, local Scale=lossyScale**이다. 부모인 Facility/구역/Collision_PrimitiveBlockout/Boundary/Decoration 그룹들의 월드 P/R=(0,0,0), S=(1,1,1)을 실제 확인했다. 단, 비콘은 아래 예외다.

|번호|구역|오브젝트 이름·동명이인 식별|월드 Position|월드 Rotation(°)|Transform Scale|메시 월드 AABB 크기|Collider 월드 크기|바닥 대비 하단 Y|
|---|---|---|---|---|---|---|---|---|
|1|E|Goal ready beacon|(25, 3.5, -17)|(0, 0, 0)|0.8×0.15×0.8|0.8×0.3×0.8|없음|3.35|
|2|A|Floor|(-15, -0.5, -10)|(0, 0, 0)|30×1×20|30×1×20|30×1×20|-1|
|3|A|ReceptionDesk|(-17, 0.85, -11)|(0, 0, 0)|7×1.7×2|7×1.7×2|7×1.7×2|0|
|4|A|EntryScreen|(-9, 1.6, -13)|(0, 0, 0)|1×3.2×8|1×3.2×8|1×3.2×8|0|
|5|A|LobbyPillar [sibling 3]|(-25, 2, -6)|(0, 0, 0)|1.5×4×1.5|1.5×4×1.5|1.5×4×1.5|0|
|6|A|LobbyPillar [sibling 4]|(-5, 2, -6)|(0, 0, 0)|1.5×4×1.5|1.5×4×1.5|1.5×4×1.5|0|
|7|B|Floor|(-15, -0.5, 10)|(0, 0, 0)|30×1×20|30×1×20|30×1×20|-1|
|8|B|OfficeDesk [sibling 1]|(-19, 0.8, 5)|(0, 0, 0)|4×1.6×2|4×1.6×2|4×1.6×2|0|
|9|B|OfficeDesk [sibling 2]|(-19, 0.8, 15)|(0, 0, 0)|4×1.6×2|4×1.6×2|4×1.6×2|0|
|10|B|OfficeDesk [sibling 3]|(-9, 0.8, 5)|(0, 0, 0)|4×1.6×2|4×1.6×2|4×1.6×2|0|
|11|B|OfficeDesk [sibling 4]|(-9, 0.8, 15)|(0, 0, 0)|4×1.6×2|4×1.6×2|4×1.6×2|0|
|12|B|OfficePartition|(-14, 1.25, 10)|(0, 0, 0)|1×2.5×7|1×2.5×7|1×2.5×7|0|
|13|C|Floor|(15, -0.5, 10)|(0, 0, 0)|30×1×20|30×1×20|30×1×20|-1|
|14|C|CorridorWall|(12, 2, 6)|(0, 0, 0)|16×4×1|16×4×1|16×4×1|0|
|15|C|CorridorPillar|(13, 2, 16)|(0, 0, 0)|1.5×4×1.5|1.5×4×1.5|1.5×4×1.5|0|
|16|C|SidePassageCover|(10, 0.8, 2.7)|(0, 0, 0)|4×1.6×1|4×1.6×1|4×1.6×1|0|
|17|D|Floor|(15, -0.5, -10)|(0, 0, 0)|30×1×20|30×1×20|30×1×20|-1|
|18|D|HallPillar [sibling 1]|(7, 2, -6)|(0, 0, 0)|2×4×2|2×4×2|2×4×2|0|
|19|D|HallPillar [sibling 2]|(20, 2, -6)|(0, 0, 0)|2×4×2|2×4×2|2×4×2|0|
|20|D|HallCoverWest|(8, 0.9, -13)|(0, 0, 0)|5×1.8×2|5×1.8×2|5×1.8×2|0|
|21|D|HallCoverEast|(21, 0.9, -11)|(0, 0, 0)|5×1.8×2|5×1.8×2|5×1.8×2|0|
|22|경계|West|(-30, 2, 0)|(0, 0, 0)|1×4×40|1×4×40|1×4×40|0|
|23|경계|East|(30, 2, 0)|(0, 0, 0)|1×4×40|1×4×40|1×4×40|0|
|24|경계|North|(0, 2, 20)|(0, 0, 0)|60×4×1|60×4×1|60×4×1|0|
|25|경계|South|(0, 2, -20)|(0, 0, 0)|60×4×1|60×4×1|60×4×1|0|
|26|경계|AB_West|(-28, 2, 0)|(0, 0, 0)|4×4×1|4×4×1|4×4×1|0|
|27|경계|AB_East|(-11, 2, 0)|(0, 0, 0)|22×4×1|22×4×1|22×4×1|0|
|28|경계|CentralDivider_South|(0, 2, -6)|(0, 0, 0)|1×4×28|1×4×28|1×4×28|0|
|29|경계|CentralDivider_North|(0, 2, 18)|(0, 0, 0)|1×4×4|1×4×4|1×4×4|0|
|30|경계|CD_West|(9, 2, 0)|(0, 0, 0)|18×4×1|18×4×1|18×4×1|0|
|31|경계|CD_East|(27, 2, 0)|(0, 0, 0)|6×4×1|6×4×1|6×4×1|0|
|32|E|ExitFloorMark|(25, 0.025, -17)|(0, 0, 0)|6×0.05×4|6×0.05×4|없음|0|

**공통 로컬 메시·Collider·피벗:**

- 비콘을 제외한 위 표의 31개는 Cube 메시다. Mesh 로컬 center=(0,0,0), **로컬 메시 크기=(1,1,1)**. 피벗은 시각 박스 중앙이다.
- 그중 ExitFloorMark를 제외한 **30개는 BoxCollider 1개씩**, local center=(0,0,0), local size=(1,1,1), enabled=true, isTrigger=false, layer=0(Default)다. 위 Collider 월드 크기는 실제 Collider.bounds이며 이 경우만 Scale과 우연히 일치한다.
- 비콘은 Cylinder 로컬 메시 크기=(1,2,1), local center≈0. Scale=(0.8,0.15,0.8)이지만 월드 높이는 **0.3m**다. 이 사례처럼 Scale을 실제 크기로 대체하면 틀린다.
- 비콘 localPosition=(0,2.5,0), 부모 Stage02_ExitTrigger의 월드 P=(25,1,-17), R=0, S=1이므로 비콘 월드 P=(25,3.5,-17). 현재 비활성 상태이며 Collider는 없다.
- 바닥 Cube 4개의 하단 Y=-1은 의도된 바닥 두께다. 다른 물리 구조물 26개는 모두 하단 Y=0이다. 출구 바닥 표시는 Y=0~0.05이며 비콘은 Y=3.35~3.65에 떠 있는 표시물이다.
- Floor 4개와 일반 벽 5개의 원본 Renderer는 꺼져 있다. 위 표는 **기존 충돌 기준 원본 메시의 계산 크기**이며 새 시각 FBX 크기는 B-5에서 별도로 확인한다.
- 비콘을 제외한 31개 원본 구조물은 active=true. 같은 이름이 여러 개 있으므로 번호·위치·sibling index(0부터 시작)를 함께 사용한다.

**Hierarchy 전체 경로:**

|번호|정확한 Hierarchy 경로|
|---|---|
|1|`Stage02_Progression/Stage02_ExitTrigger/Goal ready beacon`|
|2|`Stage02_Facility_60x40/A_Lobby/Collision_PrimitiveBlockout/Floor`|
|3|`Stage02_Facility_60x40/A_Lobby/Collision_PrimitiveBlockout/ReceptionDesk`|
|4|`Stage02_Facility_60x40/A_Lobby/Collision_PrimitiveBlockout/EntryScreen`|
|5|`Stage02_Facility_60x40/A_Lobby/Collision_PrimitiveBlockout/LobbyPillar`|
|6|`Stage02_Facility_60x40/A_Lobby/Collision_PrimitiveBlockout/LobbyPillar`|
|7|`Stage02_Facility_60x40/B_Office/Collision_PrimitiveBlockout/Floor`|
|8|`Stage02_Facility_60x40/B_Office/Collision_PrimitiveBlockout/OfficeDesk`|
|9|`Stage02_Facility_60x40/B_Office/Collision_PrimitiveBlockout/OfficeDesk`|
|10|`Stage02_Facility_60x40/B_Office/Collision_PrimitiveBlockout/OfficeDesk`|
|11|`Stage02_Facility_60x40/B_Office/Collision_PrimitiveBlockout/OfficeDesk`|
|12|`Stage02_Facility_60x40/B_Office/Collision_PrimitiveBlockout/OfficePartition`|
|13|`Stage02_Facility_60x40/C_SecurityCorridor/Collision_PrimitiveBlockout/Floor`|
|14|`Stage02_Facility_60x40/C_SecurityCorridor/Collision_PrimitiveBlockout/CorridorWall`|
|15|`Stage02_Facility_60x40/C_SecurityCorridor/Collision_PrimitiveBlockout/CorridorPillar`|
|16|`Stage02_Facility_60x40/C_SecurityCorridor/Collision_PrimitiveBlockout/SidePassageCover`|
|17|`Stage02_Facility_60x40/D_CentralHall/Collision_PrimitiveBlockout/Floor`|
|18|`Stage02_Facility_60x40/D_CentralHall/Collision_PrimitiveBlockout/HallPillar`|
|19|`Stage02_Facility_60x40/D_CentralHall/Collision_PrimitiveBlockout/HallPillar`|
|20|`Stage02_Facility_60x40/D_CentralHall/Collision_PrimitiveBlockout/HallCoverWest`|
|21|`Stage02_Facility_60x40/D_CentralHall/Collision_PrimitiveBlockout/HallCoverEast`|
|22|`Stage02_Facility_60x40/Boundary_Collision/West`|
|23|`Stage02_Facility_60x40/Boundary_Collision/East`|
|24|`Stage02_Facility_60x40/Boundary_Collision/North`|
|25|`Stage02_Facility_60x40/Boundary_Collision/South`|
|26|`Stage02_Facility_60x40/Boundary_Collision/AB_West`|
|27|`Stage02_Facility_60x40/Boundary_Collision/AB_East`|
|28|`Stage02_Facility_60x40/Boundary_Collision/CentralDivider_South`|
|29|`Stage02_Facility_60x40/Boundary_Collision/CentralDivider_North`|
|30|`Stage02_Facility_60x40/Boundary_Collision/CD_West`|
|31|`Stage02_Facility_60x40/Boundary_Collision/CD_East`|
|32|`Stage02_Facility_60x40/E_Exit/Decoration_VisualOnly/ExitFloorMark`|

### B-3. 출입구별 규격과 재사용 계획

|연결|통로 중심 X/Y/Z|양쪽 내측 경계|정확한 폭|주변 높이/두께|상부 구조|
|---|---|---|---:|---|---|
|A→B|(-24,0,0)|X=-26~-22, Z=0|4m|4m / 1m|상부 가로벽 없음|
|B→C|(0,0,12)|Z=8~16, X=0|8m|4m / 1m|상부 가로벽 없음|
|C→D|(21,0,0)|X=18~24, Z=0|6m|4m / 1m|상부 가로벽 없음|

세 출입구는 별도 Door 오브젝트가 아니라 **6개 측벽 사이의 공간**이다. Y=0~4m가 열려 있으며 4m 위에도 천장/상부 벽이 없다. 비캐릭터 Collider 31개(물리 30 + 탈출 트리거 1)를 조회했고 각 통로 중심 위에 상부 고체 Collider가 없음을 확인했다. 아래 모듈 계산은 양쪽 벽의 전체 길이를 그대로 채운다.

|기존 측벽|긴 방향·길이|기존 4×4×1 일반 벽 재사용|필요한 2×4×1 보완 모듈|분류|
|---|---|---:|---:|---|
|AB_West|X, 4m|1|0|ADJUST — 반복/피벗 배치만|
|AB_East|X, 22m|5|1|보완 모듈 MISSING|
|CentralDivider_South|Z, 28m|7|0|ADJUST — Y축 90° 배치|
|CentralDivider_North|Z, 4m|1|0|ADJUST — Y축 90° 배치|
|CD_West|X, 18m|4|1|보완 모듈 MISSING|
|CD_East|X, 6m|1|1|보완 모듈 MISSING|
|합계|82m|**19**|**3**|신규 FBX는 보완형 **한 종류**|

기존 4m 모듈은 높이/두께가 정확히 맞으므로 재사용 가능하다. 2m 잔여 길이를 처리하기 위해 4m 메시를 절반으로 눌러 트림을 변형하거나 겹쳐 배치할 필요가 없다. **2m 보완형 한 종류를 파생 제작**하면 된다. 표는 적용 계획이며 실제 배치하지 않았다.

기존 `AllKill_Wall_Door_4x3.fbx`를 재사용하면 전체 높이 3m·두께 0.24m와 2m 폭/2.39m 높이 개구부가 문제다. 메시 삼각형 교차로 Y=1m의 내측 X=-1/+1, 중앙 상부 하단 Y≈2.390을 재측정했다(Z=0,0.095,0.11의 대표 단면). 이 완성 문틀은 세 통로 모두 **REMODEL**이다. 상부 메시를 추가하면 기존 Collider가 없는 곳에 벽이 보이므로, 우선안은 **상부 없는 측벽 재사용**이다.

### B-4. 엄폐·시야·추가 오브젝트

- OfficeDesk는 바닥부터 Y=1.6m까지 차 있는 BoxCollider다. 적 눈높이 기준 코드가 바닥으로부터 약 1.4m에서 ray를 시작하므로, 책상을 가로지르는 해당 높이의 선은 충돌체에 차단될 수 있다. 모델을 정상적인 낮은 책상/가느다란 다리만으로 만들면, 보이는 빈 공간에서도 기존 Collider가 총알을 막는다.
- ReceptionDesk는 Y=0~1.7m, X=-20.5~-13.5, Z=-12~-10을 차지한다. 3×1.1×1m FBX는 이 체적을 채우지 못한다.
- OfficePartition은 X=-14.5~-13.5, Y=0~2.5, Z=6.5~13.5를 막는다. 회전값은 0이지만 긴 방향은 Z다. 단순히 FBX를 Y축 90° 회전하는 것만으로 길이/높이/두께 부족이 해결되지 않는다.
- 이 구조물의 layer 0은 PlayerWeapon.hitMask와 EnemyStats.obstructionMask(둘 다 -5)에 포함된다. 두 ray 경로는 QueryTriggerInteraction.Ignore를 사용한다. 본 보고서의 사격 차단 역할은 **현재 코드/Collider의 정적 분석**이며 새 Play Mode 사격 검증이 아니다.
- Stage02_ExitTrigger: P=(25,1,-17), R=0, S=1, BoxCollider center=0, local/world size=(6,3,4), isTrigger=true. Y=-0.5~2.5는 탈출 감지 부피이며 고체 구조물이 아니다.
- PlayerSpawn 1개와 EnemySpawn 마커 10개는 Mesh/Collider가 없는 Transform이다. 모델링 대상이 아니다. 적은 A/B/C/D=2/3/3/2, 총 10개를 조회했다.
- Gate/Console/Crate/CCTV/Planter/CeilingPanel/CeilingLight/WallSign 파일의 존재를 이유로 씬에 그 오브젝트가 있다고 판정하지 않았다.

### B-5. 이미 적용된 바닥·일반 벽 상태 확인

**바닥:** `Stage02_Facility_60x40/FloorVisuals_FBX_4mTiles` 아래 150개. 원본 경로는 `AllKill_Floor_4x4.fbx`, Renderer 모두 활성, 새 Collider 0, 월드 scale 모두1. `S02_floor/S02_trim` 연결. 전체 경계 min=(-30,-0.2,-20), max=(30,0,20). 기존 Floor Collider 4개 및 꺼진 Renderer 유지.

개별 타일은 `FloorTile_XX_ZZ`(XX=00~14, ZZ=00~09), 월드 P=(-28+4×XX,0,-18+4×ZZ), R=(270,0,0)°, S=(1,1,1), 월드 크기4×0.2×4m인 반복 규칙으로 구분된다. 부모 그룹은 P/R=0, S=1이다.

**일반 벽:** 기존 5개 아래 `Visual/WallModule_XX`, 총54개, 원본 `AllKill_Wall_4x4x1.fbx`. 기존 Renderer 5개 꺼짐, 기존 Collider 유지, Visual 내 새 Collider 0. Visual 및 각 모듈의 월드 scale=1. 개별 모델 크기는 방향에 따라4×4×1 또는1×4×4m다.

|기존 벽|모듈 수|Visual localPosition|Visual localScale|모듈 worldRotation|모듈 위치 규칙(n=0부터)|
|---|---:|---|---|---|---|
|West|10|(0,-0.5,0)|(1,0.25,0.025)|(270,90,0)|(-30,0,-18+4n)|
|East|10|(0,-0.5,0)|(1,0.25,0.025)|(270,90,0)|(30,0,-18+4n)|
|North|15|(0,-0.5,0)|(1/60,0.25,1)|(270,0,0)|(-28+4n,0,20)|
|South|15|(0,-0.5,0)|(1/60,0.25,1)|(270,0,0)|(-28+4n,0,-20)|
|CorridorWall|4|(0,-0.5,0)|(1/16,0.25,1)|(270,0,0)|(6+4n,0,6)|

Visual의 역스케일(부모 scale의 역수)가 기존 Cube의 비균일 scale을 상쇄한다. 따라서 Visual의 localScale 숫자가 작다고 FBX 자체가 축소된 것으로 판단하면 안 된다. 각 일반 벽 시각 전체 AABB는 B-2의 기존 Collider 크기와 수치 오차 범위에서 일치한다.

NavMeshSurface: `Stage02_Facility_60x40`, collectObjects=Children, useGeometry=PhysicsColliders, overrideVoxelSize=true, voxelSize=0.1, agentTypeID=0, layerMask=-1. 데이터 `Assets/Data/Stage02_NavMesh.asset`. 바닥30 PASS/벽90 PASS는 **이전 보고의 Play Mode 결과**이며 이번에는 수량·참조·경계·설정 유지 여부만 조사했다.

## C. FBX 전체 목록

모든 파일은 현재 폴더 안에 있으며 하위 폴더에서 추가 FBX는 없었다. 아래 크기는 메시 정점을 임포트 root 회전까지 반영한 **Unity 축 기준 실제 크기**다.

|정확한 파일명|실제 크기 X×Y×Z(m)|피벗 위치|머티리얼 상태|
|---|---|---|---|
|AllKill_CCTV.fbx|0.14×0.205×0.35|후면 축: center (0, -0.032, 0.175)|정상: S02_trim, S02_metal, S02_pot, S02_lens|
|AllKill_CeilingLight_1.2x0.6.fbx|1.24×0.073×0.64|상단 중앙|정상: S02_trim, S02_lamp, S02_metal|
|AllKill_CeilingPanel_4x4.fbx|4×0.105×4|하단 근처; minY -0.005|정상: S02_wall, S02_trim|
|AllKill_Floor_4x4.fbx|4×0.2×4|상단 중앙|정상: S02_floor, S02_trim|
|AllKill_InfoDesk_3x1x1.1.fbx|3×1.1×1|하단 중앙|정상: S02_trim, S02_desk, S02_top, S02_fab, S02_accent|
|AllKill_OfficeDesk_1.6x0.8.fbx|1.6×0.75×0.8|하단 중앙|정상: S02_wood, S02_metal, S02_desk, S02_trim|
|AllKill_Partition_2x1.6.fbx|2.05×1.6×0.15|하단 중앙|정상: S02_fab, S02_metal, S02_trim|
|AllKill_Pillar_0.8x3.fbx|0.8×3×0.8|하단 중앙|정상: S02_trim, S02_pillar|
|AllKill_Planter_0.8x1.2.fbx|0.8×1.178×0.922|하단 축; centerZ -0.006|정상: S02_pot, S02_trim, S02_soil, S02_leaf|
|AllKill_SecurityConsole_1.4x0.7.fbx|1.4×1.45×0.72|하단 축; centerZ 0.010|정상: S02_trim, S02_desk, S02_top, S02_fab, S02_screen, S02_metal|
|AllKill_SecurityCrate_1.2x0.8x1.2.fbx|1.265×1.205×0.84|하단 중앙|정상: S02_crate, S02_trim, S02_metal, S02_yellow, S02_accent|
|AllKill_SecurityGate_1.3x0.9.fbx|1.3×2.2×0.9|하단 중앙|정상: S02_trim, S02_metal, S02_top, S02_accent, S02_lamp|
|AllKill_Wall_4x3.fbx|4×3×0.215|하단 중앙|정상: S02_trim, S02_wall|
|AllKill_Wall_4x4x1.fbx|4×4×1|하단 중앙|정상: S02_trim, S02_wall|
|AllKill_Wall_Door_4x3.fbx|4×3×0.24|하단 중앙|정상: S02_trim, S02_wall|
|AllKill_WallSign_1.2x0.4.fbx|1.2×0.4×0.055|후면 중앙|정상: S02_top, S02_fab, S02_lamp, S02_wall|

**공통 import/hierarchy:** 16개 모두 root localPosition=(0,0,0), localRotation=(270,0,0)°, localScale=(1,1,1), Import Scale Factor(globalScale)=1, fileScale=1, useFileScale=true, bakeAxisConversion=false다. 각 FBX는 파일명에서 확장자를 뺀 이름의 **루트 MeshFilter/Renderer 1개**에 메시가 결합돼 있고 별도 하위 MeshFilter는 없다. 머티리얼별 submesh는 아래 표와 같다. FBX 내부 Collider는 모두0이다.

**머티리얼/텍스처:** 모든 슬롯에 Material이 있고 셰이더는 Universal Render Pipeline/Lit. 현재 머티리얼은 각 FBX 에셋 내부 참조다. mainTexture뿐 아니라 전체 texture property를 열거했으며 연결 Texture는 **모두 없음**이다. 누락 슬롯/핑크 셰이더를 발견한 것은 아니지만, 텍스처가 애초에 없는 색상 머티리얼 상태다. 향후 텍스처링 후의 늘어남은 이번 조사로 보장할 수 없다.

로컬 메시에는 Blender 축이 남아 있으므로 보통 (너비,깊이,높이)로 보인다. 임포트 회전이 이를 Unity Y-up으로 바꾼다.

|파일명|원시 Mesh local bounds 크기|Unity 축 bounds 중심(피벗=원점)|정점 수|submesh 수|
|---|---|---|---:|---:|
|AllKill_CCTV.fbx|0.14×0.35×0.205|(0, -0.032, 0.175)|480|4|
|AllKill_CeilingLight_1.2x0.6.fbx|1.24×0.64×0.072|(0, -0.036, 0)|216|3|
|AllKill_CeilingPanel_4x4.fbx|4×4×0.105|(0, 0.047, 0)|240|2|
|AllKill_Floor_4x4.fbx|4×4×0.2|(0, -0.1, 0)|144|2|
|AllKill_InfoDesk_3x1x1.1.fbx|3×1×1.1|(0, 0.55, 0)|504|5|
|AllKill_OfficeDesk_1.6x0.8.fbx|1.6×0.8×0.75|(0, 0.375, 0)|768|4|
|AllKill_Partition_2x1.6.fbx|2.05×0.15×1.6|(0, 0.8, 0)|672|3|
|AllKill_Pillar_0.8x3.fbx|0.8×0.8×3|(0, 1.5, 0)|312|2|
|AllKill_Planter_0.8x1.2.fbx|0.8×0.922×1.178|(0, 0.589, -0.006)|744|4|
|AllKill_SecurityConsole_1.4x0.7.fbx|1.4×0.72×1.45|(0, 0.725, 0.01)|720|6|
|AllKill_SecurityCrate_1.2x0.8x1.2.fbx|1.265×0.84×1.205|(0, 0.603, 0)|600|5|
|AllKill_SecurityGate_1.3x0.9.fbx|1.3×0.9×2.2|(0, 1.1, 0)|504|5|
|AllKill_Wall_4x3.fbx|4×0.215×3|(0, 1.5, 0)|312|2|
|AllKill_Wall_4x4x1.fbx|4×1×4|(0, 2, 0)|480|2|
|AllKill_Wall_Door_4x3.fbx|4×0.24×3|(0, 1.5, 0)|768|2|
|AllKill_WallSign_1.2x0.4.fbx|1.2×0.055×0.4|(0, 0, 0.028)|216|4|

**전체 파일 경로:**

|파일명|전체 경로|
|---|---|
|AllKill_CCTV.fbx|`C:\Users\82109\AllKill\Assets\Art\Stage02\Models\AllKill_CCTV.fbx`|
|AllKill_CeilingLight_1.2x0.6.fbx|`C:\Users\82109\AllKill\Assets\Art\Stage02\Models\AllKill_CeilingLight_1.2x0.6.fbx`|
|AllKill_CeilingPanel_4x4.fbx|`C:\Users\82109\AllKill\Assets\Art\Stage02\Models\AllKill_CeilingPanel_4x4.fbx`|
|AllKill_Floor_4x4.fbx|`C:\Users\82109\AllKill\Assets\Art\Stage02\Models\AllKill_Floor_4x4.fbx`|
|AllKill_InfoDesk_3x1x1.1.fbx|`C:\Users\82109\AllKill\Assets\Art\Stage02\Models\AllKill_InfoDesk_3x1x1.1.fbx`|
|AllKill_OfficeDesk_1.6x0.8.fbx|`C:\Users\82109\AllKill\Assets\Art\Stage02\Models\AllKill_OfficeDesk_1.6x0.8.fbx`|
|AllKill_Partition_2x1.6.fbx|`C:\Users\82109\AllKill\Assets\Art\Stage02\Models\AllKill_Partition_2x1.6.fbx`|
|AllKill_Pillar_0.8x3.fbx|`C:\Users\82109\AllKill\Assets\Art\Stage02\Models\AllKill_Pillar_0.8x3.fbx`|
|AllKill_Planter_0.8x1.2.fbx|`C:\Users\82109\AllKill\Assets\Art\Stage02\Models\AllKill_Planter_0.8x1.2.fbx`|
|AllKill_SecurityConsole_1.4x0.7.fbx|`C:\Users\82109\AllKill\Assets\Art\Stage02\Models\AllKill_SecurityConsole_1.4x0.7.fbx`|
|AllKill_SecurityCrate_1.2x0.8x1.2.fbx|`C:\Users\82109\AllKill\Assets\Art\Stage02\Models\AllKill_SecurityCrate_1.2x0.8x1.2.fbx`|
|AllKill_SecurityGate_1.3x0.9.fbx|`C:\Users\82109\AllKill\Assets\Art\Stage02\Models\AllKill_SecurityGate_1.3x0.9.fbx`|
|AllKill_Wall_4x3.fbx|`C:\Users\82109\AllKill\Assets\Art\Stage02\Models\AllKill_Wall_4x3.fbx`|
|AllKill_Wall_4x4x1.fbx|`C:\Users\82109\AllKill\Assets\Art\Stage02\Models\AllKill_Wall_4x4x1.fbx`|
|AllKill_Wall_Door_4x3.fbx|`C:\Users\82109\AllKill\Assets\Art\Stage02\Models\AllKill_Wall_Door_4x3.fbx`|
|AllKill_WallSign_1.2x0.4.fbx|`C:\Users\82109\AllKill\Assets\Art\Stage02\Models\AllKill_WallSign_1.2x0.4.fbx`|

CCTV 피벗은 bounds 중심이 아니며 뒷면 축 부근이다. CeilingPanel 하단의 -0.005m는 피벗보다 메시가 조금 내려가는 실제 값이다. Crate의 돌출 트림으로 실제 전체 폭/높이/깊이는 파일명보다 크다. 이 돌출부를 제외한 몸통 크기를 전체 크기로 쓰지 않았다.

## D. 기존 구조물과 FBX 비교

PASS/ADJUST는 **특정 배치 대상에 대한 판정**이다. 파일이 있다는 이유만으로 범용 PASS를 부여하지 않았다. 미배치 구조물은 요청된 네 등급에 억지로 넣지 않고 “미배치·판정 보류”로 표시한다. MISSING은 배치할 대상은 있는데 대응 모델이 없다는 뜻이다.

|구조물|기존 월드 규격 X×Y×Z|FBX 실제 규격 X×Y×Z|개수|주요 차이|판정|
|---|---|---|---:|---|---|
|출입구 완성 문틀|폭4/8/6의 상부 개방 통로, 측벽높이4/두께1|Wall_Door 4×3×0.24, 개구2×2.39|통로3 / 측벽6|높이-1, 두께-0.76, 개구폭 부족2/6/4, 상부 가로면 추가|**REMODEL** — 이 문틀 사용안|
|출입구 측벽 재사용 구간|높이4/두께1, 길이4/22/28/4/18/6|Wall_4x4x1 모듈|6벽 중19개 모듈 분량|길이 정수 구간 일치, 회전/반복/피벗 배치 필요|**ADJUST** — 4m 정수 구간|
|출입구 잔여 측벽|각 2×4×1|대응 2m FBX 없음|3개 분량|4m를 반으로 압축할 필요 없이 보완형 파생 제작 권장|**MISSING**|
|A/C 기둥|1.5×4×1.5|0.8×3×0.8|3|부족0.7×1×0.7; 필요배율1.875/1.333/1.875|**REMODEL**|
|D 기둥|2×4×2|0.8×3×0.8|2|부족1.2×1×1.2; 필요배율2.5/1.333/2.5|**REMODEL**|
|안내 데스크|7×1.7×2|3×1.1×1|1|부족4×0.6×1; 배율2.333/1.545/2|**REMODEL**|
|사무용 책상|4×1.6×2|1.6×0.75×0.8|4|부족2.4×0.85×1.2; 배율2.5/2.133/2.5|**REMODEL**|
|파티션|1×2.5×7|원본2.05×1.6×0.15; Y90° 후0.15×1.6×2.05|1|방향 보정 후에도 깊이/높이/길이 부족0.85/0.9/4.95|**REMODEL**|
|보안 장비 상자|자료 없음 — 미배치|1.265×1.205×0.84|0|비교할 기존 충돌체가 없음|**미배치·판정 보류** — MISSING 아님|
|EntryScreen|1×3.2×8|Wall_4x4x1 2개를Y90° 회전 후 합계1×4×8|1|높이만0.8m 차이; 시각 모듈의 월드Y를0.8배로 보정|**ADJUST, 조건부** — 20% 수직 압축 디자인 허용 여부 미확인|
|SidePassageCover|4×1.6×1|전용 엄폐물 FBX 없음|1|Crate/Desk를 의미만으로 대응시키지 않음|**MISSING**|
|HallCoverWest/East|5×1.8×2|전용 엄폐물 FBX 없음|2|Crate를 약4배 폭으로 늘리는 재사용은 부적합|**MISSING**|
|바닥 표면|60×40m, 표면Y=0|4×0.2×4를150개 반복|150|기존 물리 바닥 두께1m와 시각 두께0.2m는 다르지만 상면 일치|**PASS — 기존 적용 유지**|
|일반 벽|높이4/두께1, 길이16/40/60|4×4×1를54개 반복|5벽|실제 적용된 시각/Collider bounds 일치|**PASS — 기존 적용 유지**|

입구 사소한 배치 보정만으로 완성 문틀이 맞는 것은 아니다. ADJUST는 4m **일반 측벽** 재사용 대안에 붙는 판정이다. EntryScreen의 Y0.8 확대율은 과도한4배 변형과는 다르지만 “디자인이 그대로”라는 뜻은 아니다. 트림 두께 비율을 보존해야 하면 E 표의 별도 변형을 제작한다.

ExitFloorMark/Goal ready beacon은 기존 기능성 Primitive 표시를 유지하는 것이 권장되며, 대응 FBX가 없다고 해서 신규 모델 제작이 필요한 것은 아니다.

## E. Blender 수정·파생 제작 필요 목록

목표는 **트림·손잡이·발판을 포함한 전체 바깥 경계**다. 기존 Collider 밖으로 디자인이 튀어나오면 외형과 충돌이 달라진다. 아래 표는 Unity X/Y/Z 치수이며, Blender 작업축과 Unity 임포트축의 차이에 주의한다.

권장 피벗은 모두 **하단 중앙(0,0,0), 전체 bounds minY=0**, 임포트 후 unit scale이다. 기존 Cube 중앙 피벗을 바꾸지 않고 향후 Visual 자식만 하단에 정렬할 수 있다.

|우선순위|원본 → 권장 파일명|목표 너비 X|목표 높이 Y|목표 깊이 Z|필요 수량|수정할 부분 / 유지할 디자인|
|---|---|---:|---:|---:|---:|---|
|1|Wall_4x4x1 → **AllKill_Wall_2x4x1.fbx**|2|4|1|3|길이 2m 변형과 양끝 마감. 기존 벽의 색상·트림 높이·두께·표면 정렬 유지. 상부 문틀 없음|
|2|Pillar_0.8x3 → **AllKill_Pillar_1.5x4x1.5.fbx**|1.5|4|1.5|3|몸통 단면과 높이 조정, 받침/상부 트림도 전체 경계 안에 배치. 기존 재질·세로 선 디자인 유지|
|2|같은 기둥 원본 → **AllKill_Pillar_2x4x2.fbx**|2|4|2|2|높이 4m 유지, 몸통 단면 확대. 같은 디자인 공유, 발판 돌출 포함|
|3|OfficeDesk_1.6x0.8 → **AllKill_OfficeDesk_4x1.6x2.fbx**|4|1.6|2|4|상판/몸통을 엄폐 높이에 맞춰 재구성. 목재·금속 재질 유지. 고체 Collider에 대응할 전면·측면 막음 권장|
|4|InfoDesk_3x1x1.1 → **AllKill_InfoDesk_7x1.7x2.fbx**|7|1.7|2|1|카운터 폭/깊이/높이 및 전면 패널 조정. 기존 상판·패브릭·액센트 유지. 단순 늘림보다 반복 패널로 확장|
|5|Partition_2x1.6 → **AllKill_Partition_7x2.5x1.fbx**|7|2.5|1|1|막힌 파티션으로 제작. 기존 패브릭·금속 프레임 유지, 발/트림도 두께 1m 이내. 향후 Y90° 회전해 월드 1×2.5×7로 배치|
|선택|파티션 모듈 대안 **AllKill_Partition_1.75x2.5x1.fbx**|1.75|2.5|1|4|4개로 7m 구성. 연결 프레임/발이 겹치거나 틈이 생기지 않게 단면 설계. 통짜안과 둘 다 만들 필요 없음|
|6·선택|일반 벽 파생 **AllKill_Screen_4x3.2x1.fbx**|4|3.2|1|2|EntryScreen의 Unity 수직 20% 압축을 원치 않을 때만 제작. 두 모듈을 Z 방향으로 8m 배치|
|후순위|**AllKill_Cover_4x1.6x1.fbx**|4|1.6|1|1|SidePassageCover용 외형. 기존 재질 팔레트 재사용. 상자/책상으로 용도를 바꾸려면 별도 결정 필요|
|후순위|**AllKill_Cover_5x1.8x2.fbx**|5|1.8|2|2|HallCover용 외형. 고체 엄폐 범위 및 캐릭터 이동·사격 높이 유지|

기둥/안내 데스크/책상/파티션은 기존 FBX 디자인을 버릴 필요가 없다. **원본에서 메시 비율과 막힘 구조를 조정**하는 방식이 권장된다. 기둥은 같은 원본에서 2개 변형으로 내보내고, 책상은 4개 모두 같은 1종을 사용한다.

현재와 동일한 엄폐 판정을 보존하려면 목표 AABB를 맞추는 것뿐 아니라 전면·측면이 실제로 차 있는지도 확인해야 한다. 특히 원본 책상의 다리 구조를 그대로 확대해 빈 공간을 남기면 기존 고체 BoxCollider가 그 빈 공간을 막는다.

**완성 Door FBX 수정은 우선순위에서 제외한다.** 개구폭 4/8/6m와 상부 개방 조건에 맞춘 세 종류의 완성 문틀보다, 기존 4m 측벽 19개와 2m 보완형 3개가 단순하다. 별도의 문틀 디자인이 필요하다는 결정 전에는 고정 폭 문틀 3종을 제작하지 않는 편이 좋다.

**보안 장비 상자의 목표 규격은 자료 없음이다.** 현 모델은 1.265×1.205×0.84m로 보존하고, 실제 배치 대상/Collider가 확정되기 전에는 수정하지 않는다. HallCover를 상자로 만들 것이라는 가정으로 목표 규격을 배정하지 않았다.

## F. 그대로 사용 가능한 모델 — PASS

- **AllKill_Floor_4x4.fbx:** 현재 150개 적용 상태 유지. 상단 중앙 피벗, 표면 Y=0, 단위 스케일과 기존 바닥 상면 정합을 확인했다. 시각 두께 0.2m와 물리 두께 1m의 차이는 기존 설계다.
- **AllKill_Wall_4x4x1.fbx:** 현재 일반 벽 5개/54개 적용 상태 유지. 실제 4×4×1m, 하단 중앙 피벗, 일반 벽 충돌 범위와 정합을 확인했다.
- 이번 미적용 6종에 대해 “현재 FBX를 한 개 놓기만 하면 된다”는 **추가 PASS는 없다.**

이는 기존 적용 상태/치수 정합 판정이다. 이번에 새로운 외형이나 플레이를 검증했다는 뜻은 아니다.

## G. Unity 배치 조정으로 해결 가능한 모델 — ADJUST

1. **4m 일반 벽 재사용:** 출입구 측벽 총 19개 모듈 분량. 길이 방향 반복, B↔C의 Y90° 회전, 하단 피벗 보정 및 부모 Cube 스케일 상쇄로 해결한다. 남는 2m 구간 3개는 보완 모델이 필요하다.
2. **EntryScreen 조건부:** 일반 벽 두 개를 Z 방향으로 배열하고 높이만 0.8배로 보정하면 1×3.2×8m에 맞는다. Collider/NavMesh는 유지할 수 있지만 트림 비율과 외형 수용성은 미확인이다. 디자인 보존이 우선이면 4×3.2×1 변형을 제작한다.
3. 크기가 맞더라도 기존 Cube의 비균일 scale을 그대로 상속하면 안 된다. 현재 일반 벽처럼 Visual의 월드 scale을 관리해야 한다. 이는 향후 배치 지침이며 이번에는 적용하지 않았다.

## H. 추가 제작이 필요한 모델 — MISSING

|대상|현재 부족한 파일|최소 제작 범위|
|---|---|---|
|출입구 측벽 잔여 2m|2×4×1 보완 FBX 없음|일반 벽에서 파생한 1종, 인스턴스 3개|
|SidePassageCover|대응 엄폐물 FBX 없음|4×1.6×1 1종|
|HallCoverWest/East|대응 엄폐물 FBX 없음|5×1.8×2 1종, 인스턴스 2개|

ExitFloorMark/Goal ready beacon은 전용 FBX가 없지만 현재 Primitive 유지가 권장되므로 제작 필수 목록에 넣지 않았다.

**Crate/Console/Gate/CCTV/Planter/Ceiling/WallSign 파일은 존재하므로 MISSING이 아니다.** 씬에 대응 대상이 없어서 적합성 판정이 보류된 것이다. 단순히 비슷하게 생긴 Cube에 모델을 대응시키지 않았다.

## I. 기존 시스템 충돌 가능성 및 보존 확인

- **Collider와 외형:** 현재 기둥/데스크/책상/파티션 FBX를 그대로 넣으면 작은 외형 바깥에서 플레이어·총알·카메라가 충돌할 수 있다. AABB만 맞추고 속이 빈 책상 다리를 사용해도 보이지 않는 충돌 영역이 남는다. 엄폐에 중요한 면의 실제 메시를 함께 설계한다.
- **NavMesh:** 기존 Surface는 PhysicsColliders를 수집한다. 이후 교체에서 Collider를 중복 추가하거나 기존 부피를 넘는 모델을 넣으면 우회 경로와 보이는 공간이 달라진다. 이번에는 설정/데이터를 읽기만 했다.
- **출입구:** 폭 4/8/6m와 상부 개방 상태를 유지해야 한다. 측벽 모델은 기존 입구 내측 경계에서 끝나야 하며 통로 내부로 문턱/트림/가로보를 추가하면 안 된다. 현재 Door 모델은 이 조건을 만족하지 않는다.
- **사격/시야:** Default layer의 고체 BoxCollider가 PlayerWeapon/EnemyAI ray mask에 포함된다. Renderer만 끄면 사격 범위는 그대로지만 작은 FBX를 넣으면 보이지 않는 벽에 맞을 수 있다.
- **탑뷰/숄더뷰:** 현재 카메라 코드에서 숄더뷰는 SphereCast로 충돌을 피하고 탑뷰는 기존 offset으로 배치한다. 구조물 높이/깊이를 바꾸면 가림과 카메라 접근 모습이 달라진다. 기존 부피 유지가 권장된다. 탑뷰 가림, C-1, 피격음 가청성 문제는 이번에 수정하거나 재검증하지 않았다.
- **읽기 전용:** Play Mode에 진입하지 않았고 씬/프리팹/FBX/스크립트/머티리얼/Collider/NavMesh/임포터 설정을 수정하지 않았다. 임시 파일/테스트 스크립트를 만들지 않았으며 신규 결과물은 본 보고서 하나다.
- 시작 Git 상태는 미추적 `.claude/`만 있었다. 이전 대화의 미커밋 상태를 가정하지 않고 현재 상태를 확인했다. 종료 시 tracked diff가 없음을 확인한다.
- Editor는 동일 Stage02, isDirty=false, Play Mode 종료 상태를 유지한다. 이번 수치 판정은 적용 전 비교이며 새로운 Game View/Play Mode PASS를 주장하지 않는다.

## J. 최종 제작 권장 순서

1. **출입구에는 기존 4m 벽을 재사용하고 2m 보완형만 파생 제작한다.** 기존 19개 + 보완 3개로 세 통로의 측벽 82m를 채운다. 상부가 닫힌 Door 모델 3종의 재제작을 피한다.
2. **기둥 원본 하나에서 1.5×4×1.5와 2×4×2 두 변형을 만든다.** 기둥 5개 전체를 해결할 수 있다.
3. **책상 4×1.6×2 한 종류를 먼저 맞춘다.** 4개에 재사용하므로 효과가 크며 실제 엄폐면도 함께 정한다.
4. **안내 데스크 7×1.7×2 한 종류를 맞춘다.** 원본 디자인을 반복 패널로 확장하는 방식이 권장된다.
5. **파티션 7×2.5×1 통짜 또는 1.75×2.5×1 네 모듈 중 하나를 선택한다.** 통짜는 단순하고 모듈은 후속 재사용에 유리하다. 현재 한 개 배치이므로 제작량만 보면 통짜가 우선이다.
6. **EntryScreen은 조건부 배치 조정안을 검토한 후 필요한 경우에만 높이 3.2m 변형을 만든다.**
7. **추가 엄폐물 2종은 후순위로 제작한다.** 기존 머티리얼/패널 디자인을 재활용하되 현재 Collider 크기를 따른다.
8. **보안 장비 상자와 현재 미배치 FBX는 수정하지 않고 보관한다.** 배치 위치·용도·충돌 규격을 정한 후 별도로 비교한다.

Blender 수정 후에는 파일명 대신 Unity에 임포트된 최종 메시 bounds, 하단 Y, 피벗, 트림 돌출을 다시 확인한다. 이번 작업에서는 어떤 모델도 수정하거나 배치하지 않았다.

