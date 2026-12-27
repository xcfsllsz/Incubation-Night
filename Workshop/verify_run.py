"""Verify a -rehearse run or a real-time -rehearse -soundcheck capture.

    python Workshop/verify_run.py Proof/main/Proof
    python Workshop/verify_run.py Proof/alternate/Proof
    python Workshop/verify_run.py Proof/audio/Proof --mix

The rehearsal log identifies the route and mode. --mix additionally rejects a
normal playthrough in an audio QA folder. Only Python's standard library is used.
"""
import argparse
from array import array
from collections import Counter
from pathlib import Path
import re
import sys
import wave


def require(condition, message):
    if not condition:
        raise ValueError(message)


def ordered(events, expected):
    cursor = 0
    for marker in expected:
        while cursor < len(events) and not re.match(re.escape(marker) + r"(?: |$)", events[cursor]):
            cursor += 1
        require(cursor < len(events), f"Missing or out of order: {marker}")
        cursor += 1


def read_run(folder):
    trace = (folder / "Rehearsal.log").read_text(encoding="utf-8-sig")
    events = re.findall(r"^\[Rehearsal\]\s+[\d.,]+s\s+[\d.,]+g\s+(.+)$", trace, re.M)
    require(events and events[0].startswith("START"), "No rehearsal start")
    alternate = events[0].startswith("START ALT")
    route = folder.parent.name.lower()
    if route in ("main", "alternate"):
        require(alternate == (route == "alternate"), f"Wrong route in {folder}")
    for event in events:
        require(not event.startswith(("MISSING ", "BLOCKED ", "TIMED OUT ", "EXIT 1", "EXIT 2")), event)
    require(events[-1].startswith("EXIT 0 ") and events[-2].startswith("COMPLETE "),
            "Rehearsal did not finish: " + events[-1])

    player = folder.parent / "Player.log"
    if player.is_file():
        runtime = player.read_text(encoding="utf-8-sig", errors="replace")
        error = re.search(r"^(?:\w+(?:\.\w+)*Exception:|Unavailable cue |Mix capture overflow"
                          r"|Error loading scene|The referenced script .*is missing).*", runtime, re.M)
        require(not error, error[0][:240] if error else "")

    lines = Path(__file__).with_name("night.txt").read_text(encoding="utf-8-sig")
    script = re.findall(r"^(n\d{3})\|", lines, re.M)
    require(script and len(set(script)) == len(script), "Empty script or duplicate cue in night.txt")
    bank = next((event for event in events if event.startswith("BANK ")), "")
    count = len(script)
    require(bank == f"BANK {count} WAV / {count} spoken lines",
            f"Voice bank mismatch, expected {count} recordings and cues, got {bank}")
    voices = [event.split()[1] for event in events if event.startswith("VOICE ")]
    unexpected = set(voices) - set(script)
    require(not unexpected, f"Unknown cue(s): {sorted(unexpected)}")
    reply = "n811"
    require(voices[-2:] == (["n810", reply] if "MIX BEGIN" in trace else ["n828","n829"]), f"Wrong final voices: {voices[-2:]}")
    dry = [event.split()[1] for event in events
           if event.startswith("VOICE ") and "worldOff=True dry=True" in event]
    require(dry == ["n810", reply], f"Expected two isolated closing lines, got {dry}")
    return events, alternate, voices, set(script)


def verify_play(folder, events, alternate, voices, script):
    route = "CURED"
    chapters = [int(e.split()[1]) for e in events if e.startswith("CHAPTER ")]
    require(chapters == list(range(1, 9)), f"Bad chapter order: {chapters}")
    pieces = [int(e.split()[1]) for e in events if e.startswith("PIECE ")]
    require(pieces == list(range(1, 7)), f"Incomplete drawing: {pieces}")
    require([e.split()[1] for e in events if e.startswith("ROUTE ")] == [route],
            f"Expected exactly one ROUTE {route}")
    treated = [e.split()[1] for e in events if e.startswith("TREATED ")]
    require(treated == ["003", "009", "017"], f"Unexpected interventions: {treated}")
    access = [e.split()[1] for e in events if e.startswith("ACCESS ")]
    require(access == (["WITHDRAW", "SIGNED"] if alternate else ["SIGNED"]),
            f"Unexpected archive decisions: {access}")

    # A completed screen alone is insufficient. Verify resets and actual
    # progress through each interaction before its result was accepted.
    modes = "trace3 cure3 fuse trace9 cure9 trace17 cure17 calibrate cure712".split()
    completed = [e.split()[1] for e in events if e.startswith("CLINIC ")]
    require(completed == modes, f"Unexpected clinical sequence: {completed}")
    for mode in modes:
        checks = ["PANEL med_" + mode, f"SHOT UI_{mode}.jpg"]
        if alternate and mode!='cure712':
            checks.append(("CANCEL HOLD " if mode.startswith("cure") else "RECHECK ") + mode)
        if mode == "calibrate":
            checks.append("ARCHIVE LABELS 16 31 42")
        checks += [f"SHOT UI_{mode}_result.jpg", f"CLINIC {mode} OK retries={int(alternate and mode!='cure712')}"]
        ordered(events, checks)

    def lines(first, last):
        return [f"VOICE n{i}" for i in range(first, last + 1)]

    request = ["USE history", "VOICE n718", "PANEL clearance", *lines(719, 722), "SHOT 07_Consent.jpg"]
    query = request
    if alternate:
        query = [*request, "ACCESS WITHDRAW", "VOICE n725", "SHOT 07_Sealed.jpg",
                 "USE verify", "PANEL review", *request, "SIGNATURE RESET"]
    timeline = [
        "SHOT 00_Title.jpg", "SHOT 00_Settings.jpg", "CHAPTER 1", "USE entryScan",
        "PANEL intake", *lines(109, 114), "VOICE n104", "SHOT 01_Baseline.jpg", "VOICE n105",
        "CHAPTER 2", "VOICE n202", "VOICE n212", "CLINIC trace3", "CLINIC cure3",
        "TREATED 003", "VOICE n218", "VOICE n202", "VOICE n212", "VOICE n224", "VOICE n225",
        "CHAPTER 3", "USE power", "CLINIC fuse", "VOICE n317", "CLINIC trace9", "VOICE n315",
        "VOICE n501", "VOICE n502", "CLINIC cure9", "TREATED 009", "VOICE n503",
        "CHAPTER 4", "VOICE n508", "VOICE n512",
        "CHAPTER 5", "USE closet", "SHOT 05_Wardrobe.jpg", "VOICE n617", "VOICE n616", "PIECE 1", "PIECE 6", "VOICE n606",
        "USE wax", "USE wax", "USE reply", "VOICE n610", "VOICE n618",
        "CHAPTER 6", "VOICE n708", "CLINIC trace17", "CLINIC cure17", "TREATED 017",
        "VOICE n711", *lines(801,803), *lines(813,814), "VOICE n712", *lines(730,731),
        "PANEL outgoing", "WRIST POSITIVE", "VOICE n809","SHOT 06_Positive.jpg", *lines(732,733),
        "USE lift", "CHAPTER 7", "PURSUIT BEGIN","SHOT 07_Unit.jpg","USE relay","PURSUIT SEALED",
        "SHOT 07_Beam.jpg", *(["PURSUIT RETRY SCREEN"] if alternate else []),
        "PURSUIT CLEAR","SHOT 07_Run.jpg","USE shutter","PURSUIT EXIT",
        "VOICE n740","USE history","PANEL preaccess","VOICE n316","USE caseA","VOICE n402",
        "USE caseB","VOICE n403","USE verify","CLINIC calibrate","PANEL found31", *lines(741,742),
        *query, "ACCESS SIGNED", "VOICE n723", "VOICE n724","SHOT 07_Signed.jpg","PANEL past1",*lines(404,419),
        "VOICE n726","PANEL past2","PANEL past3","USE verify","VOICE n420","PANEL past4","VOICE n421",
        "USE history", "VOICE n112","VOICE n113", "VOICE n727", "PANEL imprint", *lines(611, 614),
        "SHOT 07_Pencil.jpg", "VOICE n705", "VOICE n615",
        "CHAPTER 8", "USE history", "VOICE n820", "VOICE n810","SHOT 08_Call.jpg",
        "VOICE n811", "SHOT 08_Reply.jpg","VOICE n821","DETENTION","SHOT 08_Capture.jpg",
        "SHOT 08_Lens.jpg","VOICE n822","VOICE n823","CLINIC cure712","FORCED 0712",*lines(824,827),
        "PANEL cleared","VOICE n828","SHOT 08_Negative.jpg","WRIST NEGATIVE","VOICE n829","ROUTE CURED","ENDING",
    ]
    ordered(events, timeline)
    taps=[e.split() for e in events if e.startswith("KNOCK ")]
    require([int(t[1]) for t in taps]==[1,5,5,5,6,6,8,8], "Unexpected knock or missing reply")
    for _,chapter,clip,count,rate in taps:
        require(clip in ("knock","knock2") and .19 < int(count)/int(rate) < .32,
                f"Chapter {chapter}: expected a single tap, got {clip} ({count} frames at {rate} Hz)")
    ordered(events, ["VOICE n607", "KNOCK 5", "KNOCK 5", "KNOCK 5", "VOICE n608",
        "VOICE n814", "KNOCK 6", "KNOCK 6", "VOICE n712",
        "SHOT 08_Return.jpg", "KNOCK 8", "KNOCK 8", "VOICE n829"])
    # A second, correctly timed playback must not hide an early disclosure.
    expected = Counter(e.split()[1] for e in timeline if e.startswith("VOICE "))
    played = Counter(voices)
    for cue, count in expected.items():
        require(played[cue] == count, f"Expected {count} plays of {cue}, got {played[cue]}")
    require(sum(e.startswith("PANEL past4 ") or e == "PANEL past4" for e in events) == 1,
            "Original case file must appear exactly once after signature")

    other = set() if alternate else {"n725"}
    require(played["n216"]==played["n217"]==(2 if alternate else 3),"Wrong recorder choice")
    require(not any(e.startswith("CANCEL HOLD cure712") for e in events), "Forced hold wrongly cancellable")
    require(played["n825"]==1 and played["n810"]==1,"Missing either before or after treatment")
    missing = script - set(voices) - other
    require(not missing, f"Skipped dialogue: {sorted(missing)}")
    require(not set(voices) & other, f"Dialogue from wrong route: {sorted(set(voices) & other)}")

    shots = {e[5:] for e in events if e.startswith("SHOT ")}
    for name in shots:
        require(name == Path(name).name and name.endswith(".jpg"), f"Unexpected screenshot name: {name}")
        image = (folder / name).read_bytes()
        require(image.startswith(b"\xff\xd8") and image.endswith(b"\xff\xd9") and len(image) > 1024,
                f"Missing or damaged screenshot: {name}")
    print(f"PASS {route} | 8 chapters | 9 consoles | 6 pieces | {len(voices)} cues | {len(shots)} shots")


def verify_mix(folder, events, alternate, voices):
    reply = "n811"
    archive = [] if alternate else [f"n{i}" for i in range(718,725)]
    require(voices == ["n101", "n103", *archive, "n810", reply], f"Unexpected mix cues: {voices}")
    marks = {}
    durations = {}
    for event in events:
        match = re.match(r"MIX (BEGIN|BLACK|END) frame=(\d+)", event)
        cue = re.match(r"MIX CUE (n\d+) frame=(\d+) rate=(\d+) samples=(\d+)", event)
        if match:
            marks[match[1]] = int(match[2])
        elif cue:
            marks[cue[1]] = int(cue[2])
            require(int(cue[3]) > 0 and int(cue[4]) > 0, f"Empty clip {cue[1]}")
            durations[cue[1]] = int(cue[4]) / int(cue[3])
    order = ["BEGIN", "n101", "n103", *archive, "BLACK", "n810", reply, "END"]
    require(list(marks) == order, f"Bad recording markers: {list(marks)}")
    require(all(marks[b] > marks[a] for a, b in zip(order, order[1:])),
            "No advancing DSP clock. Run with an audio device, without -batchmode or -nographics.")
    with wave.open(str(folder / "Mix.wav"), "rb") as src:
        rate = src.getframerate()
        require(src.getsampwidth() == 2 and src.getnchannels() == 2 and rate > 0, "Expected 16-bit stereo")
        require(src.getnframes() == marks["END"], "Mix.wav does not match the current run")
        data = src.readframes(src.getnframes())
        require(len(data) == 4 * marks["END"], "Truncated Mix.wav")
    positions = {key: count / rate for key, count in marks.items()}

    def segment(start, end):
        return data[4 * round(start * rate):4 * round(end * rate)]

    def audible(label, start, end):
        samples = array("h", segment(start, end))
        if sys.byteorder != "little":
            samples.byteswap()
        require(len(samples) > rate * .25 and sum(abs(v) > 24 for v in samples) > rate * .03,
                f"Inaudible or missing {label} at {start:.2f}s")
        require(max(samples) < 32767 and min(samples) > -32768, f"Clipping in {label}")

    audible("room tone", positions["BEGIN"] + .45, positions["n101"] - .15)
    for key in voices:
        start = positions[key]
        audible(key, start, start + durations[key])

    if archive:
        boundaries = [int(m[1]) for event in events if (m := re.match(r"AUDIO ARCHIVE (?:START|END) frame=(\d+)", event))]
        require(len(boundaries) == 2 and boundaries[0] < marks["n718"] < marks["n724"] < boundaries[1], "Wrong archive mix")
        require(positions["n723"] - positions["n722"] - durations["n722"] > 2, "Missing consent pause")
        start, end = boundaries
        with wave.open(str(folder / "Archive.wav"), "wb") as clip:
            clip.setparams((2,2,rate,0,"NONE","not compressed"))
            clip.writeframes(data[start*4:end*4])

    # Exclude buffer/Update latency at the edges, then require exact PCM zero
    # on both channels throughout all three pauses, including the ending tail.
    quiet = []
    for key, following, wait in [("BLACK", "n810", 3.8), ("n810", reply, 4.5), (reply, "END", 4)]:
        start = positions[key] + durations.get(key, 0) + .30
        end = positions[following] - .15
        require(end - start >= wait - .75, f"Pause after {key} too short ({end-start:.2f}s guarded)")
        require(not any(segment(start, end)), f"Audio leak after {key} at {start:.2f}..{end:.2f}s")
        quiet.append(f"{end - start:.2f}s")
    print(f"PASS MIX {reply} | {rate} Hz stereo | {positions['END']:.2f}s | exact silence {', '.join(quiet)}")


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("folder", type=Path, help="Directory containing Rehearsal.log")
    parser.add_argument("--mix", action="store_true", help="Require a real-time Mix.wav run")
    args = parser.parse_args()
    folder = args.folder.resolve()
    try:
        events, alternate, voices, script = read_run(folder)
        if any(e.startswith("MIX BEGIN ") for e in events):
            verify_mix(folder, events, alternate, voices)
        else:
            require(not args.mix, "Expected -rehearse -soundcheck")
            verify_play(folder, events, alternate, voices, script)
    except (OSError, ValueError, IndexError, wave.Error, EOFError) as error:
        print(f"FAIL {folder}: {error}", file=sys.stderr)
        return 1
    return 0


if __name__ == "__main__":
    sys.exit(main())
