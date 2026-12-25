# Make It Pop! 작업 화면 임시 리소스 (temp-0.2)

**임시 리소스입니다.** 최종 그림으로 바꿀 때 파일명과 크기를 유지하면 참조가 끊기지 않습니다. Unity에서는 한 폴더에 모아 두고, 출시 빌드 전에 이 폴더가 남아 있는지 확인해 주세요.

기준 화면은 1920×1080이고, PNG는 그 2배 해상도입니다(`desk/wood_background.png`만 1.5배).

## 폴더
- `desk/` 나무 책상 배경(21:9, 16:10까지 덮는 크기), 격자 매트
- `poster/` 벽보 종이, 20×28칸 격자선(한 칸 34px), 배치용 그림(빵, 화덕 용, 축제 깃발), 선택 손잡이와 점선 조각
- `tools/` 화면 가장자리에 두는 도구 더미, 수첩, 돋보기, 제출 인장, 메모지
- `popup/` 늘어나는 팝업 판과 꼭지, 물감통 10색, 그림 카드, 줄(문구와 레이어 공용), 글씨체 판, 수첩 고리
- `hud/` 용 시계(본체, 남은 시간 원판, 바늘)
- `client/` 오븐자(액자, 배경, 몸, 표정 5종), 말풍선
- `cursor/` 붓(손잡이, 붓끝), 손
- `ui/` 이름표 4색
- `Fonts/` 글꼴 4개, 사용권 원문, 저작권 표기 `FONT_NOTICE.txt`
- `deco/` 색연필, 가위, 종잇조각

## Unity 임포트
- Texture Type: Sprite (2D and UI), Pixels Per Unit: 200 (1유닛 = 기준 화면 100px)
- Canvas Scaler: Scale With Screen Size, 1920×1080
- Max Size: 기본값 2048보다 큰 `desk/` 2장은 4096으로 올리기
- 반투명 그림자가 있으므로 Alpha Is Transparency 켜기

## 색이 바뀌는 그림
`_tint`와 `_detail`이 한 쌍이며 크기가 같습니다.
1. `_tint`를 아래에 두고 Image/SpriteRenderer의 color에 고른 색을 넣습니다.
2. `_detail`을 같은 위치에 겹치고 color는 흰색으로 둡니다.

대상: `poster/item_bread`, `item_dragon`, `item_flags`, `cursor/brush_tip`

## 색상값
검정 #3a2c3a, 하양 #fffaf0, 빨강 #e2504a, 주황 #f58f3c, 노랑 #fbc93d, 초록 #6fae52, 파랑 #4a80b8, 보라 #7d4f8c, 금색 #c0942f, 갈색 #8a5638

## 배치 (`layout.json`)
- `sprites`: `anchored_from_center`는 화면 가운데 기준(위쪽이 +)이며 anchoredPosition에 그대로 넣습니다. `draw_order`가 작을수록 뒤입니다.
- `labels`: `anchor`가 right인 이름표는 x가 오른쪽 끝입니다. 글자가 길어지면 왼쪽으로 늘립니다.
- `popups`: 팝업 6종의 위치, 크기, 꼭지 방향. 판은 `popup/panel_body`를 9-slice로 늘리고 꼭지를 붙입니다. 팝업은 다른 도구보다 앞에 그립니다.
- `nine_slice_border_px`가 있는 PNG는 그 값을 Sprite Border로 넣습니다. 순서는 왼쪽, 아래, 오른쪽, 위입니다.
- `hud/clock_pie`는 Image Type Filled, Radial 360. `clock_hand`는 `pivot_normalized`를 축으로 돌립니다.
- 표정 5종은 위치가 서로 달라 좌표도 표정마다 따로 씁니다.
- `popup/clue_dot`은 흰색이라 color로 색을 넣습니다.

## 다국어
- PNG에는 글자가 없습니다. 글자는 `strings.csv`의 key로 불러오고 코드나 프리팹에 직접 적지 마세요. 영어 열은 넘침 시험용 임시 번역입니다.
- `최대너비`를 넘으면 자동 크기 조절을 씁니다. 영어 시험에서는 제출 인장이 56%까지 줄었습니다. 더 긴 언어는 줄바꿈이나 짧은 표현이 필요합니다.
- "단서 수첩 3/5"처럼 숫자가 들어가는 글은 이어 붙이지 말고 변수로 넣습니다.
- 글씨체 견본 "가"도 언어별 글자입니다(`ui.sample_glyph`).
- 벽보 문구는 언어마다 길이가 달라 같은 칸에서 글자 크기가 달라집니다. 글자 크기나 빈칸으로 채점하는 의뢰는 화면의 글자 크기가 아니라 항목의 칸 크기로 재야 언어에 따라 정답이 달라지지 않습니다.
- 아랍어처럼 오른쪽에서 왼쪽으로 쓰는 언어는 고려하지 않았습니다.

## 글꼴
| 쓰임 | 파일 | 글자 지원 |
|---|---|---|
| 보통 | NotoSansKR-Regular.otf | 한글 11,172자 전체, 라틴, 키릴, 가나, 한자 일부 |
| 명조, UI | NotoSerifKR-Bold.otf | 위와 같음 |
| 굵은 | BlackHanSans-Regular.ttf | 한글 2,581자와 기본 영문만. 말줄임표(…)와 유럽어 악센트 글자 없음 |
| 굵은 대체 | NotoSansKR-Black.otf | 굵은 글꼴에 없는 글자용 Fallback |

- 모두 SIL Open Font License 1.1입니다. 게임에 담아 판매할 수 있고, 글꼴만 따로 팔 수는 없습니다.
- 저작권 표기와 사용권 원문을 게임에 함께 넣어야 합니다. `FONT_NOTICE.txt`와 `OFL-*.txt`를 빌드에 포함하거나 크레딧 화면에서 볼 수 있게 해 주세요.
- 프로토타입의 맑은 고딕과 바탕은 이 글꼴로 바꿔 주세요.
- 일본어와 중국어는 같은 한자도 모양이 달라서, 지원할 때 그 언어용 Noto 글꼴을 추가해야 합니다.
