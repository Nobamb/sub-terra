# #127 번역 PR 병합 점검

2026-12-02 · 기준 `main` `2f720e6d`

## 점검한 PR

| PR | 확인한 커밋 | 범위 |
| --- | --- | --- |
| [#448](https://github.com/Nobamb/sub-terra/pull/448) | `b6228030` | 광산 시설의 전력 상태와 광물 정산 안내 번역 |
| [#449](https://github.com/Nobamb/sub-terra/pull/449) | `907d937d` | 긴급 구출 후 복귀 안내 한·영 번역 |
| [#450](https://github.com/Nobamb/sub-terra/pull/450) | `0203fd40` | 판매·제작·비용 차감 안내 한·영 번역 |
| [#451](https://github.com/Nobamb/sub-terra/pull/451) | `46d63d46` | Digger-Bot·CCTV·퀘스트 프리팹 안내 한·영 번역 |
| [#452](https://github.com/Nobamb/sub-terra/pull/452) | `3d213153` | Digger-Bot 분석 대기와 빈 상태 안내 번역 |
| [#453](https://github.com/Nobamb/sub-terra/pull/453) | `a85f10e7` | 광산 가스 경고와 인벤토리 중량 표시 한·영 정리 |

## 누적 가상 병합

1. **#448 → #453** 순으로 시설 안내와 가스 경고·인벤토리 중량을 확인한다. 두 PR은 `GameplayHazardStatusBridge.cs`를 함께 수정하며, 시설 안내와 가스 각각의 언어 갱신이 누적 병합에서도 공존했다.
2. **#449 → #450** 순으로 긴급 구출 후 복귀 안내와 판매·제작·비용 차감 문구를 합친다. 이 순서는 화면별 검수 편의를 위한 것으로, 두 PR 사이에 병합 의존성은 발견되지 않았다.
3. **#451을 채택**한다. 최신 커밋에 CCTV·퀘스트 문구와 Digger-Bot 분석 대기, 상태 없음, 빈 근거, 별도 추천 패널 제목 번역이 포함돼 있다. #451에서 해당 문구를 확인한 뒤 #452는 중복 PR로 닫는 것을 권장한다.

위 순서로 다섯 구현 PR을 `main`에 누적 가상 병합했고 충돌이 없었다. 관련 가이드 기록 [#441](https://github.com/Nobamb/sub-terra/pull/441), 가이드 검사 [#442](https://github.com/Nobamb/sub-terra/pull/442), 번역 검수 목록 [#444](https://github.com/Nobamb/sub-terra/pull/444)도 이어서 적용했으며 충돌이 없었다.

## #451과 #452의 충돌

#451을 포함한 상태에서 #452를 추가하면 아래 세 파일에서 충돌한다.

- `DroneDialoguePanelView.cs` · 첫 분석 전 문구와 언어 변경 구독
- `DroneReasonDisplayFormatter.cs` · 빈 근거와 대기 문구 변환
- `DroneReasonPanelView.cs` · 별도 추천 패널의 대기 상태와 빈 근거

두 PR의 영어 표현과 구현은 일부 다르다. #451은 #452의 사용자 표시 범위를 포함하며, 별도 추천 패널 제목도 번역한다.

## 확인 범위

두 경로 모두 `git merge-tree`와 임시 커밋으로 확인했다. 권장 순서의 전체 변경은 `git diff --check`를 통과했다. Unity 컴파일과 실제 화면은 미검증이며 GitHub에서 PR 병합이나 종료를 진행하지 않았다.
