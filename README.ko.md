# Lilly Random Apparel

RimWorld 1.7용 독립 랜덤 의류 모드입니다.

## 독립 기능과 소유 범위

- 랜덤 의류 Def와 공통 의류 기반 Def를 자체 보유합니다.
- 전용 의류 레이어와 저장고 카테고리를 자체 보유합니다.
- 전용 수동 재봉 작업대를 자체 보유합니다. 전력이 필요하지 않습니다.
- 랜덤 의류 제작 레시피는 자체 작업대에만 등록됩니다.
- 랜덤 텍스처 풀과 생성 아이템별 원본 외형 선택값을 자체 ModSettings 및 ThingComp에 저장합니다.
- 기본 스탯, 착용 스탯 배율, 착용 스탯 오프셋을 자체 스탯 설정창에서 관리합니다.
- Lilly-Clothes와 Lilly Framework 없이도 실행할 수 있습니다. 필수 코드 의존성은 Harmony뿐입니다.

## 랜덤 텍스처 관리

Mod Options의 **랜덤 텍스처 풀 관리**를 눌러 관리창을 엽니다. 체형 드롭다운과 네 방향 버튼이 상단 한 줄에 표시되며, 설정을 바꾸면 의류 타일 목록 전체가 갱신됩니다. 모드별 필터, 검색, 표시 항목 전체 추가 및 제외를 지원합니다.

체형과 방향은 미리보기 전용입니다. 랜덤 풀 구성이나 기존 아이템에 저장된 원본 의상 선택값은 바꾸지 않습니다.

## 스탯 관리

Mod Options의 **랜덤 의상 스탯 설정**에서 다음 세 그룹을 독립적으로 관리합니다.

- 기본 스탯: 랜덤 의상 Def의 Stat Base 값을 덮어씁니다.
- 착용 스탯 배율: 랜덤 의상을 착용한 Pawn의 지정 Stat에 배율을 적용합니다.
- 착용 스탯 오프셋: 랜덤 의상 Def의 Equipped Stat Offset 값을 설정합니다.

각 항목은 체크박스로 활성화하며 값은 숫자로 입력합니다. 설정은 랜덤 의상 Def에만 적용됩니다.

## 제작

- 전용 작업대 Def: LillyRandomApparel_TailoringBench
- 전용 레이어: LillyRandomApparel_Layer_Outer
- 전용 저장고 카테고리: LillyRandomApparel_PresetCategory
- 기존 랜덤 의류 DefName LillyClothes_RandomTextureApparel은 세이브 호환을 위해 유지합니다.
- Mod Options에서 전체 랜덤 의류 Bill을 작업대에 등록하거나 모든 작업대에서 제거할 수 있습니다.
- 각 전용 작업대의 gizmo로 해당 작업대의 랜덤 의류 Bill을 다시 등록할 수 있습니다.

## Lilly-Clothes 통합

Lilly-Clothes가 함께 설치되면 의류 프리셋 관리 창에 랜덤 의상 텍스처 탭이 선택적으로 표시됩니다. 이 탭은 텍스처 풀 관리 화면만 공유합니다. 랜덤 의상 Def, 스탯, 제작 설정, 작업대와 레시피는 계속 이 모드가 소유합니다.

기존 세이브의 랜덤 풀은 새 설정이 초기화되지 않은 경우에만 Lilly-Clothes의 과거 설정에서 한 번 가져옵니다. 기존 아이템의 원본 선택 저장 키 lillyRandomTextureSourceDefName 및 lillyRandomTexturePath는 유지합니다.

## 개발

- RimWorld 1.7 only.
- .NET SDK 10.
- 루트 Build.bat 또는 .github/workflows/build.yml로 빌드합니다.
- Assembly-CSharp.dll, UnityStubs.dll, Harmony 3.0을 참조합니다.
- Framework DLL이나 Lilly-Clothes DLL은 빌드·실행 필수 조건이 아닙니다.

## 라이선스

GPL-3.0-only.
