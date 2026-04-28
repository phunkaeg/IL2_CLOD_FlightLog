# BobOps CloD Mission Logger — Standalone Test Harness

A small standalone mission-script logger for **IL-2 Sturmovik: Cliffs of Dover / Blitz / Tobruk**.

Purpose:

- Prove that CloD mission scripts can produce useful post-flight event reports.
- Keep the logger independent from the Ops Room app and the Campaign Showcase app.
- Generate simple `.jsonl` event logs that any future app can import.

This is intentionally minimal: one `.cs` file, one config file, one output folder.

---

## What it logs

The logger attempts to capture:

- Mission start
- Mission stop
- Trigger activations
- Aircraft takeoff
- Aircraft landing
- Aircraft crash landing
- Aircraft damaged
- Aircraft killed
- Pilot/person health events
- Parachute landing events
- Player enters/leaves aircraft/place

Not every event is guaranteed to fire in every mission or game version. The goal of this package is to quickly discover which events are reliable in your CloD install.

---

## Files

```text
BobOpsMissionLogger/
├── BobOpsMissionLogger.cs      # Main script to copy/rename beside a test .mis file
├── BobOpsMissionLogger.config  # Optional settings file
├── reports/                    # Example output folder; real reports are created by CloD
└── sample-report.jsonl         # Example format
```

---

## Quick test

1. Choose a small CloD mission to test with, for example:

   ```text
   MyTestMission.mis
   ```

2. Copy:

   ```text
   BobOpsMissionLogger.cs
   ```

   into the same folder as the mission.

3. Rename the copied script so it matches the mission name:

   ```text
   MyTestMission.cs
   ```

   CloD mission script convention is usually:

   ```text
   MissionName.mis
   MissionName.cs
   ```

4. Run the mission in CloD.

5. After the mission, look for a report file in:

   ```text
   Documents\1C SoftClub\il-2 sturmovik cliffs of dover\BobOpsReports\
   ```

   The file should be named something like:

   ```text
   bobops_2026-04-28_153012_MyTestMission.jsonl
   ```

---

## Why JSONL?

The logger writes one JSON object per line.

This makes the file easy to append during a mission, easy to recover if CloD crashes, and easy for external apps to parse.

Example:

```json
{"event":"MISSION_STARTED","simTime":0.0,"realTimeUtc":"2026-04-28T05:30:12.0000000Z","missionNumber":0}
{"event":"AIRCRAFT_TAKEOFF","simTime":127.5,"shortName":"BoB_RAF_F_79Sqn_Early.003","army":1}
{"event":"AIRCRAFT_KILLED","simTime":812.1,"shortName":"BoB_LW_KG2_II.33","army":2}
```

---

## Integration later

Future Ops Room / Campaign Showcase integration can simply:

1. Find the newest `.jsonl` report.
2. Parse each line as JSON.
3. Convert raw events into a debrief:
   - RAF aircraft lost
   - Luftwaffe aircraft lost
   - Player took off / landed / survived
   - Triggered objectives
   - Target reached / damaged
4. Let the player confirm or correct the debrief.
5. Apply consequences to campaign state.

---

## Important notes

This is a test harness, not final production code.

The CloD scripting API can vary slightly between versions and examples online are inconsistent. If this script fails to compile, the likely fixes are small method signature adjustments for your specific CloD version.

Keep this script small and boring. The campaign brain should live in the external app; the mission script should only log events and optionally emit simple in-mission messages.
