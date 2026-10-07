# 서진 포즈 정체성과 검토 계약

영문 원본: IdentitySpec.md. Task: 전투 공통 이미지 검토, 2026-10-01. 사용자 승인 대기이며 런타임에 연결하지 않는다.

character_seojin_1.asset에서 오른쪽 idle 클립과 실제 frame-00.png를 추적했다. 기존 full-body portrait를 복장 세부 참고로 함께 사용한다. 각 생성 담당자는 두 파일을 view_image로 보고 모든 포즈의 referenced_image_paths에 포함한다.

서진 1형은 수염 없는 젊은 한국 남성 검사다. 검은 상투와 회색 머리끈, 작은 검은 눈, 짙은 눈썹, 약 5.5등신의 비율을 유지한다. 아이보리/회갈색 수채 도포, 청회색 깃과 긴 허리띠, 갈색 바지, 흰 종아리 끈과 납작한 신발이다. 왼쪽 어깨(참고 이미지의 오른쪽)의 갈색 찰갑, 왼쪽 허리의 작은 주머니, 검집과 한 자루의 곡도만 유지한다.

각 장은 오른쪽을 보는 약간 높은 3/4 시점, 같은 먹선/수채 화풍과 캐릭터 크기, 1536x1536 요청 캔버스, 실제 투명 배경이다. 전체 몸과 무기를 여백 안에 넣는다. 실측 크기는 생성 후 확인한다. 글씨/구음/HUD/배경/바닥/프레임/적을 굽지 않는다. CLI나 Python 이미지 편집으로 대체하지 않는다.

덩=active_5 hit0 끌어모으기, 기=active_6 hit0 기세 시동, 덕=active_7 hit1 연계타, 쿵=active_5 hit1 강한 후속타, 더=active_8 hit0 연타 시작, 러=active_8 hit1/2/3에 재사용하는 빠른 검격이다. 러의 roll은 반복 구음을 뜻하며 구르기 동작이 아니다. 실제 jangdan 프레임은 추가 포즈 참고로 확인한다.

A 담당은 덩/기/덕과 Art/ReviewRequests/SeojinPoses/A 및 Data/image-review/poses-a, B 담당은 쿵/더/러와 대응 B/poses-b, UI 담당은 RhythmUI와 ui 폴더만 작성한다. 각 이미지 원본을 그대로 복사하고 프롬프트, 실측/alpha 검사, 새 GUID의 PNG meta와 새 폴더 meta를 남긴다. Single Sprite fileID 21300000, PPU100 의도는 Unity Import 전에는 미검증이다. 루트 담당은 공통 부모 meta와 취합/전달 기록을 맡는다. 기존 씬/코드/Sprite/SO는 수정하지 않는다.
