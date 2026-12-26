# Lilly Random Apparel

RimWorld 1.7용 랜덤 의상 외형 모드입니다.

## 기능

- 원본 의류 Def에서 착용 텍스처 경로만 가져옵니다. 원본 의류의 스탯, 재료, 제작 설정은 복사하지 않습니다.
- 생성된 각 랜덤 의상 아이템에 선택된 원본 DefName을 저장합니다. 렌더링 또는 세이브 재로드로 선택 외형이 다시 무작위 변경되지 않습니다.
- 랜덤 풀은 이 모드의 ModSettings에 저장됩니다.
- 모드별 의류 필터, 검색, 의류 아이콘 및 텍스처 타일, 표시 항목 전체 추가 및 제외를 제공합니다.
- 체형 드롭다운과 북쪽·동쪽·남쪽·서쪽 방향 선택 버튼은 UI 상단 한 줄에 배치됩니다. 선택을 변경하면 의류 목록 전체가 해당 체형과 방향으로 다시 표시됩니다.
- 선택한 체형 전용 텍스처가 없으면 Thin 텍스처를 대체로 사용하고, 방향별 텍스처가 없으면 Def 아이콘을 표시합니다.

## UI 통합

새 모드는 기존 전용 재봉 작업대, 레시피 사용자, 레이어, 저장고 카테고리 및 몸체 커버리지를 유지하기 위해 Lilly-Clothes의 의류 베이스를 상속합니다. 따라서 Lilly-Clothes와 Lilly Framework가 필수 의존성입니다.

랜덤 텍스처 풀 관리 탭은 Lilly-Clothes의 **의류 프리셋 관리** 창에 추가됩니다. Lilly Framework의 Custom Settings Tab API를 사용하며 Framework 자체는 수정하지 않습니다.

## 기존 데이터 호환

기존 DefName LillyClothes_RandomTextureApparel을 유지해 기존 아이템의 Def 식별자를 보존합니다. 컴포넌트의 저장 키 lillyRandomTextureSourceDefName 및 lillyRandomTexturePath도 유지합니다. 새 모드는 처음 실행될 때 기존 Lilly-Clothes ModSettings의 랜덤 풀 목록을 읽어 자체 ModSettings로 이전합니다.

기존 저장 파일에서 이 모드가 비활성화되거나 제거되면 랜덤 의상 Def를 찾을 수 없으므로 기존 아이템이 정상 로드되지 않을 수 있습니다. 기존 랜덤 의상 아이템을 계속 사용하려면 이 모드를 활성화해야 합니다.

## 개발

- RimWorld 1.7 only.
- .NET SDK 10.
- 루트 Build.bat 및 .github/workflows/build.yml로 빌드합니다.
- Assembly-CSharp.dll, UnityStubs.dll, Harmony 3.0, Lilly Framework를 참조합니다.
- 소스와 사용 조건은 AI_WORK_GUIDE.md에 기록합니다.

## 라이선스

GPL-3.0-only. 원본 텍스처 파일은 Lilly-Clothes에서 이전되었습니다.
