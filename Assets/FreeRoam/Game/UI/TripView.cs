using UnityEngine.UIElements;

// The ride one is on, across the top of the screen: the line and where it goes, the next stops on a strip as over the doors, how long to the next one and what it costs to get off there.
public class TripView
{
    const int MOST = 6; readonly VisualElement box; readonly Label badge, towards, next, fare, side; readonly Strip strip; Transit.Line line; int first = -1, dir; float whole = 60f; string shownNext; bool on; float poll;
    public TripView(VisualElement parent)
    {
        box = Ui.Box(parent, "trip"); var head = Ui.Box(box, "row between"); var l = Ui.Box(head, "row"); badge = Ui.Badge(l, "LP", Ui.Transit, "mr10"); towards = Ui.Label(l, "", "trip-to"); fare = Ui.Label(head, "", "trip-fare");
        strip = new Strip(box, MOST, "trip-strip"); var foot = Ui.Box(box, "row between"); next = Ui.Label(foot, "", "trip-next"); side = Ui.Label(foot, "", "dim small"); Ui.Show(box, false);
    }
    public void Tick(bool alive, float now)
    {
        if (now < poll) return; poll = now + 0.1f; var t = alive ? Transit.Trip : null; bool want = t != null && t.ahead.Count > 0; if (want != on) { on = want; Ui.Show(box, on); first = -1; line = null; } if (!on) return;
        if (t.line != line || t.next != first)
        {
            line = t.line; first = t.next; whole = UnityEngine.Mathf.Max(20f, t.secondsToNext); badge.Set(line.code); badge.style.backgroundColor = line.color; badge.style.color = Ui.On(line.color); strip.Set(line.color, UnityEngine.Mathf.Min(MOST, t.ahead.Count), i => t.ahead[i].name);
        }
        towards.Set((line.rail ? line.name : "Bus") + " towards " + t.towards); fare.Set((t.fareCents == 0 ? "No extra fare" : "Off here " + Purse.S(t.fareCents)) + ", card " + Purse.S(Fares.Balance)); strip.At(0, 1f - UnityEngine.Mathf.Clamp01(t.secondsToNext / whole), t.atStop);
        next.Set((t.atStop ? "Now at " : "Next: ") + t.ahead[0].name + (t.atStop ? "" : t.secondsToNext < 25f ? ", arriving" : ", " + Transit.Mins(t.secondsToNext))); side.Set(line.rail ? "Doors open on the left" : t.ringing ? "Stopping" : "E rings the bell");
    }
}
