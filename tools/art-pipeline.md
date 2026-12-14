# Hell Coup 아트 작업 설정

원본 Unity 프로젝트에서 실행한다. Codex가 작업을 분배하고, 결과를 확인한 뒤 원본에 반영하고 빌드한다.

```powershell
python tools/art_dispatch.py doctor
python tools/art_dispatch.py plan _art/dispatch/room-art.json
python tools/art_dispatch.py run _art/dispatch/room-art.json --workers 2
```

- 역할 `2d`는 Google 계정으로 로그인한 Antigravity CLI에서 내장 Nano Banana를 호출한다. 별도 Gemini API를 쓰기로 했을 때만 로컬 환경에 키를 설정하고 `--allow-image-api`를 붙인다.
- 역할 `3d`는 Claude Code에서 프로젝트의 Blender MCP 설정을 사용한다. Blender가 꺼져 있으면 설치된 Blender로 `--factory-startup --python tools/start_blender_mcp.py`를 실행한다. 이 실행은 로컬 주소에서만 연결을 받는다.
- 역할 `sprite`은 Claude와 Sprite Gen으로 캐릭터와 크리처를 도트 스프라이트로 변환한다.
- 역할 `background`는 Claude와 Pixelcore로 배경을 만든다. 원경·중경·근경 파일과 수정 가능한 소스를 납품한다.
- 한 작업이 다른 작업의 이미지를 받아야 하면 선행 작업의 결과를 확인한 후 그 파일을 다음 작업의 `inputs`로 지정한다. 각각 독립된 작업은 동시에 실행한다.
- 각 배치의 `_art/dispatch` 폴더에서 `status.json`과 작업 결과를 확인할 수 있다.

