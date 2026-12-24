# check command

`src/tests/check.py` runs any check by name and tells the truth about it.

## Claims
- **C1**: a part, a feature or `all` picks the right checks. a wrong name runs
  nothing and exits 2.
- **C2**: it exits 0 only if every chosen check ran, checked at least one thing
  and passed. a `FAIL` line, a bad exit code, a skipped test, a filter that
  matches no test and a missing neki or replay all exit 1.
- **C3**: a build or patch that fails is named, with the compiler's own error.
- **C4**: a check past its time limit is stopped, together with every program
  it started, also when the one in between has already closed. the same
  happens when the command itself is killed.
- **C5**: a failure shows what was expected and seen, the evidence and the
  command to run it again.
- **C6**: a hidden check runs on a desktop of its own and is judged the same.
- **C7**: it never closes or changes a neki the player has open.

## Checks
### C1, C2, C4, C5, C6
- run: `python src/tests/test_checking.py`. expect 22 tests, `OK`, exit code 0.
- control: in `checking/result.py` return `[]` from `problems_in`. it exits 1.
  run it directly for this: a broken command cannot judge itself.
### C2, C3, C5 on real checks
work in a copy of the repo and undo each change after its run.
- `friend-ranking/unit`: in `FriendBoard.BestOf` keep the first score.
- `global-ranking-pp/patched`: remove both `ForgetBeforeDelete` calls in
  `DeletedScorePatch.cs`.
- `neki-avatar-gate/patched`: take the `\z` end off `AvatarUrlPattern`.
- `friend-ranking/patched`: leave out a semicolon in `NekiPatcher.cs`.
- expect: exit code 1 every time and the broken thing named.
### C7
- run `launch-progress/launch` with neki open. expect "neki is open", exit code
  1, and neki still running.
