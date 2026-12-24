"""Tests of the check command itself, with small programs in place of real checks."""
import contextlib
import io
import subprocess
import sys
import tempfile
import time
import unittest
from pathlib import Path
from unittest import mock

import check as command
from checking import patched_neki
from checking.catalog import Check, pick
from checking.picture import Area, Picture
from checking.places import Places
from checking.process import Ending
from checking.remote import Remote
from checking.report import explain
from checking.result import Result, problems_in
from checking.session import CannotRun, Session

NO_TEST = "No test matches the given testcase filter"
SKIPPED = "Passed!  - Failed:     0, Passed:    47, Skipped:     1, Total:    48"
FAILED_TEST = """  Failed NekiPlus.Tests.PpOrderTests.Ties [3 ms]
  Error Message:
   Assert.Equal() Failure
Expected: 1
Actual:   2
  Stack Trace:
     at somewhere
"""
DESKTOP_NAME = """
import ctypes
user = ctypes.windll.user32
name = ctypes.create_unicode_buffer(99)
desktop = user.GetThreadDesktop(ctypes.windll.kernel32.GetCurrentThreadId())
user.GetUserObjectInformationW(desktop, 2, name, 198, None)
print("PASS" if name.value == "nekiplus-checks" else "FAIL", name.value)
"""
CHILD = "import time,pathlib,sys; time.sleep(3); pathlib.Path(sys.argv[1]).touch()"


class CheckingTests(unittest.TestCase):
    def setUp(self) -> None:
        holder = tempfile.TemporaryDirectory(ignore_cleanup_errors=True)
        self.addCleanup(holder.cleanup)
        self.folder = Path(holder.name)

    def session(self, neki: Path = Path(sys.executable)) -> Session:
        places = Places(neki, self.folder, self.folder / "none.osr", "1", "bash", "powershell", self.folder / "ffmpeg.exe")
        work = Path(tempfile.mkdtemp(dir=self.folder))
        return Session(places, self.folder / "evidence", work)

    def run_code(self, code: str, limit: float = 30, must_fail: bool = False,
                 hidden: bool = False) -> Result:
        check = Check("sample/part", lambda room: [sys.executable, "-c", code],
                      limit=limit, must_fail=must_fail, hidden=hidden)
        return self.session().run(check)

    def test_a_check_that_passes(self) -> None:
        result = self.run_code("print('PASS one'); print('PASS two')")
        self.assertTrue(result.passed)
        self.assertEqual(result.proofs, 2)

    def test_a_fail_line_counts_even_when_the_exit_code_is_0(self) -> None:
        result = self.run_code("print('PASS one'); print('FAIL two got 3')")
        self.assertEqual(result.problems, ("FAIL two got 3",))

    def test_a_bad_exit_code_counts_even_when_every_line_passed(self) -> None:
        result = self.run_code("print('PASS one'); raise SystemExit(4)")
        self.assertIn("exit code 4", result.problems[0])

    def test_a_check_that_checked_nothing_fails(self) -> None:
        self.assertIn("nothing was checked", self.run_code("print('hello')").problems[0])
        self.assertIn("nothing was checked", problems_in(NO_TEST, Ending(0, 1), 30)[0])

    def test_skipped_tests_fail(self) -> None:
        self.assertEqual(problems_in(SKIPPED, Ending(0, 1), 30), ["1 tests were skipped"])

    def test_a_failed_test_shows_expected_and_actual(self) -> None:
        problem = problems_in(FAILED_TEST, Ending(1, 1), 30)[0]
        self.assertIn("PpOrderTests.Ties", problem)
        self.assertIn("Actual:   2", problem)
        self.assertNotIn("somewhere", problem)

    def test_a_hidden_check_has_a_desktop_of_its_own(self) -> None:
        self.assertEqual(self.run_code(DESKTOP_NAME, hidden=True).problems, ())
        self.assertFalse(self.run_code(DESKTOP_NAME).passed)

    def test_a_hidden_check_is_judged_like_any_other(self) -> None:
        failed = self.run_code("raise SystemExit(4)", hidden=True)
        self.assertIn("exit code 4", failed.problems[0])
        slow = self.run_code("import time; time.sleep(60)", limit=1, hidden=True)
        self.assertIn("time limit", slow.problems[0])

    def test_a_part_of_a_picture(self) -> None:
        low_row_first = b"".join(bytes([0, green, 0, 0]) for green in (30, 40, 10, 20))
        picture = Picture(2, 2, low_row_first)
        self.assertEqual(picture.part(Area(1, 0, 2, 1)).light, 20)
        self.assertEqual(picture.part(Area(0, 1, 2, 2)).light, 35)
        brighter = Picture(2, 2, low_row_first[:-3] + bytes([90, 0, 0]))
        self.assertTrue(picture.differs(brighter, Area(1, 0, 2, 1)))
        self.assertFalse(picture.differs(brighter, Area(0, 0, 1, 2)))

    def test_letters_that_need_shift(self) -> None:
        remote = mock.Mock(spec=Remote)
        Remote.type(remote, "aB")
        self.assertEqual(remote.press.call_args_list, [mock.call("a"), mock.call("shift", "B")])

    def test_a_slow_check_is_stopped_with_the_children_it_left_behind(self) -> None:
        late = self.folder / "late.txt"
        parent = f"import subprocess,sys; subprocess.Popen([sys.executable,'-c',{CHILD!r},{str(late)!r}])"
        code = f"import subprocess,sys,time; subprocess.run([sys.executable,'-c',{parent!r}]); time.sleep(60)"
        result = self.run_code(code, limit=1.5)
        self.assertIn("time limit", result.problems[0])
        time.sleep(3)
        self.assertFalse(late.exists())

    def test_killing_the_command_also_ends_what_it_started(self) -> None:
        late = self.folder / "late.txt"
        code = ("import sys; from pathlib import Path; from checking.process import run_command; "
                f"run_command([sys.executable, '-c', {CHILD!r}, {str(late)!r}], "
                f"Path({str(self.folder / 'out.txt')!r}), 60)")
        running = subprocess.Popen([sys.executable, "-c", code], cwd=Path(__file__).parent)
        time.sleep(1.5)
        self.assertTrue((self.folder / "out.txt").exists())
        running.kill()
        running.wait()
        time.sleep(3)
        self.assertFalse(late.exists())

    def test_a_control_must_find_something_wrong(self) -> None:
        self.assertTrue(self.run_code("print('FAIL x'); raise SystemExit(1)", must_fail=True).passed)
        self.assertFalse(self.run_code("print('PASS x')", must_fail=True).passed)
        self.assertFalse(self.run_code("raise SystemExit(1)", must_fail=True).passed)

    def test_a_check_without_what_it_needs_fails(self) -> None:
        check = Check("sample/part", lambda room: [], replay=True)
        self.assertIn("could not run", self.session().run(check).problems[0])
        plain = Check("sample/part", lambda room: [sys.executable, "-c", "print('PASS')"])
        missing = self.session(self.folder / "neki.exe").run(plain)
        self.assertIn("there is no neki", missing.problems[0])

    def test_a_failed_step_is_tried_once_and_told_to_every_check(self) -> None:
        session = self.session()
        make = mock.Mock(side_effect=CannotRun("the build step failed"))
        for _ in range(2):
            with self.assertRaises(CannotRun):
                session.once("patched neki", make)
        make.assert_called_once()

    def test_a_patched_neki_is_reused_only_for_the_same_code_and_neki(self) -> None:
        source, neki = self.folder / "source", self.folder / "neki.exe"
        code = source / "NekiAvatarPatch" / "Patch.cs"
        built = source / "NekiAvatarPatch" / "obj" / "made.cs"
        built.parent.mkdir(parents=True)
        for path in (code, built, neki):
            path.write_text("one")
        with mock.patch.object(patched_neki, "SOURCE", source):
            first = patched_neki.fingerprint(neki)
            built.write_text("two")
            self.assertEqual(patched_neki.fingerprint(neki), first)
            code.write_text("two")
            second = patched_neki.fingerprint(neki)
            neki.write_text("two")
            third = patched_neki.fingerprint(neki)
        self.assertEqual(len({first, second, third}), 3)

    def test_only_the_newest_patched_copies_are_kept(self) -> None:
        fresh = self.folder / "fresh"
        fresh.mkdir()
        (fresh / "neki.exe").write_text("patched")
        with mock.patch.object(patched_neki, "SHELF", self.folder / "shelf"):
            for name in "abcde":
                patched_neki.keep_copy(fresh, name)
                time.sleep(0.02)
            self.assertFalse(patched_neki.take_copy("a", self.folder / "out"))
            self.assertTrue(patched_neki.take_copy("e", self.folder / "out"))
            self.assertEqual(len(list((self.folder / "shelf").iterdir())), 3)
        self.assertEqual((self.folder / "out" / "neki.exe").read_text(), "patched")

    def test_a_check_waits_for_the_player_to_close_neki(self) -> None:
        check = Check("sample/part", lambda room: [], neki_closed=True)
        with mock.patch("checking.session.neki_is_open", return_value=True):
            self.assertIn("neki is open", self.session().run(check).problems[0])

    def test_one_failed_check_decides_the_exit_code(self) -> None:
        good = Check("sample/good", lambda room: [sys.executable, "-c", "print('PASS')"])
        bad = Check("sample/bad", lambda room: [sys.executable, "-c", "print('FAIL')"])
        with contextlib.redirect_stdout(io.StringIO()):
            self.assertEqual(command.run_all([good], self.session(), ""), 0)
            self.assertEqual(command.run_all([bad, good], self.session(), ""), 1)

    def test_a_wrong_name_runs_nothing_and_exits_2(self) -> None:
        words = ["check.py", "nope"]
        with mock.patch.object(sys, "argv", words), mock.patch("check.run_all") as run_all:
            with mock.patch("sys.stdout", io.TextIOWrapper(io.BytesIO())):
                self.assertEqual(command.main(), 2)
        run_all.assert_not_called()

    def test_names_pick_a_part_a_feature_or_all(self) -> None:
        self.assertEqual([check.name for check in pick(["score-links/unit"])[0]], ["score-links/unit"])
        self.assertEqual(len(pick(["score-links", "score-links/unit"])[0]), 3)
        self.assertEqual(pick(["nope", "unit"])[1], ["nope"])
        everything = [check.name for check in pick(["all"])[0]]
        self.assertIn("unit", everything)
        self.assertNotIn("score-links/unit", everything)

    def test_a_failure_says_how_to_run_it_again(self) -> None:
        text = explain(Result("a/b", 0, 1.0, ("FAIL x",), Path("out.txt")), " --speed 1")
        self.assertIn("evidence: out.txt", text)
        self.assertIn("again: python src/tests/check.py a/b --speed 1", text)


if __name__ == "__main__":
    unittest.main()
