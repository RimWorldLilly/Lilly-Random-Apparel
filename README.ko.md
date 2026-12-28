# Lilly Random Apparel

RimWorld 1.7용 랜덤 의류 모드입니다. Lilly Framework가 필수 의존성입니다.

## 독립 기능과 소유 범위

- 랜덤 의류 Def와 공통 의류 기반 Def를 자체 보유합니다.
- 전용 의류 레이어와 저장고 카테고리를 자체 보유합니다.
- 전용 수동 재봉 작업대를 자체 보유합니다. 전력이 필요하지 않습니다.
- 프리셋별 랜덤 텍스처 풀과 생성 아이템별 원본 외형 선택값을 자체 ModSettings 및 ThingComp에 저장합니다.
- 분리 이전의 Lilly-Clothes 재봉 작업대가 랜덤 의류 프리셋에 남아 있으면, 첫 실행 시 새 모드 전용 재봉 작업대로 한 번 이전합니다. 다른 사용자가 지정한 작업대는 유지합니다.
- 스탯 설정과 작업대 설정은 Lilly Framework의 공통 탭 및 프리셋 시스템을 사용합니다.
- Lilly-Clothes는 선택적 텍스처 탭 통합에만 사용하며 필수 의존성이 아닙니다.

## 랜덤 텍스처 관리

Mod Options에서 **의류 설정 및 프리셋**을 열고 **텍스처 풀** 탭을 선택합니다. 체형과 방향 미리보기는 상단에 배치하고, 왼쪽에는 모드 목록, 가운데에는 의류·무기 원본 아이콘 타일, 오른쪽에는 착용 레이어 필터를 표시합니다. 의류와 무기는 하나의 프리셋별 풀을 공유하지만, 각 컴포넌트는 자기 장비 종류와 호환되는 원본만 선택합니다. 텍스처 풀은 선택된 장비 프리셋에 개별 저장됩니다.

선택 상태 필터에서 전체, 선택됨, 선택 안 됨을 골라 가운데 의류·무기 타일을 좁힐 수 있습니다. 착용 레이어 필터를 선택하면 의류만 표시되고, 레이어 필터를 비우면 무기도 함께 표시됩니다. 표시 항목 전체 추가/제외는 검색어, 레이어 필터, 선택 상태 필터를 모두 적용한 현재 표시 목록에만 적용됩니다. 의류 타일 클릭과 일괄 변경은 현재 프리셋의 임시 편집 목록만 수정합니다. **적용**을 눌러야 해당 프리셋에 반영됩니다. **취소** 또는 설정 창 닫기는 편집 중인 변경을 버립니다. 오른쪽 레이어 필터는 여러 레이어를 선택할 수 있으며, 하나 이상 선택하면 해당 레이어 중 하나를 사용하는 의류만 가운데 목록에 표시됩니다.

체형과 방향은 미리보기 전용입니다. 텍스처 풀을 수정해도 이미 제작된 아이템의 원본 선택은 자동으로 바뀌지 않습니다. 기존 의상을 다시 추첨하려면 Mod Options의 **이미 제작된 랜덤 의상 텍스쳐 변경** 버튼을 사용합니다. 확인 후 현재 활성 프리셋의 풀에서 다시 선택하며, 현재 불러온 모든 맵의 랜덤 의상에 적용됩니다. 폰이 착용하거나 소지한 의상, 맵의 저장고와 컨테이너에 보관된 의상도 포함됩니다. 다른 호환 텍스처가 없는 아이템은 기존 선택을 유지합니다.

## 공통 의상 설정과 프리셋

Mod Options의 **의류 설정 및 프리셋**을 누르면 Lilly Framework의 공통 Equipment Settings 창이 열립니다.

- 스탯 탭에서 기본 스탯, 착용 스탯 배율, 착용 스탯 오프셋을 관리합니다.
- 레시피 작업대 탭에서 랜덤 의류를 제작할 작업대를 선택합니다.
- **텍스처 풀** 탭에서 현재 프리셋이 사용할 원본 의류 목록을 관리합니다. 프리셋을 바꾸면 해당 프리셋의 텍스처 풀이 활성화됩니다.
- 프리셋 관리자로 여러 프로필을 만들 수 있습니다. 적용 대상 탭에서 다른 모드의 의류, 악세사리 및 무기 Def를 선택해 활성 프리셋에 연결할 수 있습니다. 최초에는 선택이 비어 있으므로 연결할 대상을 직접 선택해야 합니다.
- 프리셋 데이터는 이 모드의 ModSettings에 저장합니다. Lilly-Clothes 프리셋 라이브러리는 사용하지 않습니다.

기존 독립 스탯 설정은 업데이트 후 기본 프리셋으로 한 번 이전됩니다. 기존 Stat Base, Equipped Factor, Equipped Offset 중 활성화된 값은 Framework의 SetValue로 이전하며 비활성 항목은 원본 유지로 남습니다.

## 제작

- 전용 작업대 Def: LillyRandomApparel_TailoringBench
- Lilly Framework의 IEquipmentSettingsWorktableProvider를 통해 전용 작업대를 레시피 작업대 선택 목록에 명시적으로 제공합니다.
- 전용 레이어: LillyRandomApparel_Layer_Outer
- 전용 저장고 카테고리: LillyRandomApparel_PresetCategory
- 기존 랜덤 의류 DefName LillyClothes_RandomTextureApparel은 세이브 호환을 위해 유지합니다.
- 기본 제작 작업대는 전용 재봉 작업대입니다. Framework의 레시피 작업대 탭에서 작업대를 추가하거나 변경할 수 있습니다.
- 작업대 선택 변경은 recipeMaker.recipeUsers와 Implied RecipeDef를 동기화합니다. 이미 건설된 작업대의 BillStack에 Bill을 일괄 추가하거나 삭제하지 않습니다.

## 텍스처 렌더링

각 랜덤 의류 아이템은 생성 시 선택한 원본 의상 DefName을 개별 저장합니다. 폰 착용 렌더 노드의 네 방향 텍스처와 바닥 및 인벤토리 아이콘은 이 선택값을 함께 사용합니다. 기존 장비 재추첨 명령을 실행하면 의류와 무기 컴포넌트를 함께 처리하고, 변경된 의상을 착용한 폰의 렌더 캐시도 갱신합니다. 텍스처 풀 변경만으로는 기존 선택이 자동 변경되지 않습니다.

## 렌더링 진단 로그

게임 시작 시 `[Lilly Random Apparel][TextureTrace] PATCH_TARGET` 로그에 RimWorld 1.7 렌더 노드 대상 메서드의 패치 등록 여부와 같은 메서드에 등록된 다른 Harmony 패치 소유자가 기록됩니다. 랜덤 의류의 렌더 캐시가 재생성될 때 `WORN_RENDER APPLIED`는 실제 반환 경로를, `RENDER_CACHE MATCH`는 PawnRenderNode에 최종 저장된 그래픽 경로를 확인합니다. `RENDER_CACHE MISMATCH`는 선택 원본 경로와 캐시된 그래픽 경로가 다르다는 경고입니다. 바닥/인벤토리 아이콘은 `ITEM_GRAPHIC` 로그로 별도 추적합니다. `WORN_GETTER_APPLIED`는 기존 ApparelGraphicRecord 경로에서 Random-Apparel Prefix가 실제 레코드를 대체했음을 뜻하고, `WORN_GETTER_SKIP`은 선택된 원본 Def가 없거나 호환되지 않아 바닐라 경로를 허용했음을 뜻합니다. 이 로그는 매 프레임이 아니라 의류 그래픽 생성 또는 렌더 캐시 재생성 시점에만 기록됩니다.

`Lilly-Apparel-Layer-Manager`가 레이어 순서를 적용하면 폰 의류 정렬과 렌더 트리가 갱신됩니다. 이 모드는 갱신 이후에도 아이템에 저장된 원본 텍스처가 최종 그래픽이 되도록 렌더 노드 Postfix를 마지막 우선순위로 적용합니다.

## 적용 대상과 자동 컴포넌트 등록

Lilly Framework의 **적용 대상** 탭은 모드 / ThingCategory / Def 아이콘 타일 / 커버 파츠 4열 선택기를 제공합니다. 대상 항목 열에는 Framework와 동일한 전체 / 체크됨 / 체크 안 됨 필터와 왼쪽 체크박스가 표시됩니다. 의류·악세사리와 무기를 선택할 수 있습니다. 기존 랜덤 텍스처 컴포넌트가 Def에 포함된 항목은 필수 선택으로 표시되어 해제할 수 없습니다. 여기에는 이 모드가 소유한 `LillyClothes_RandomTextureApparel` 랜덤 의상 Def도 포함됩니다. 그 외 후보는 최초에 해제된 상태이며 직접 선택해야 합니다. 선택한 항목을 하단의 **현재 프리셋에 대상 연결**로 연결하면 해당 Def에 장비 종류별 컴포넌트를 자동 삽입합니다.

- Apparel 및 악세사리 Def: `RandomTextureCompProperties`
- Weapon Def: `RandomTextureWeaponCompProperties`

이 탭은 프리셋에 연결할 Def를 선택하는 기능입니다. 스탯과 제작 작업대 공통 탭의 실제 적용 대상은 기존 Random-Apparel 의류 템플릿 Def로 유지되므로 선택한 외부 모드 장비의 스탯이나 레시피 설정을 임의로 덮어쓰지 않습니다.

적용 대상에서 연결을 제거하면 기존 컴포넌트는 Def 및 생성 아이템에 남아 있지만, 더 이상 랜덤 텍스처를 적용하지 않습니다. 다시 프리셋에 연결하면 활성화됩니다. 이미 생성되어 있는 아이템은 컴포넌트가 누락된 경우 현재 맵의 아이템을 검색해 컴포넌트를 보충합니다.

악세사리는 RimWorld에서 별도의 장비 Def 형식이 아니라 Apparel로 정의된 경우가 일반적이므로 의류 컴포넌트를 사용합니다. ThingCategory의 세부 분류는 각 모드가 정의한 Def 카테고리를 따릅니다.

## 다른 모드에서 컴포넌트 직접 사용

외부 모드가 프리셋 적용 대상 선택기를 사용하지 않고 XML로 직접 연결하려면 대상 ThingDef의 기존 `comps` 목록에 해당 컴포넌트를 추가합니다.

의류 및 악세사리:
```xml
<comps>
  <li Class="Lilly.RandomApparel.RandomTextureCompProperties" />
</comps>
```

무기:
```xml
<comps>
  <li Class="Lilly.RandomApparel.RandomTextureWeaponCompProperties" />
</comps>
```

이미 `<comps>`가 있으면 새 블록을 중복 생성하지 말고 내부에 `<li>`만 추가합니다. 외부 모드는 About.xml에 `Lilly.RandomApparel`을 필수 의존성으로 선언하고 Random-Apparel 이후 로드해야 합니다.

XML로 직접 추가한 컴포넌트는 현재 활성 프리셋의 풀을 사용합니다. TargetPicker에서 연결해 자동 삽입된 컴포넌트는 해당 Def가 연결된 프리셋의 풀을 사용합니다. 의류 컴포넌트는 Apparel 원본만, 무기 컴포넌트는 Weapon 원본만 선택합니다.

각 생성 아이템은 선택한 원본 DefName을 개별 저장합니다. Apparel은 폰 착용 렌더 노드의 네 방향 그래픽과 바닥·인벤토리 그래픽을 원본 의류로 대체합니다. 무기는 바닥·인벤토리 및 폰 장착 그래픽에서 원본 무기의 GraphicData를 사용합니다. 대상 Def의 레이어, 신체 부위 범위, 스탯, 제작법과 게임플레이 설정은 변경하지 않습니다.

기존에 생성한 컴포넌트 의상과 무기도 Mod Options의 **기존 랜덤 텍스처 장비 재추첨** 명령으로 다시 추첨할 수 있습니다. 현재 불러온 맵의 폰 장비, 소지품, 저장고 및 중첩 컨테이너를 검색합니다. TargetPicker에서 연결된 아이템은 해당 대상 프리셋의 텍스처 풀을 사용합니다.

## Lilly-Clothes 통합

Lilly-Clothes가 함께 설치되면 의류 프리셋 관리 창에 랜덤 의상 텍스처 탭이 선택적으로 표시됩니다. 이 탭은 텍스처 풀 관리 UI만 공유합니다. 랜덤 의류 Def, 스탯, 제작 설정, 작업대와 프리셋은 이 모드가 소유합니다.

기존 아이템의 원본 선택 저장 키 lillyRandomTextureSourceDefName 및 lillyRandomTexturePath는 유지합니다.

## 개발

- RimWorld 1.7 only.
- .NET SDK 10.
- 루트 Build.bat 또는 .github/workflows/build.yml로 빌드합니다.
- Assembly-CSharp.dll, UnityStubs.dll, Harmony 3.0, Lilly.Framework.dll을 참조합니다.
- 로컬 빌드 시 Lilly-Framework 저장소가 이 모드 폴더의 형제 디렉터리에 있어야 합니다.

## 라이선스

GPL-3.0-only.
