# 비나리 3D 맵 Viewer 테스트

Unity 6000.3.10f1과 Node.js 24가 필요합니다. 팀원 PC에서 NGS Viewer를 실행하고 Space 연결 및 비나리 맵·배경 동기화를 완료하세요. Unity에서 `Assets/TeamPreview/BinariViewer3D/BinariPublishedMap3D.unity`를 열고 Play를 누릅니다.

- WASD 또는 방향키 이동, Shift 달리기, 포털 근처 F.
- 지도, 포털, 배경 및 사용 가능한 이동 프레임은 같은 PC의 Viewer 5281에서 읽습니다. 프로젝트에는 원본 자산이나 로그인 정보가 없습니다. 캐릭터 자산이 아직 없으면 민트색 테스트 표시로 이동과 충돌을 검증할 수 있습니다.
- 콜라이더는 Play 중에 생성됩니다. Play가 끝나면 임시 스냅샷을 정리합니다.
- Viewer가 준비되지 않거나 게시 맵이 3D가 아니면 Play를 중단하고 알려줍니다.
