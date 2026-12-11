# 파이썬으로 C# 파일을 고칠 때 원래 줄바꿈(CRLF)을 유지한다

- 날짜: 2026-12-11
- 태그: b221, tooling, line-endings, workflow
- 실수: `ExplorationMinimap.cs`를 파이썬 스크립트로 여러 군데 바꾸면서 텍스트 모드로 읽고 `newline=''`로 써서, 작업 사본의 CRLF가 전부 LF로 바뀌었다. git은 정규화로 diff를 작게 보여 줘서 `file` 명령으로 확인하기 전까지 몰랐다.
- 원인: 파이썬 텍스트 모드는 읽을 때 `\r\n`을 `\n`으로 바꾼다. 쓸 때 원래 줄바꿈을 되살리지 않았다.
- 다음부터 할 일: 스크립트로 소스를 고칠 때는 바이트로 읽어 CRLF 여부를 기억하고, 같은 줄바꿈으로 다시 쓴다. 고친 뒤 `file <경로>`로 "with CRLF line terminators"가 그대로인지 본다.
- 관련: B-221 `ExplorationMinimap.cs`
