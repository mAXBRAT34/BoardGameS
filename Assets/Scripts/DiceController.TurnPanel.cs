using System.Collections;
using UnityEngine;

public partial class DiceController
{
    const float PanelWidth = 184f;
    const float RevealSeconds = 1.65f;
    readonly Color panelInk = new Color(.115f, .09f, .18f);
    readonly Color gold = new Color(1f, .82f, .36f);
    string eventTitle, eventDetail;
    float revealProgress;
    Color eventColor;

    int layoutWidth, layoutHeight;

    void LayoutBoard()
    {
        layoutWidth = Screen.width;
        layoutHeight = Screen.height;
        float left = PanelWidth / CirksShowUI.W;
        cam.rect = new Rect(left, 0, 1f - left, 1);
        cam.fieldOfView = Mathf.Clamp(51f / Mathf.Min(1f, cam.aspect / 1.35f), 51f, 85f);
    }

    int CurrentPoints(Seat player)
    {
        return Mathf.Max(0, 1000 + player.cell * 50 + player.tickets
            - Mathf.FloorToInt(player.activeSeconds) - player.penalties * 75);
    }

    static void Fill(Rect area, Color color)
    {
        var previous = GUI.color;
        GUI.color = color;
        GUI.DrawTexture(area, Texture2D.whiteTexture);
        GUI.color = previous;
    }

    void DrawTurnPanel()
    {
        Fill(new Rect(0, 0, PanelWidth, CirksShowUI.H), panelInk);
        Fill(new Rect(PanelWidth - 3, 0, 3, CirksShowUI.H), gold);
        CirksShowUI.Text(new Rect(4, 12, 174, 28), "MATCH TIME", 15, gold);
        CirksShowUI.Text(new Rect(4, 38, 174, 34), CirksShowUI.Clock(Mathf.FloorToInt(elapsed)), 26, Color.white);
        for (int i = 0; i < seats.Length; i++)
        {
            Seat player = seats[i];
            bool active = i == turn;
            float y = 84 + 81 * i;
            Fill(new Rect(7, y, 168, 74), active ? new Color(.33f,.23f,.16f) : new Color(.18f,.15f,.23f));
            Fill(new Rect(7, y, 4, 74), active ? gold : player.nameColor);
            CirksShowUI.Text(new Rect(13,y+2,158,19), active ? "YOUR TURN" : "PLAYER " + (i+1), 13, active ? gold : Color.white);
            CirksShowUI.Text(new Rect(13,y+20,158,27), player.name, Mathf.Clamp(240 / Mathf.Max(1,player.name.Length),12,19), player.nameColor);
            CirksShowUI.Text(new Rect(12,y+46,160,24), CurrentPoints(player) + " P   |   " + CirksShowUI.Clock(Mathf.FloorToInt(player.activeSeconds)), 15, Color.white);
        }
    }

    void DrawTileEvent()
    {
        if (eventTitle == null) return;
        float t = revealProgress;
        float entry = Mathf.SmoothStep(0, 1, t / .22f);
        float exit = Mathf.SmoothStep(0, 1, (t - .84f) / .16f);
        float cx = (PanelWidth + CirksShowUI.W) * .5f;
        float cy = 104 - 112 * (1 - entry + exit);
        for (int i = 0; i < 18; i++)
        {
            float angle = i * Mathf.PI / 9;
            float spread = 1f - (1f-t)*(1f-t);
            float x = cx + Mathf.Cos(angle) * (150 + 126 * spread);
            float y = cy + Mathf.Sin(angle) * (34 + 52 * spread) + t*t*32;
            Color spark = i % 2 == 0 ? eventColor : gold;
            spark.a = 1 - t;
            Fill(new Rect(x, y, 5 + i%3, 5), spark);
        }
        float width = 392 + 12 * Mathf.Sin(entry * Mathf.PI);
        var box = new Rect(cx - width/2, cy-43, width, 86);
        Fill(box, eventColor);
        Fill(new Rect(box.x+3,box.y+3,width-6,80), panelInk);
        CirksShowUI.Text(new Rect(box.x,box.y+6,width,33), eventTitle, 25, eventColor);
        CirksShowUI.Text(new Rect(box.x+6,box.y+40,width-12,38), eventDetail, 18, Color.white);
    }

    IEnumerator Land(Seat player)
    {
        int cell = player.cell;
        bool hazard = cell == 7 || cell == 10 || cell == 14 || cell == 17 || cell == 21;
        bool blocked = hazard && player.shield;
        int target = cell, tickets = 0;
        bool shield = false, rocket = false;
        string detail;
        if (blocked) detail = "Your shield absorbs the penalty";
        else switch (cell)
        {
            case 2: case 12: shield = true; detail = "Shield: block the next trap"; break;
            case 3: case 18: target += 2; detail = "Springboard: advance 2 spaces"; break;
            case 5: case 15: tickets = 120; detail = "Treasure: gain 120 points"; break;
            case 6: case 19: rocket = true; detail = "Rocket: add 2 to your next roll"; break;
            case 7: case 21: target -= 2; detail = "Ice slide: go back 2 spaces"; break;
            case 9: target = 13; detail = "Portal: jump to tile 14"; break;
            case 10: case 17: tickets = -80; detail = "Toll: lose 80 points"; break;
            case 11: target += 3; detail = "Trampoline: advance 3 spaces"; break;
            case 14: target = 11; detail = "Trapdoor: fall to tile 12"; break;
            default: yield break;
        }
        eventTitle = blocked ? "SHIELD SAVE!" : hazard ? "PENALTY!" : "BONUS!";
        eventColor = blocked ? new Color(.52f,.87f,1f) : hazard ? new Color(1f,.49f,.43f) : new Color(.62f,.94f,.49f);
        eventDetail = hazard && !blocked ? detail + "  |  Trap: -75 P" : detail;
        message = eventTitle;
        Pose(player, 2);
        for (float time = 0; time < RevealSeconds; )
        {
            revealProgress = time / RevealSeconds;
            yield return null;
            if (!paused && !CirksSceneFlow.VisitingSettings) time += Time.deltaTime;
        }
        eventTitle = null;
        message = detail;
        if (blocked) player.shield = false;
        else
        {
            if (hazard) player.penalties++;
            player.tickets += tickets;
            player.shield |= shield;
            player.boost |= rocket;
        }
        if (target != cell) yield return Move(player, target);
        else Pose(player, 0);
    }
}
