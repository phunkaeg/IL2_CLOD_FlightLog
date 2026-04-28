// BobOpsMissionLogger.cs
// Standalone Cliffs of Dover mission-event logger for Battle of Britain Ops Room / Campaign Showcase experiments.
//
// Usage:
//   1. Copy this file beside a .mis file.
//   2. Rename it to match the mission basename, e.g. TestMission.mis -> TestMission.cs
//   3. Run the mission.
//   4. Check Documents\1C SoftClub\il-2 sturmovik cliffs of dover\BobOpsReports\ for .jsonl output.
//
// Notes:
//   - This script is deliberately dependency-free.
//   - It writes JSON Lines: one event object per line.
//   - Some event signatures may differ across CloD versions. If compilation fails, adjust the specific override signature.

using System;
using System.IO;
using maddox.game;
using maddox.game.world;
using maddox.GP;

public class Mission : AMission
{
    private string _reportPath;
    private bool _reportReady = false;
    private const bool SHOW_HUD_MESSAGES = true;
    private const bool LOG_DAMAGE = true;

    public override void OnBattleStarted()
    {
        base.OnBattleStarted();
        InitReport();
        Hud("BobOps logger active");
        Log("MISSION_STARTED", "\"missionNumber\":0");
    }

    public override void OnBattleStoped()
    {
        Log("MISSION_STOPPED", "\"missionNumber\":0");
        base.OnBattleStoped();
    }

    public override void OnTrigger(int missionNumber, string shortName, bool active)
    {
        base.OnTrigger(missionNumber, shortName, active);
        Log("TRIGGER", String.Format("\"missionNumber\":{0},\"triggerName\":\"{1}\",\"active\":{2}",
            missionNumber, Json(shortName), active ? "true" : "false"));

        if (SHOW_HUD_MESSAGES && active)
        {
            Hud("Trigger: " + shortName);
        }
    }

    public override void OnAircraftTookOff(int missionNumber, string shortName, AiAircraft aircraft)
    {
        base.OnAircraftTookOff(missionNumber, shortName, aircraft);
        LogAircraft("AIRCRAFT_TAKEOFF", missionNumber, shortName, aircraft, null);
    }

    public override void OnAircraftLanded(int missionNumber, string shortName, AiAircraft aircraft)
    {
        base.OnAircraftLanded(missionNumber, shortName, aircraft);
        LogAircraft("AIRCRAFT_LANDED", missionNumber, shortName, aircraft, null);
    }

    public override void OnAircraftCrashLanded(int missionNumber, string shortName, AiAircraft aircraft)
    {
        base.OnAircraftCrashLanded(missionNumber, shortName, aircraft);
        LogAircraft("AIRCRAFT_CRASH_LANDED", missionNumber, shortName, aircraft, null);
    }

    public override void OnAircraftKilled(int missionNumber, string shortName, AiAircraft aircraft)
    {
        base.OnAircraftKilled(missionNumber, shortName, aircraft);
        LogAircraft("AIRCRAFT_KILLED", missionNumber, shortName, aircraft, null);
    }

    public override void OnAircraftDamaged(int missionNumber, string shortName, AiAircraft aircraft, AiDamageInitiator initiator, NamedDamageTypes damageType)
    {
        base.OnAircraftDamaged(missionNumber, shortName, aircraft, initiator, damageType);
        if (!LOG_DAMAGE) return;

        string extra = String.Format("\"initiator\":\"{0}\",\"damageType\":\"{1}\"",
            Json(InitiatorName(initiator)), Json(damageType.ToString()));
        LogAircraft("AIRCRAFT_DAMAGED", missionNumber, shortName, aircraft, extra);
    }

    public override void OnPersonHealth(int missionNumber, string shortName, AiPerson person, AiDamageInitiator initiator, float deltaHealth)
    {
        base.OnPersonHealth(missionNumber, shortName, person, initiator, deltaHealth);
        string extra = String.Format("\"missionNumber\":{0},\"shortName\":\"{1}\",\"initiator\":\"{2}\",\"deltaHealth\":{3}",
            missionNumber, Json(shortName), Json(InitiatorName(initiator)), F(deltaHealth));
        Log("PERSON_HEALTH", extra);
    }

    public override void OnPersonParachuteLanded(int missionNumber, string shortName, AiPerson person)
    {
        base.OnPersonParachuteLanded(missionNumber, shortName, person);
        string extra = String.Format("\"missionNumber\":{0},\"shortName\":\"{1}\"", missionNumber, Json(shortName));
        Log("PERSON_PARACHUTE_LANDED", extra);
    }

    public override void OnPlaceEnter(Player player, AiActor actor, int placeIndex)
    {
        base.OnPlaceEnter(player, actor, placeIndex);
        string extra = String.Format("\"playerName\":\"{0}\",\"actor\":\"{1}\",\"placeIndex\":{2}",
            Json(PlayerName(player)), Json(ActorName(actor)), placeIndex);
        Log("PLACE_ENTER", extra);
    }

    public override void OnPlaceLeave(Player player, AiActor actor, int placeIndex)
    {
        base.OnPlaceLeave(player, actor, placeIndex);
        string extra = String.Format("\"playerName\":\"{0}\",\"actor\":\"{1}\",\"placeIndex\":{2}",
            Json(PlayerName(player)), Json(ActorName(actor)), placeIndex);
        Log("PLACE_LEAVE", extra);
    }

    private void InitReport()
    {
        try
        {
            string docs = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
            string root = Path.Combine(docs, "1C SoftClub", "il-2 sturmovik cliffs of dover");
            string dir = Path.Combine(root, "BobOpsReports");
            Directory.CreateDirectory(dir);

            string stamp = DateTime.UtcNow.ToString("yyyy-MM-dd_HHmmss");
            string missionName = "mission";
            try
            {
                missionName = Path.GetFileNameWithoutExtension(GamePlay.gpMissionFileName());
            }
            catch { }

            _reportPath = Path.Combine(dir, "bobops_" + stamp + "_" + SafeFileName(missionName) + ".jsonl");
            _reportReady = true;
        }
        catch (Exception ex)
        {
            _reportReady = false;
            try { GamePlay.gpLogServer(null, "BobOps logger failed to initialise: " + ex.Message, new object[] { }); } catch { }
        }
    }

    private void LogAircraft(string eventName, int missionNumber, string shortName, AiAircraft aircraft, string extra)
    {
        string common = String.Format("\"missionNumber\":{0},\"shortName\":\"{1}\",\"army\":{2}",
            missionNumber, Json(shortName), ArmyOf(aircraft));

        Point3d pos;
        if (TryPos(aircraft, out pos))
        {
            common += String.Format(",\"x\":{0},\"y\":{1},\"z\":{2}", F(pos.x), F(pos.y), F(pos.z));
        }

        if (!String.IsNullOrEmpty(extra)) common += "," + extra;
        Log(eventName, common);
    }

    private void Log(string eventName, string fields)
    {
        if (!_reportReady) return;
        try
        {
            double simTime = 0.0;
            try { simTime = Time.current(); } catch { }

            string line = "{"
                + "\"event\":\"" + Json(eventName) + "\"," 
                + "\"realTimeUtc\":\"" + DateTime.UtcNow.ToString("o") + "\"," 
                + "\"simTime\":" + F(simTime)
                + (String.IsNullOrEmpty(fields) ? "" : "," + fields)
                + "}";

            File.AppendAllText(_reportPath, line + Environment.NewLine);
        }
        catch { }
    }

    private void Hud(string message)
    {
        if (!SHOW_HUD_MESSAGES) return;
        try { GamePlay.gpHUDLogCenter(message); } catch { }
    }

    private static int ArmyOf(AiActor actor)
    {
        try { return actor.Army(); } catch { return 0; }
    }

    private static bool TryPos(AiActor actor, out Point3d pos)
    {
        pos = new Point3d(0, 0, 0);
        try
        {
            if (actor == null) return false;
            pos = actor.Pos();
            return true;
        }
        catch { return false; }
    }

    private static string InitiatorName(AiDamageInitiator initiator)
    {
        try
        {
            if (initiator == null) return "";
            return initiator.ToString();
        }
        catch { return ""; }
    }

    private static string ActorName(AiActor actor)
    {
        try
        {
            if (actor == null) return "";
            return actor.Name();
        }
        catch
        {
            try { return actor.ToString(); } catch { return ""; }
        }
    }

    private static string PlayerName(Player player)
    {
        try
        {
            if (player == null) return "";
            return player.Name();
        }
        catch { return ""; }
    }

    private static string F(double v)
    {
        return v.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture);
    }

    private static string Json(string s)
    {
        if (s == null) return "";
        return s.Replace("\\", "\\\\").Replace("\"", "\\\"").Replace("\r", " ").Replace("\n", " ");
    }

    private static string SafeFileName(string s)
    {
        if (String.IsNullOrEmpty(s)) return "mission";
        foreach (char c in Path.GetInvalidFileNameChars()) s = s.Replace(c, '_');
        return s;
    }
}
