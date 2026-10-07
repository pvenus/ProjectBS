# 장단 구음 글리프 파티클 검토 결과

영문 원본: Receipt.md. Task: 2026-10-04 리듬 시안2 구음 이미지 개선. 사용자 승인 대기, game_applied=false.

## 이미지와 시각 검토

덩/기/덕/쿵/더/러를 한 음절씩 독립 투명 PNG6장으로 생성했다. 굵고 선명한 검은 먹붓 획, 절제된 붓결, 가까운 소량 먹방울, 얇고 따뜻한 상아색 가장자리를 공통으로 사용했다. 글자에 키/영문/HUD/캐릭터/배경/다른음절을 넣지 않았다. 덩을 공통 스타일 기준으로 실제 확인하고 나머지 생성에서 참조했다.

선택 파일은 모두 실제1254×1254 RGBA, alpha0–255다. 요청한1024 정사각과 도구의 실제 반환 크기는 다르며 원본 크기와 바이트를 유지했다. 내장 image_gen으로 각 글자를 생성한 뒤 러의 ㄹ을 좁게 수정하고 쿵/더의 높이·배치를 보완했다. 잘못된 러 첫 원본은 도구 출력/프롬프트 이력으로 보존했다. 쿵/더의 보완 전 파일은 syllable-kung-draft1.png, syllable-deo-draft1.png와 기존GUID meta로 보존했다. 최종 파일명은 요청한v1을 유지했다.

루트는 실제 선택 PNG를 모두 열어 덩=ㄷ+ㅓ+ㅇ, 기=ㄱ+ㅣ, 덕=ㄷ+ㅓ+ㄱ, 쿵=ㅋ+ㅜ+ㅇ, 더=ㄷ+ㅓ, 러=ㄹ+ㅓ를 확인했다. 러 첫 생성은 터처럼 읽혔으나 ㄹ의 윗연결은 오른쪽, 아랫연결은 왼쪽이 되도록 내장 도구로 수정했다. 자동OCR 검증이 아니라 실제 시각 검토다.

## 파일과 Sprite 의도

다음 경로는 Assets/Prototypes/BattleImpactLab/Art/ReviewRequests/JangdanGlyphs/ 기준이다.

| 음절 | 최종 파일 | PNG meta GUID |
| --- | --- | --- |
| 덩 | syllable-dung-v1.png | fa7b5f61311e4935b2ccf2505ff00c5a |
| 기 | syllable-gi-v1.png | 14f09323e5a24051aaa54601fe715209 |
| 덕 | syllable-deok-v1.png | 1862618b0fb045138b730fc2a51263dc |
| 쿵 | syllable-kung-v1.png | 8fcdb6f750304d1f8d6ad999d91978dd |
| 더 | syllable-deo-v1.png | 6882666e68794197a64226b4c6da910d |
| 러 | syllable-reo-v1.png | 894bd9ff9e9c472bae86148c1659b715 |

기존 ink-slash importer를 참고해 새GUID와 같은spriteID를 부여했다. Single Sprite/fileID21300000/type3, PPU100/중앙pivot(0.5,0.5)/Full Rect/sRGB/원본alpha/mipmap없음/clamp/NPOT크기유지/기본비압축 의도다. 실제 Unity AssetDatabase Sprite 해석은 미검증이다. 덩/기/덕/쿵/더/러/러/러 8발동에 대응하지만 이 담당은 코드나SO에 매핑을 적용하지 않았다.

## 검사와 한계

SpriteManifest.json에 선택원본/정확프롬프트/참조경로/hash/GUID/크기/alpha/승인상태를 취합했다. DungPrompt.json은 기준 생성, a/PromptHistory.json과 b/Prompts.json은 각 담당의 생성·수정 이력을 담는다. VerifyGlyphs.py의 읽기 검사 결과는 Verification.json이다. 모든 선택 저장본은 내장 도구 원본과 SHA-256이 일치한다. PNG무결성/실제투명영역/보이는 짙은 먹색 중심획/Sprite meta 항목이 통과했다.

alpha≥32 그림 높이는 캔버스76.87–80.30%로 최대차이3.43퍼센트포인트, 아랫기준선은89.87–92.34%로 최대차이2.47포인트다. 쿵/더 보완으로 처음8.69포인트의 높이차이를 줄였다. 시각적으로 높이·기준선을 맞췄지만 픽셀 단위 동일한 폰트 메트릭은 아니며 bbox에 먹방울도 포함된다. 코드리사이즈/기성폰트 래스터 대체는 없다. 쿵 아래경계에 미세alpha픽셀3개, 더 왼쪽에19개가 남고 나머지 선택파일 경계는 전부투명이다. 이는 글자획이 잘린 것이 아니며 담당 검사에도 낮은alpha잔여로 기록했다.

PoseScopeSnapshot.json/PoseScopeVerification.json으로 기존 포즈 PNG9장의 바이트가 바뀌지 않았음을 확인했다. 새 JangdanGlyphs/glyph-review 및meta만 작성했다. 씬/기존포즈/SO/폰트/런타임코드/이전image-review기록/다른담당소스를 변경하지 않았고 commit/staging도 없다.

Unity Import/실전배경과 HUD크기의 가독성/파티클 수명·색·정렬/Play Mode는 미검증이다. 사용자가 실제6장을 보고 글씨스타일과 음절별 이미지를 승인할 때까지 게임적용false를 유지한다.

## 전달

HandoffRecord.json에 이 채팅 내 결과 보고만 기록했다. 다른채팅 발송도구는 호출하지 않았고 새 사용자채팅도 만들지 않았다. 총괄01a0f5c1-93b1-7193-bc00-8d3dd6c426b4가 최종 결과와 경로를 직접 읽고 인수한다. 이번 글리프세트의 인수 확인은 아직 주장하지 않는다. 이 채팅 최종 답변에서 선택된 실제PNG6장을 표시하고 사용자 승인을 기다린다.
