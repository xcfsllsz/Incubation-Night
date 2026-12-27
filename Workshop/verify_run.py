"""Verify a -rehearse run or a real-time -rehearse -soundcheck capture.

    python Workshop/verify_run.py Proof/main/Proof
    python Workshop/verify_run.py Proof/alternate/Proof
    python Workshop/verify_run.py Proof/audio/Proof --mix
    python Workshop/verify_run.py Proof/teacher/Proof --teacher
    python Workshop/verify_run.py Proof/home-main/Proof --home
    python Workshop/verify_run.py Proof/WardRun/short/main/Proof --ward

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


MIX_INTERCOM = {"n209": 3, "n306": 9, "n704": 17}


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


def verify_intercom(events, roles, mix):
    chapter = 0
    for event in events:
        if event.startswith("CHAPTER "):
            chapter = int(event.split()[1])
        if not event.startswith("VOICE "):
            continue
        fields = event.split()
        cue = fields[1]
        # Chapter 5 is the residence. The archive recollection and black
        # call also use role 017, but neither comes through the ward speaker.
        if mix:
            expected = MIX_INTERCOM.get(cue, 0)
        elif chapter in (1, 2, 3, 4, 6) and roles[cue] in ("003", "009", "017"):
            expected = int(roles[cue])
        else:
            expected = 0
        channels = [field for field in fields if field.startswith("intercom=")]
        require(channels == [f"intercom={expected}"],
                f"{cue}: expected intercom={expected}, got {channels}")


def read_run(folder, teacher=False, home=False, ward=False):
    trace = (folder / "Rehearsal.log").read_text(encoding="utf-8-sig")
    events = re.findall(r"^\[Rehearsal\]\s+[\d.,]+s\s+[\d.,]+g\s+(.+)$", trace, re.M)
    require(events and events[0].startswith("START"), "No rehearsal start")
    alternate = events[0].startswith("START ALT")
    route = folder.parent.name.lower()
    if route in ("main", "alternate"):
        require(alternate == (route == "alternate"), f"Wrong route in {folder}")
    for event in events:
        require(not event.startswith(("BREACH", "MISSING ", "BLOCKED ", "TIMED OUT ", "EXIT 1", "EXIT 2")), event)
    require(events[-1].startswith("EXIT 0 ") and events[-2].startswith("COMPLETE "),
            "Rehearsal did not finish: " + events[-1])

    player = folder.parent / "Player.log"
    if player.is_file():
        runtime = player.read_text(encoding="utf-8-sig", errors="replace")
        error = re.search(r"^(?:\w+(?:\.\w+)*Exception:|Unavailable cue |Mix capture overflow"
                          r"|Error loading scene|The referenced script .*is missing).*", runtime, re.M)
        require(not error, error[0][:240] if error else "")

    lines = Path(__file__).with_name("night.txt").read_text(encoding="utf-8-sig")
    entries = re.findall(r"^(n\d{3})\|([^|\r\n]*)\|([^|\r\n]*)", lines, re.M)
    script = {key: role for key, role, _ in entries}
    require(script and len(script) == len(entries) and all(script.values()),
            "Empty script, missing role or duplicate cue in night.txt")
    bank = next((event for event in events if event.startswith("BANK ")), "")
    count = len(script)
    require(bank == f"BANK {count} WAV / {count} spoken lines",
            f"Voice bank mismatch, expected {count} recordings and cues, got {bank}")
    voices = [event.split()[1] for event in events if event.startswith("VOICE ")]
    unexpected = set(voices) - set(script)
    require(not unexpected, f"Unknown cue(s): {sorted(unexpected)}")
    mix = any(e.startswith("MIX BEGIN ") for e in events)
    verify_intercom(events, script, mix)
    if teacher or home or ward:
        chapters, option = (["6", "7"], "ward") if ward else (["3"], "teacher") if teacher else (["5"], "home")
        require(not mix and [e.split()[1] for e in events if e.startswith("CHAPTER ")] == chapters,
                f"Expected -rehearse -{option}check")
        return events, alternate, voices, set(script)
    call = ["n810", "n811"]
    retest = ["n830", "n832"]
    require(voices[-2:] == (call if mix else retest), f"Wrong final voices: {voices[-2:]}")
    dry = [event.split()[1] for event in events
           if event.startswith("VOICE ") and "worldOff=True dry=True" in event]
    require(dry == (call if mix else call + retest), f"Wrong voices in the dark: {dry}")
    if not mix:
        require([script.get(key) for key in ("n830", "n831", "n832")] == ["医护", "我", "我"],
                "The same clinician must ask both questions and the patient must give both answers")
        text = {key: line.strip() for key, _, line in entries}
        require(all(text[key] for key in retest + ["n831"]) and text["n831"] != text["n832"],
                "Expected a spoken question and two different answers")
    return events, alternate, voices, set(script)


def verify_bedside(events):
    # From capture onward the player is the patient. Only the second question
    # and answer are heard without the room, even though the question repeats.
    bedside = events[events.index("SHOT 08_Lens.jpg"):]
    require(not any(e.startswith(("SEEK ", "USE ", "PANEL ", "CLINIC ", "LINK ", "WRIST NEGATIVE"))
                    for e in bedside), "Interactive console or return to duty after capture")
    require(sum(e.startswith("TREATMENT ") for e in bedside) == 1, "Expected one bedside intervention")
    dialogue = [e for e in bedside if e.startswith("VOICE ")]
    require([e.split()[1] for e in dialogue] == ["n830", "n831", "n830", "n832"],
            "Expected the same question with two different answers")
    require(all("worldOff=False" in e for e in dialogue[:2])
            and all("worldOff=True dry=True" in e for e in dialogue[2:]),
            "Bedside audio must cut to silence before the repeated question")


def verify_teacher(consult, alternate):
    require([event.split()[1] for event in consult if event.startswith("SEEK ")] ==
            ["p9", "drawer", "unit9", "p9", "unit9"], "Unexpected detour during 009's consultation")
    require(not any(e.startswith(("SHOT 03_Alarm", "SHOT 03_Scan")) for e in consult),
            "Obsolete outage sequence")
    # She only learnt about the reader yesterday. Let the player find his
    # receipt before the doctor answers her question and she smiles.
    expected = [305,306,307,308,318,319,320,309,310,311,312,313,321,314,317,315,501,502,503]
    require([e.split()[1] for e in consult if e.startswith("VOICE ")] == [f"n{i}" for i in expected],
            "Unexpected dialogue in 009's consultation")
    retries = int(alternate)
    ordered(consult, [
        "CHAPTER 3", "USE p9", "LINK 009", "VOICE n319", "SHOT 03_Yesterday.jpg",
        "VOICE n320", "USE drawer", "PANEL receipts", "SHOT UI_receipts.jpg",
        "SHOT UI_receipts_2book.jpg", "LINK 009", "VOICE n313", "VOICE n321",
        "VOICE n314", "SHOT 03_Teacher.jpg", "VOICE n317", f"CLINIC trace9 OK retries={retries}",
        "VOICE n315", "VOICE n502", f"CLINIC cure9 OK retries={retries}", "TREATED 009", "VOICE n503"])


def verify_home(home, alternate, script):
    require(not {"n516", "n603", "n604", "n605", "n703", "n706"} & script,
            "Retired return-letter dialogue in voice bank")
    require(not {"n614", "n615", "n616", "n702", "n705"} & script, "Old drawing dialogue in voice bank")
    require(not any(e.startswith(("PIECE ", "SHOT 05_Torn", "SHOT 05_Scraps", "SHOT 05_Restored"))
                    for e in home), "Obsolete torn drawing")
    require([e.split()[1] for e in home if e.startswith("PANEL ")] == ["keepsake"],
            "Expected one inspection of the intact drawing")
    require([e.split()[1] for e in home if e.startswith("USE ")] ==
            ["tin", "wax", "wax", *(["pipe"] if alternate else []), "reply"],
            "Examine the tin, check the wall, knock as a child, then search outside")
    require(sum(e.startswith("KNOCK ") for e in home) == 3, "Expected two knocks and one answer")
    timeline = [
        "CHAPTER 5", "VOICE n601", "SHOT 05_Home.jpg", "SEEK tin", "USE tin",
        "SHOT 05_Tin.jpg", "VOICE n602", "SHOT 05_Keepsakes.jpg", "PANEL keepsake",
        "SHOT UI_keepsake.jpg",
        *([] if alternate else ["VOICE n617", "VOICE n619", "SHOT 05_Sleeve.jpg"]),
        "SEEK wax", "USE wax", "SHOT 05_Marks.jpg", "VOICE n606", "SHOT 05_Bed.jpg",
        "SEEK wax", "VOICE n607", "USE wax", "SHOT 05_Knock.jpg", "KNOCK 5", "KNOCK 5",
        "KNOCK 5", "VOICE n608", "SEEK reply", "USE reply", "SHOT 05_Chair.jpg",
        "VOICE n609", "VOICE n610", "SHOT 05_Sentinel.jpg", "VOICE n618"]
    require([e.split()[1] for e in home if e.startswith("VOICE ")] ==
            [e.split()[1] for e in timeline if e.startswith("VOICE ")], "Unexpected dialogue at home")
    ordered(home, timeline)


def lines(first, last):
    return [f"VOICE n{i}" for i in range(first, last + 1)]


def verify_ward(events, alternate, short=False):
    # Check real interaction positions. A camera cut to the lift is insufficient.
    def use_depths(name):
        return [float(e.rsplit(",", 1)[1].rstrip(")")) for e in events if e.startswith(f"USE {name} ")]
    visits_expected = 1 if short else 2
    visits = use_depths("glass")
    require(len(visits) == visits_expected and min(visits) > 59, f"Unexpected visits to the far ward: {visits}")
    exits = use_depths("exitScan")
    require(len(exits) == visits_expected and abs(exits[-1]) < 2, f"Missing staff exit check at the door: {exits}")
    lift = use_depths("lift")
    require(len(lift) == 1 and lift[0] > 60 and lift[0] - exits[-1] > 58,
            f"Expected a sprint from the reader to the far lift: {exits[-1]} to {lift}")
    aboard = [float(e.rsplit(",", 1)[1].rstrip(")")) for e in events if e.startswith("WARD ABOARD ")]
    require(len(aboard) == 1 and aboard[0] > 65, f"Controller did not enter the lift: {aboard}")
    for marker in ("TREATED 017", "PANEL outgoing", "WRIST POSITIVE", "WARD LOCKDOWN", "WARD UNIT"):
        require(sum(e.startswith(marker + " ") for e in events) == 1, f"Expected a single {marker}")
    starts = [float(e.rsplit(",", 1)[1].rstrip(")")) for e in events if e.startswith("SEEK lift ")]
    require(len(starts) == 1 + int(alternate) and all(abs(z) < 2 for z in starts),
            f"Each attempt must start at the exit reader: {starts}")
    require(sum(e.startswith("PURSUIT RETRY WARD ") for e in events) == int(alternate)
            and events.count("SHOT 06_Caught.jpg") == int(alternate), "Wrong ward capture count")
    timeline = [
        "CHAPTER 6", "USE glass", "LINK 017", "SHOT 06_Drawing.jpg", "VOICE n701", "VOICE n704",
        *lines(734,736), "SHOT 06_Offer.jpg", *lines(707,708), "CLINIC trace17", "CLINIC cure17", "TREATED 017",
        "VOICE n711", *lines(801,803), "SHOT 06_Thanks.jpg", *lines(813,814), "VOICE n712",
        "SEEK exitScan", "VOICE n730", "VOICE n731", *(["SHOT 06_AwaitWrist.jpg"] if alternate else []),
        "USE exitScan", "PANEL outgoing", "SHOT 06_ExitScan.jpg", "WRIST POSITIVE", "WARD LOCKDOWN",
        "WARD UNIT", "SHOT 06_Positive.jpg", "SHOT 06_Lockdown.jpg", "SEEK lift",
        *(["SHOT 06_Caught.jpg", "PURSUIT RETRY WARD", "SEEK lift"] if alternate else []),
        "SHOT 06_Sprint.jpg", "SHOT 06_Approach.jpg", "USE lift", "SHOT 06_Lift.jpg",
        "SHOT 06_LiftOpen.jpg", "WARD ABOARD",
        "CHAPTER 7", "PURSUIT BEGIN", "SHOT 07_Unit.jpg", "USE relay", "PURSUIT SEALED",
        "SHOT 07_Beam.jpg", *(["PURSUIT RETRY SCREEN"] if alternate else []),
        "PURSUIT CLEAR", "SHOT 07_Run.jpg", "USE shutter", "PURSUIT EXIT"]
    ordered(events, timeline)
    # The order is broadcast while the doctor runs, including across a retry.
    broadcast = ["VOICE n809", *lines(732,733)]
    ordered(events, ["WARD UNIT", *broadcast, "CHAPTER 7"])
    played = Counter(e.split()[1] for e in events if e.startswith("VOICE "))
    for marker in timeline + broadcast:
        if marker.startswith("VOICE "):
            require(played[marker.split()[1]] == 1, f"Expected a single {marker}")


def verify_play(folder, events, alternate, voices, script):
    route = "CURED"
    chapters = [int(e.split()[1]) for e in events if e.startswith("CHAPTER ")]
    require(chapters == list(range(1, 9)), f"Bad chapter order: {chapters}")
    ordered(events, ["BARRIER TEST 12 SEALED", "SHOT 01_Ward.jpg", "SHOT 01_Gallery.jpg",
                     "SHOT 01_RingView.jpg", "SHOT 01_Return.jpg", "SHOT 01_Link.jpg"])
    verify_ward(events, alternate)
    chapter_marks = [i for i, event in enumerate(events) if event.startswith("CHAPTER ")]
    first = events[chapter_marks[0]:chapter_marks[2]]
    check_in = events[chapter_marks[0]:chapter_marks[1]]
    # The entrance signs must be visible on the approach and during the swipe,
    # regardless of which line of the doctor's monologue is currently playing.
    # Shot logs after rendering. A swipe in the capture frame can be
    # recorded immediately before the reader screenshot finishes writing.
    swipe = ["SHOT 01_GateReader.jpg", "USE gate"]
    if any(a.startswith("USE gate ") and b == swipe[0] for a, b in zip(check_in, check_in[1:])):
        swipe.reverse()
    ordered(check_in, ["SEEK gate", "SHOT 01_GateApproach.jpg", *swipe,
                       "SHOT 01_Ward.jpg", "SEEK entryScan"])
    require([e.split()[1] for e in check_in if e.startswith("PANEL ")] ==
            ["order", "intake", "handover"], "Unexpected stop before 003")
    _, scan, handover = [i for i, e in enumerate(check_in) if e.startswith("PANEL ")]
    require([e.split()[1] for e in check_in[scan:handover] if e.startswith("VOICE ")] == ["n104"],
            "Only the staff test result should play before handover")
    require(not {"n109", "n110", "n111", "n114"} & script, "Retired intake dialogue in voice bank")
    require(("SHOT 02_Resume003.jpg" in first) == alternate, "Wrong 003 checkpoint path")
    require([e.split()[1] for e in first if e.startswith("SEEK ")] ==
            ["dispenser", "gate", "entryScan", "p3", "unit3", "unit3"],
            "First consultation must go straight from intake to window 003 and stay there")
    require(not any(e.startswith(("SHOT 02_Recorder", "PANEL roster", "VOICE n106", "VOICE n107",
                                  "VOICE n108")) for e in first), "Obsolete empty-room introduction")
    consult = events[chapter_marks[2]:chapter_marks[3]]
    verify_teacher(consult, alternate)
    verify_home(events[chapter_marks[4]:chapter_marks[5]], alternate, script)
    require([e.split()[1] for e in events if e.startswith("ROUTE ")] == [route],
            f"Expected exactly one ROUTE {route}")
    treated = [e.split()[1] for e in events if e.startswith("TREATED ")]
    require(treated == ["003", "009", "017"], f"Unexpected interventions: {treated}")
    access = [e.split()[1] for e in events if e.startswith("ACCESS ")]
    require(access == (["WITHDRAW", "SIGNED"] if alternate else ["SIGNED"]),
            f"Unexpected archive decisions: {access}")

    # A completed screen alone is insufficient. Verify resets and actual
    # progress through each interaction before its result was accepted.
    modes = "trace3 cure3 trace9 cure9 trace17 cure17".split()
    completed = [e.split()[1] for e in events if e.startswith("CLINIC ")]
    require(completed == modes, f"Unexpected clinical sequence: {completed}")
    for mode in modes:
        checks = ["PANEL med_" + mode, f"SHOT UI_{mode}.jpg"]
        if alternate:
            checks.append(("CANCEL HOLD " if mode.startswith("cure") else "RECHECK ") + mode)
        checks += [f"SHOT UI_{mode}_result.jpg", f"CLINIC {mode} OK retries={int(alternate)}"]
        ordered(events, checks)

    # On a retry the doctor can inspect the jacket again without repeating
    # the discovery. The extra notes in the journal never stop the film.
    jacket = ["PANEL found31", "SHOT UI_found31.jpg"]
    playback = ["USE caseA", "PANEL clearance", "VOICE n721", "SHOT 07_Consent.jpg"]
    retry = ["ACCESS WITHDRAW", "VOICE n725", "SHOT 07_Sealed.jpg",
             "USE history", *jacket, *playback, "SIGNATURE RESET"] if alternate else []
    archive = [
        "VOICE n740", "USE history", "VOICE n741", *jacket, "VOICE n746", "VOICE n316",
        "VOICE n718", *playback, *retry, "ACCESS SIGNED", "VOICE n723", "SHOT 07_Signed.jpg",
        *lines(404, 419), "VOICE n726", "VOICE n743", "USE verify", "VOICE n420",
        "PANEL past4", "SHOT UI_past4.jpg", "LEAF past4 2", "SHOT UI_past4_2.jpg",
        "VOICE n421", *lines(744, 745), "USE history", "PANEL signout", "VOICE n112",
        "SHOT 07_SignOut.jpg", "VOICE n113", "VOICE n727", "PANEL imprint", *lines(611, 613),
        "SHOT 07_Pencil.jpg",
    ]
    entry = next(i for i, e in enumerate(events) if e.startswith("PURSUIT EXIT"))
    stacks = events[entry + 1:chapter_marks[7]]
    actions = ("USE ", "PANEL ", "VOICE ")
    actual = [" ".join(e.split()[:2]) for e in stacks if e.startswith(actions)]
    require(actual == [e for e in archive if e.startswith(actions)], f"Unexpected archive sequence: {actual}")
    # Match the outdoor portion to the player's pace. The remaining thoughts
    # belong on the ward walk, never behind the locked handover screen.
    require(not {"n118", "n119", "n120"} & script, "Obsolete routine dialogue")
    observations = lines(122, 124)
    on_walk = sum(" ".join(e.split()[:2]) in observations for e in check_in[:scan])
    require(on_walk < 3 if alternate else on_walk > 0, "Wrong arrival pace at handover")
    thoughts = {key:float(moved.replace(",", ".")) for event in events
                for key, moved in re.findall(r"^THOUGHT (n\d+) moved=([\d.,]+)", event)}
    require(thoughts.get("n115",0) > .25, "No movement after collecting the order")
    if alternate:
        require(thoughts.get("n602",0) > .10, "Cannot walk away from a close-up during an inner line")
        ordered(events, ["VOICE n233", "USE unit3", "THOUGHT n233", "PANEL med_trace3"])
    require(thoughts.get("n116",0) > .25 and thoughts.get("n117",0) > .25, "Movement stopped mid-walk")
    require(any(thoughts.get(f"n{i}",0) > .25 for i in range(122,129)), "No walking while recalling cases")
    require(all(f"n{i}" in thoughts for i in (116,117,127,128,129,130,131,231,232,233,602,730,731)),
            "Missing playable thought")
    timeline = [
        "PROLOGUE BEGIN", "SHOT 00_Black.jpg", "SHOT 00_First.jpg",
        "PROLOGUE SKIP" if alternate else "SHOT 00_Story.jpg",
        "SHOT 00_Clear.jpg", "PROLOGUE END", "SHOT 00_Title.jpg", "SHOT 00_Settings.jpg",
        "CHAPTER 1", "USE dispenser", "PANEL order",
        "SEEK gate", "VOICE n115", "VOICE n116", "SHOT 01_City.jpg", "VOICE n117",
        *observations[:on_walk], "SEEK entryScan", "VOICE n103", "VOICE n121", "USE entryScan",
        "PANEL intake", "VOICE n104", "SHOT 01_Baseline.jpg",
        "PANEL handover", "VOICE n105", "SHOT 01_Handover.jpg", "SEEK p3",
        *observations[on_walk:], *lines(127,131), "SHOT 01_Contract.jpg",
        "VOICE n125", "KNOCK 1", "VOICE n126", "SHOT 01_Duty.jpg",
        "USE p3", "LINK 003", "VOICE n209", "SHOT 01_Link.jpg",
        "CHAPTER 2", "USE unit3", "PANEL tape", "LEAF tape dial", "LINK 003",
        *lines(201,208), "VOICE n226", "SHOT 02_Spouse.jpg", *lines(227,229), "SHOT 02_Coat.jpg",
        "VOICE n230", "VOICE n210", "VOICE n211", "LINK OFF", "SEEK unit3", *lines(231,233), "SHOT 02_Thought.jpg",
        "USE unit3", "CLINIC trace3", "CLINIC cure3", "TREATED 003", "VOICE n218",
        "LINK 003", *lines(202,203), "SHOT 02_After.jpg", *lines(219,224), "LINK OFF", "VOICE n225",
        "CHAPTER 3", "TREATED 009", "VOICE n503",
        "CHAPTER 4", "LINK 017", *lines(504,506), "SHOT 04_Recognition.jpg", "VOICE n513",
        "VOICE n507", *lines(514,515), "SHOT 04_OldDrawing.jpg", "LINK OFF", "VOICE n508",
        "USE station", "PANEL match", *lines(509,512),
        "CHAPTER 5", "CHAPTER 6", "CHAPTER 7", "PURSUIT EXIT",
        *archive,
        "CHAPTER 8", "USE history", *([] if alternate else ["VOICE n203"]),
        "VOICE n820", "VOICE n810","SHOT 08_Call.jpg",
        "VOICE n811", "SHOT 08_Reply.jpg","VOICE n821","DETENTION","SHOT 08_Capture.jpg",
        "SHOT 08_Lens.jpg", "SHOT 08_Bed.jpg", "VOICE n830", "SHOT 08_Question.jpg",
        "VOICE n831", "SHOT 08_Before.jpg", "TREATMENT 0712", "SHOT 08_Treatment.jpg",
        "VOICE n830", "SHOT 08_Black.jpg", "VOICE n832", "SHOT 08_Final.jpg", "ROUTE CURED", "ENDING",
    ]
    ordered(events, timeline)
    verify_bedside(events)
    taps=[e.split() for e in events if e.startswith("KNOCK ")]
    require([int(t[1]) for t in taps]==[1,5,5,5,6,6], "Unexpected knock or missing reply")
    for _,chapter,clip,count,rate in taps:
        require(clip in ("knock","knock2") and .19 < int(count)/int(rate) < .32,
                f"Chapter {chapter}: expected a single tap, got {clip} ({count} frames at {rate} Hz)")
    ordered(events, ["VOICE n607", "KNOCK 5", "KNOCK 5", "KNOCK 5", "VOICE n608",
        "VOICE n814", "KNOCK 6", "KNOCK 6", "VOICE n712"])
    # A second, correctly timed playback must not hide an early disclosure.
    expected = Counter(e.split()[1] for e in timeline if e.startswith("VOICE "))
    played = Counter(voices)
    for cue, count in expected.items():
        require(played[cue] == count, f"Expected {count} plays of {cue}, got {played[cue]}")
    require(sum(e.startswith("PANEL past4 ") or e == "PANEL past4" for e in events) == 1,
            "The review letter must appear exactly once after the retest")

    other = {"n617", "n619"} if alternate else {"n725"}
    require(not {f"n{i}" for i in range(212, 218)} & script, "Retired 003 recording in voice bank")
    missing = script - set(voices) - other
    require(not missing, f"Skipped dialogue: {sorted(missing)}")
    require(not set(voices) & other, f"Dialogue from wrong route: {sorted(set(voices) & other)}")

    shots = verify_shots(folder, events)
    print(f"PASS {route} | 8 chapters | {len(modes)} consoles | intact drawing | {len(voices)} cues | {shots} shots")


def verify_shots(folder, events):
    shots = {e[5:] for e in events if e.startswith("SHOT ")}
    for name in shots:
        require(name == Path(name).name and name.endswith(".jpg"), f"Unexpected screenshot name: {name}")
        image = (folder / name).read_bytes()
        require(image.startswith(b"\xff\xd8") and image.endswith(b"\xff\xd9") and len(image) > 1024,
                f"Missing or damaged screenshot: {name}")
    return len(shots)


def verify_mix(folder, events, alternate, voices):
    reply = "n811"
    archive = [] if alternate else ["n721", "n723"]
    opening = ["n101", "n103", *MIX_INTERCOM, *archive]
    require(voices == [*opening, "n810", reply], f"Unexpected mix cues: {voices}")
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
    order = ["BEGIN", *opening, "BLACK", "n810", reply, "END"]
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
        return sum(v * v for v in samples) / len(samples)

    room_power = audible("room tone", positions["BEGIN"] + .45, positions["n101"] - .15)
    for key in voices:
        start = positions[key]
        power = audible(key, start, start + durations[key])
        # The ambient loop alone can pass a simple non-silence check.
        if key in MIX_INTERCOM:
            require(power > 4 * room_power, f"{key}: intercom below 6 dB over room tone")

    if archive:
        boundaries = [int(m[1]) for event in events if (m := re.match(r"AUDIO ARCHIVE (?:START|END) frame=(\d+)", event))]
        require(len(boundaries) == 2 and marks["n704"] < boundaries[0] < marks["n721"] < marks["n723"] < boundaries[1],
                "Wrong archive mix")
        require((marks["n723"] - marks["n721"]) / rate >= durations["n721"] + 1.5,
                "Expected at least 1.5 seconds before confirming playback")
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
    mode = parser.add_mutually_exclusive_group()
    mode.add_argument("--mix", action="store_true", help="Require a real-time Mix.wav run")
    mode.add_argument("--teacher", action="store_true", help="Check a -rehearse -teachercheck run")
    mode.add_argument("--home", action="store_true", help="Check a -rehearse -homecheck run")
    mode.add_argument("--ward", action="store_true", help="Check a -rehearse -wardcheck run through B1")
    args = parser.parse_args()
    folder = args.folder.resolve()
    try:
        events, alternate, voices, script = read_run(folder, args.teacher, args.home, args.ward)
        if args.teacher:
            verify_teacher(events, alternate)
            print(f"PASS 009 | {len(voices)} cues | both clinical consoles")
        elif args.home:
            verify_home(events, alternate, script)
            print(f"PASS home | {len(voices)} cues | intact drawing and coat | two knocks and one reply")
        elif args.ward:
            verify_ward(events, alternate, short=True)
            shots = verify_shots(folder, events)
            print(f"PASS ward | {int(alternate)} captures | far lift and B1 | {len(voices)} cues | {shots} shots")
        elif any(e.startswith("MIX BEGIN ") for e in events):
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
