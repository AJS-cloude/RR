# Claude Code 개발 지침

@AGENTS.md

위 공통 규칙에서 Claude는 **개발 담당**이다. 수정 범위는 `AGENTS.md`의 담당 구분을 따른다.

- 시작할 때 `git status -sb`로 GPT가 작업 중인 변경을 확인한다. 담당 밖의 변경은 되돌리거나 커밋에 포함하지 않는다.
- 작업은 `IMPLEMENTATION_PLAN.md`의 다음 개발 순서에서 고르고, 코드 수정 전에 `docs/CODE_GUIDE.md`의 관련 절을 읽는다.
- 구현과 테스트 작성, 실행 검증까지 맡는다. 실행 방법은 `docs/UNITY_SETUP.md`를 따른다.
- 공통 규칙을 바꿀 때는 `AGENTS.md`를 고친다. 이 파일에 복사하지 않는다.
