# Stage02 일반 벽 FBX 적용 사전 조사 — 적용 보류

2026-12-13 / Unity 6000.4.1f1

## A–B. 식별한 모델

일반 벽: `Assets/Art/Stage02/Models/AllKill_Wall_4x3.fbx`.

같은 폴더를 재귀 검색하여 출입구 벽 `AllKill_Wall_Door_4x3.fbx`, 장식 표지판 `AllKill_WallSign_1.2x0.4.fbx`도 확인했다. 일반 벽과 혼용하지 않았다.

- 실제 Unity Renderer bounds: X 길이 4m, Y 높이 3m, Z 두께 0.215m.
- 피벗: 하단 중앙. bounds 중심 (0,1.5,0), 바닥 Y=0.
- 임포트 root 위치 (0,0,0), 회전 (270,0,0)°, scale (1,1,1).
- ModelImporter globalScale=1, fileScale=1. 임포터 설정 변경 없음.
- MeshFilter/Renderer 1개, 정점 312개, submesh 2개.
- 머티리얼 `S02_trim`, `S02_wall` 연결 정상. 두 셰이더 모두 Universal Render Pipeline/Lit.
- 모든 조사된 texture property에 연결된 텍스처 없음. 머티리얼/원본 FBX 수정 없음.
- FBX 내 Collider 0개.

## C. 교체 대상 분류 및 수량

**실제 교체 수: 0개.** 아래는 씬의 실제 이름과 구조를 조사한 보수적 분류다. 일반 벽 후보는 외벽 4개와 보안 복도 벽 1개, 총 5개다.

모든 표의 회전은 (0,0,0)°. 크기는 Transform의 월드 scale과 같으며 기존 Cube mesh 기준이다. 모든 BoxCollider는 local center=(0,0,0), size=(1,1,1), enabled=true, isTrigger=false다.

|분류|실제 오브젝트|위치 X/Y/Z|월드 크기 X/Y/Z|
|---|---|---|---|
|일반 외벽|Boundary_Collision/West|(-30,2,0)|(1,4,40)|
|일반 외벽|Boundary_Collision/East|(30,2,0)|(1,4,40)|
|일반 외벽|Boundary_Collision/North|(0,2,20)|(60,4,1)|
|일반 외벽|Boundary_Collision/South|(0,2,-20)|(60,4,1)|
|일반 복도 벽|C_SecurityCorridor/Collision_PrimitiveBlockout/CorridorWall|(12,2,6)|(16,4,1)|
|출입구 인접 구간 — 제외|Boundary_Collision/AB_West|(-28,2,0)|(4,4,1)|
|출입구 인접 구간 — 제외|Boundary_Collision/AB_East|(-11,2,0)|(22,4,1)|
|출입구 인접 구간 — 제외|Boundary_Collision/CentralDivider_South|(0,2,-6)|(1,4,28)|
|출입구 인접 구간 — 제외|Boundary_Collision/CentralDivider_North|(0,2,18)|(1,4,4)|
|출입구 인접 구간 — 제외|Boundary_Collision/CD_West|(9,2,0)|(18,4,1)|
|출입구 인접 구간 — 제외|Boundary_Collision/CD_East|(27,2,0)|(6,4,1)|

접두 루트는 모두 `Stage02_Facility_60x40`이다. 씬에 출입구 구멍을 포함한 전용 FBX 벽은 아직 배치돼 있지 않다. 현 출입구는 위 분리된 벽 사이의 빈 공간이다. AB, CentralDivider, CD 구간은 해당 출입구를 구성하므로 이번 조사에서 일반 벽으로 일괄 취급하지 않았다.

로비 `EntryScreen`은 위치(-9,1.6,-13), 크기(1,3.2,8)의 진입 차폐 구조물이며 일반 벽 교체 대상으로 확정하지 않았다. OfficePartition, 각 Pillar, 책상/안내 데스크, 엄폐물, 바닥 및 다른 장식물은 모두 제외했다.

## D. 적용 전후 Transform 및 보류 이유

**모든 Transform, Renderer 상태, Collider, 씬 파일은 이번 작업에서 변경하지 않았다.**

일반 벽 5개는 높이 4m, 두께 1m다. 모델 길이 4m는 40m/60m/16m 길이에 각각 10/15/4개 반복으로 맞출 수 있다. 하지만 높이와 두께는 반복 길이 배치만으로 해결되지 않는다.

- 높이를 맞추는 확대율: 4÷3 ≈ 1.333.
- 두께를 맞추는 확대율: 1÷0.215 ≈ 4.651.
- 원래 두께로 중앙 정렬하면 Collider 표면과 보이는 벽 표면 간 차이는 한쪽당 (1−0.215)÷2 = 0.3925m.
- 높이에 맞춘 균일 1.333배 확대를 사용해도 두께는 약 0.287m로, Collider와 한쪽당 약 0.357m 차이가 남는다.

텍스처 자체는 없지만 두께 약 4.65배 확대는 트림 돌출부와 벽 단면 비율도 크게 바꾼다. 얇은 모델을 겹겹이 중첩하거나 Collider를 줄이는 방식은 요청된 정확한 시각/충돌 일치 및 기존 구조 보존에 적합하지 않아 적용하지 않았다. 사용자 지침의 과도한 비균일 확대 금지 및 정확하게 맞추기 어려운 경우 보고 조건에 따라 보류했다.

## E–G. Collider·NavMesh·동선·카메라

기존 NavMesh: `Assets/Data/Stage02_NavMesh.asset`, NavMeshSurface collectObjects=Children, useGeometry=PhysicsColliders, voxelSize=0.1m. 수정·재베이크 없음.

기존 출입구 간격은 AB 4m, B→C 8m, C→D 6m이며 이번 작업에서 변경하지 않았다. Collider, 카메라 설정, 벽 Renderer까지 그대로이므로 새 외형으로 인한 영향을 만들어 내지 않았다. 새 벽을 적용하지 않았으므로 출입구 통과, 숄더뷰 충돌 및 탑뷰 가림을 **이번 작업의 검증 PASS로 주장하지 않는다**.

## H. 검증 결과

|항목|결과|
|---|---|
|일반 벽 파일 식별 및 Unity 임포트 상태 조사|PASS|
|실측 크기·피벗·메시·머티리얼 조사|PASS|
|기존 벽·Collider·NavMesh 설정 조사|PASS|
|일반 벽 FBX 외형 적용|미실시 — 단면 규격 불일치로 보류|
|적용 후 이동·벽/탄환 충돌·시야·NavMesh|미검증|
|적용 후 탑뷰·숄더뷰 실제 화면|미검증|
|적용 후 전투·클리어·GAME OVER·재시작·씬 전환|미검증|

변경하지 않은 상태를 재실행하는 것을 적용 후 Play Mode 검증으로 대신하지 않았다. 임시 테스트 오브젝트/스크립트는 생성하지 않았다.

## I. 기존 기능 영향

이번 작업의 신규 파일은 본 조사 보고서 하나뿐이다. Stage01/Stage02 씬, 기존 바닥 150타일과 머티리얼, 적 10기, 플레이어/적 프리팹, Collider/NavMesh, StageManager/HUD/전환, 카메라/전투/오디오/이펙트는 수정하지 않았다. 작업 전 Git 상태의 기존 미커밋 변경은 보존했다.

## J. 필요한 다음 자료

같은 일반 벽을 **길이 4m × 높이 4m × 전체 두께 1m**로 제작한 FBX가 필요하다. 트림을 포함한 전체 bounds가 이 규격 안에 들어가고, 피벗은 하단 중앙(Y=0), 양면 및 상단이 닫힌 모델이면 기존 Collider와 정확히 맞추기 쉽다. 임포트 후 scale 1에서 해당 크기가 되도록 제작한다. 파일명 예시는 `AllKill_Wall_4x4x1.fbx`이며 아직 존재하지 않는 필요한 파일이다.

다음 교체 대상은 출입구/기둥 등이 아니라 **규격을 맞춘 일반 벽의 이번 적용 작업 완료**다. 별도 에셋 수정·Blender 모델 재제작·Collider 변경은 수행하지 않았다.
