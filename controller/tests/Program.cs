using System;
using BonkQoLController;

int failed = 0;
void Check(string name, bool ok) { Console.WriteLine((ok ? "ok   " : "FAIL ") + name); if (!ok) failed++; }
(Fake, PadLogic) New(bool open) { var f = new Fake { MenuOpen = open }; return (f, new PadLogic(f, 1000)); }
PadState P(Btn b = 0, float x = 0, float y = 0, float r = 0) => new() { Buttons = b, LX = x, LY = y, RY = r };
const float Dt = 1 / 60f;

{ var (f, l) = New(false);
  l.Tick(P(Btn.A, 1, 1, 1), Dt); l.Tick(P(Btn.B | Btn.RB), Dt);
  Check("closed menu ignores the pad", f.Log == ""); }
{ var (f, l) = New(false);
  l.Tick(P(Btn.L3), Dt); Check("one stick click does nothing", f.Log == "");
  for (int i = 0; i < 5; i++) l.Tick(P(Btn.L3 | Btn.R3), Dt);
  Check("holding both sticks toggles once", f.Log == "toggle ");
  l.Tick(P(), Dt); l.Tick(P(Btn.L3 | Btn.R3), Dt); Check("second press closes", !f.MenuOpen); }
{ var (f, l) = New(true);
  for (int i = 0; i < 3; i++) l.Tick(P(Btn.A), Dt); l.Tick(P(), Dt);
  Check("A is one press and one release", f.Log == "down up "); }
{ var (f, l) = New(true);
  l.Tick(P(Btn.A), Dt); l.Tick(P(Btn.A | Btn.B), Dt); l.Tick(P(Btn.A), Dt);
  Check("B releases a held click, then closes", f.Log == "down up toggle "); }
{ var (f, l) = New(true);
  l.Tick(P(Btn.A), Dt); f.MenuOpen = false; l.Tick(P(Btn.A), Dt);
  Check("menu closing itself releases the click", f.Log == "down up "); }
{ var (f, l) = New(true);
  for (int i = 0; i < 60; i++) l.Tick(P(0, 1, 0), Dt);
  Check($"full right for 1s moves about 1000px ({f.X},{f.Y})", Math.Abs(f.X - 1000) < 3 && f.Y == 0); }
{ var (f, l) = New(true);
  l.Tick(P(0, 0, 1), Dt); Check("stick up moves the pointer up", f.Y < 0); }
{ var (f, l) = New(true);
  for (int i = 0; i < 60; i++) l.Tick(P(0, 0.15f, 0.1f, 0.1f), Dt);
  Check("stick drift is ignored", f.X == 0 && f.Y == 0 && f.Log == ""); }
{ var (f, l) = New(true);
  for (int i = 0; i < 60; i++) l.Tick(P(0, 0.3f, 0), Dt);
  Check($"small tilt still moves, slowly ({f.X})", f.X > 5 && f.X < 50); }
{ var (f, l) = New(true);
  l.Tick(P(0, 1, 0), 10f); Check("a long freeze doesn't fling the pointer", f.X <= 50); }
{ var (f, l) = New(true);
  l.Tick(P(Btn.RB), Dt); l.Tick(P(Btn.RB), Dt); l.Tick(P(Btn.LB), Dt);
  Check("bumpers step one tab each", f.Log == "tab1 tab-1 "); }
{ var (f, l) = New(true);
  for (int i = 0; i < 60; i++) l.Tick(P(0, 0, 0, -1), Dt);
  Check($"right stick down scrolls down ({f.S})", f.S <= -1080 && f.S % 120 == 0); }
{ var (f, l) = New(false);
  f.MenuOpen = true; l.Tick(P(), Dt); l.Tick(P(), Dt);
  Check("opening with F1 blocks the game and centres once", l.BlockGame && f.Centered == 1); }
{ var (f, l) = New(false);
  l.Tick(P(Btn.L3 | Btn.R3), Dt); l.Tick(P(), Dt);
  Check("opening with the sticks does the same", l.BlockGame && f.Centered == 1); }
{ var (f, l) = New(true);
  l.Tick(P(), Dt); l.Tick(P(Btn.B), Dt); bool held = l.BlockGame; l.Tick(P(), Dt);
  Check("the game never sees the B that closed the menu", held && !l.BlockGame); }
{ var (f, l) = New(false);
  l.Tick(P(Btn.A, 1), Dt); Check("the game gets its input while the menu is closed", !l.BlockGame); }
{ var m = PadLogic.Merge(P(), P(Btn.A, -1, 0.5f)); var n = PadLogic.Merge(P(Btn.B, -1), P(Btn.A, 0.3f));
  Check("a silent pad doesn't hide the working one", m.Buttons == Btn.A && m.LX == -1 && m.LY == 0.5f && n.LX == -1 && n.Buttons == (Btn.A | Btn.B)); }
{ var (f, l) = New(true);
  for (int i = 0; i < 3; i++) l.Tick(P(Btn.X), Dt);
  Check("X changes the size once per press", f.Log == "size "); }
{ var (f, l) = New(true);
  for (int i = 0; i < 60; i++) l.Tick(P(Btn.Right | Btn.Up), Dt);
  Check("D-pad moves slowly", f.X is > 190 and < 230 && f.Y is < -190 and > -230); }
{ var (f, l) = New(true); f.CanNavigate = true;
  for (int i = 0; i < 10; i++) l.Tick(P(0, 0.2f, -1), Dt); l.Tick(P(), Dt); l.Tick(P(Btn.Right), Dt); l.Tick(P(), Dt); l.Tick(P(0, 0, 0.5f), Dt);
  Check("one push is one step, for the stick and the D-pad", f.Log == "go0,1 go1,0 " && f.X == 0 && f.Y == 0);
  f.Log = ""; for (int i = 0; i < 60; i++) l.Tick(P(Btn.Down), Dt);
  int n = f.Log.Split("go0,1").Length - 1; Check($"holding repeats ({n} steps in 1s)", n is >= 6 and <= 7); }
{ var (f, l) = New(true); f.CanNavigate = true;
  l.Tick(P(Btn.A), Dt); for (int i = 0; i < 30; i++) l.Tick(P(Btn.A, 1), Dt); l.Tick(P(), Dt);
  Check("holding A drags instead of stepping", f.Log == "down up " && f.X > 100); }

{ var (f, l) = New(true); f.CanNavigate = f.Hidden = true;
  for (int i = 0; i < 3; i++) l.Tick(P(Btn.A), Dt); l.Tick(P(), Dt);
  Check("A brings back an option scrolled out of sight instead of clicking", f.Log == "reveal ");
  l.Tick(P(Btn.A), Dt); l.Tick(P(), Dt); Check("and the next A clicks it", f.Log == "reveal down up "); }

// A menu like the real one: tabs, a wide and a narrow button, a scrolling list showing 3 of 6 rows, a footer.
var menu = new System.Collections.Generic.List<Item>();
void Add(string _, float x, float y, float w, int scroll = -1, bool visible = true) =>
    menu.Add(new Item { Window = 1, Scroll = scroll, X = x, Y = scroll < 0 ? y : y - 200, W = w, H = 24, SX = x, SY = y, Slider = -1, Visible = visible, ViewHeight = 100 });
Add("X", 460, 4, 24);                                                      // 0
for (int i = 0; i < 4; i++) Add("tab", 10 + i * 110, 60, 100);             // 1-4
Add("hide", 10, 100, 280); Add("reset", 300, 100, 180);                    // 5, 6
for (int r = 0; r < 6; r++) { Add("on", 15, 200 + r * 32, 50, 0, r < 3); Add("customize", 380, 200 + r * 32, 90, 0, r < 3); } // 7-18
Add("footer", 230, 310, 48);                                               // 19
string Walk(int from, params (int, int)[] steps)
{
    float col = float.NaN, scroll = 0; string s = ""; var now = new System.Collections.Generic.List<Item>(menu);
    foreach (var (x, y) in steps)
    {
        int n = NavMap.Next(now, from, x, y, ref col); s += n + " ";
        if (n < 0) continue;
        from = n;
        if (now[n].Scroll < 0) continue;
        scroll = NavMap.ScrollTo(now[n], scroll); // as the menu does
        now = now.ConvertAll(i => { if (i.Scroll == 0) { i.SY = 200 + i.Y - scroll; i.Visible = i.SY >= 199 && i.SY + i.H <= 301; } return i; });
    }
    return s.Trim();
}
(int, int) U = (0, -1), D = (0, 1), L = (-1, 0), R = (1, 0);
void Same(string name, string got, string want) => Check($"{name} [{got}]", got == want);
Same("right goes along the tabs and stops", Walk(1, R, R, R, R), "2 3 4 -1");
Same("down goes through every row to the footer, and no further", Walk(1, D, D, D, D, D, D, D, D, D), "5 7 9 11 13 15 17 19 -1");
Same("down keeps its column", Walk(4, D, D, D), "6 8 10");
Same("left and right move within a row", Walk(9, R, R, L), "10 -1 9");
Same("up leaves the list at its top", Walk(8, U, U, U), "6 4 0");
Same("up from the footer enters at a row that shows", Walk(19, U), "12");
Check("scrolls just enough", NavMap.ScrollTo(menu[13], 0) == 26 && NavMap.ScrollTo(menu[9], 0) == 0 && NavMap.ScrollTo(menu[7], 50) == 0);
{ var moved = menu.ConvertAll(i => { i.SY -= 40; return i; }); Check("finds an option again after scrolling", NavMap.Find(moved, menu[10]) == 10); }
{ Item I(int window, bool title) => new() { Window = window, TitleOrFooter = title };
  var two = new System.Collections.Generic.List<Item> { I(1, true), I(1, false), I(1, false), I(2, true), I(2, false), I(3, true) };
  Same("starts on the tab, in a popped-out tab, or on its title buttons", $"{NavMap.Start(two, 1, 1)} {NavMap.Start(two, 2, 0)} {NavMap.Start(two, 3, 0)} {NavMap.Start(two, 9, 0)}", "2 4 5 -1"); }
int Fixes(int w, int h, int takesAfter, double from = 0)
{
    var watch = new ShapeWatch(); int n = 0;
    for (double t = 0; t < 120; t += 0.1) if (watch.Check(t, t < from ? 1280 : w, t < from ? 800 : h) && ++n >= takesAfter) (w, h) = (1280, 800);
    return n;
}
Check("a 4:3 start is fixed once", Fixes(1024, 768, 1) == 1 && Fixes(1280, 960, 1) == 1);
Check("a stubborn one is retried, then left alone", Fixes(1024, 768, 3) == 3 && Fixes(1024, 768, 99) == 4);
Check("the Deck's shape and TV shapes are left alone", Fixes(1280, 800, 1) + Fixes(960, 600, 1) + Fixes(1920, 1080, 1) == 0);
Check("choosing 4:3 yourself later is respected", Fixes(1024, 768, 1, 60) == 0);

MapCounts Map(int moai, int shady, int micro, int curses = 0, int bald = 0) => new() { Moai = moai, Shady = shady, Microwaves = micro, Curses = curses, Bald = bald };
string Need(bool grave, int preset, MapCounts c) => string.Join("; ", MapPresets.Rule(grave, preset).Missing(c));
Check("Suggested takes 4 Moai, or 8 together, with 2 microwaves", Need(false, 1, Map(4, 0, 2)) == "" && Need(false, 1, Map(3, 5, 2)) == "" && Need(false, 1, Map(0, 8, 2)) == "");
Same("Suggested says what is short", Need(false, 1, Map(3, 4, 1)), "4 Moai or 8 Moai + Shady; 2 microwaves");
Check("Casual is 7 together", Need(false, 0, Map(3, 4, 0)) == "" && Need(false, 0, Map(3, 3, 2)) == "7 Moai + Shady");
Check("Great is 8, 2 and 2", Need(false, 2, Map(4, 4, 2, 2)) == "" && Need(false, 2, Map(4, 3, 1, 1)) == "8 Moai + Shady; 2 microwaves; 2 Boss Curses");
Check("Dream is 9, 2 and 3", Need(false, 3, Map(5, 4, 2, 3)) == "" && Need(false, 3, Map(4, 4, 2, 3)) == "9 Moai + Shady");
Check("Graveyard is 6, 7, 9 and 10 Bald Heads", string.Join(",", Array.ConvertAll(new[] { 0, 1, 2, 3 }, p => MapPresets.Rule(true, p).Bald)) == "6,7,9,10" && Need(true, 1, Map(9, 9, 6, 9, 6)) == "7 Bald Heads" && Need(true, 1, Map(0, 0, 0, 0, 7)) == "");
{ var both = MapPresets.Rule(false, 1); both.Either = false;
  Same("without the either-or, both Moai rules count", string.Join("; ", both.Missing(Map(3, 5, 2))) + " | " + string.Join("; ", both.Missing(Map(4, 3, 2))), "4 Moai | 8 Moai + Shady");
  var one = new MapRule { Moai = 4, Either = true }; Same("either-or with only one of them set still needs it", string.Join("; ", one.Missing(Map(3, 9, 0))), "4 Moai");
  Check("no numbers set takes every map", new MapRule().Missing(Map(0, 0, 0)).Count == 0); }
Same("rule in words", MapPresets.Rule(false, 1).Text() + " | " + MapPresets.Rule(true, 1).Text(), "4+ Moai (or 8+ Moai + Shady), 2+ microwaves | 7+ Bald Heads");
{ var c = Map(4, 3, 2); Check("no Legendary, no extra line", c.Legendary(true, true, true) == null);
  c.LegendaryShady = 1; Same("one Legendary", c.Legendary(true, true, true), "Legendary Shady Guy"); Check("switched off means silent", c.Legendary(false, true, true) == null);
  c.LegendaryMicrowaves = 2; Same("both kinds", c.Legendary(true, true, true), "Legendary Shady Guy, 2 Legendary microwaves"); Same("one kind switched off", c.Legendary(false, true, true), "2 Legendary microwaves"); c.GoldenShrines = 1; Same("golden shrine", c.Legendary(false, false, true), "golden Charge Shrine"); }
{ // The stated odds, from the published spawn rules: 14 slots, 5 equal kinds, 1 or 2 microwaves
  var rnd = new Random(1); const int n = 400000; var hits = new int[4];
  for (int i = 0; i < n; i++) { var k = new int[5]; for (int s = 0; s < 14; s++) k[rnd.Next(5)]++; var c = Map(k[0], k[1], 1 + rnd.Next(2), k[2]);
    for (int p = 0; p < 4; p++) if (MapPresets.Rule(false, p).Missing(c).Count == 0) hits[p]++; }
  bool close = true; string got = ""; for (int p = 0; p < 4; p++) { double odds = (double)n / hits[p]; got += $"{odds:0.0} "; close &= Math.Abs(odds / MapPresets.OneIn(false, p) - 1) < 0.15; }
  Check($"the shown odds match the spawn rules (1 in {got.Trim()})", close); }

// Plays a timeline of (seconds, building, seed, stage one, map) and lists when a map is reported.
string Watch(params (double For, bool Building, int Seed, bool One, MapCounts Has)[] steps)
{
    var w = new MapWatch(); double t = 0; string s = "";
    foreach (var step in steps) for (double end = t + step.For; t < end; t += 1 / 60.0)
        if (w.Ready(t, step.Building, step.Seed, step.One, () => step.Has, out MapCounts c)) s += c.Moai + " ";
    return s.Trim();
}
var none = Map(0, 0, 0);
Same("each new map is reported once", Watch((9, false, 0, false, none), (2, true, 5, true, none), (60, false, 5, true, Map(1, 1, 1)), (2, true, 6, true, none), (60, false, 6, true, Map(2, 1, 1))), "1 2");
Same("the old map's counts aren't used for the new one", Watch((2, true, 5, true, none), (9, false, 5, true, Map(1, 1, 1)), (2, false, 6, true, Map(1, 1, 1)), (2, true, 6, true, Map(1, 1, 1)), (9, false, 6, true, Map(2, 1, 1))), "1 2");
Same("counts still changing are waited for", Watch((2, true, 5, true, none), (.5, false, 5, true, Map(1, 0, 0)), (.5, false, 5, true, Map(3, 0, 0)), (9, false, 5, true, Map(4, 1, 1))), "4");
Same("restarting the same map reports it again", Watch((2, true, 5, true, none), (9, false, 5, true, Map(1, 1, 1)), (1, true, 5, true, none), (9, false, 5, true, Map(1, 1, 1))), "1 1");
Same("later stages and the main menu are ignored", Watch((2, true, 5, false, none), (90, false, 5, false, Map(1, 1, 1)), (5, false, 5, true, Map(1, 1, 1))), "");
Same("a build too quick to see still counts", Watch((9, false, 0, false, none), (30, false, 5, true, Map(3, 1, 1))), "3");
return failed == 0 ? 0 : 1;

class Fake : IMenuOutput
{
    public string Log = ""; public int X, Y, S, Centered;
    public bool MenuOpen { get; set; }
    public void ToggleMenu() { MenuOpen = !MenuOpen; Log += "toggle "; }
    public void CenterPointer() => Centered++;
    public void ToggleFullSize() => Log += "size ";
    public void ChangeTab(int s) => Log += $"tab{s} ";
    public void MovePointer(int dx, int dy) { X += dx; Y += dy; }
    public bool CanNavigate { get; set; }
    public void Navigate(int x, int y) => Log += $"go{x},{y} ";
    public bool Hidden;
    public bool Reveal() { if (!Hidden) return false; Hidden = false; Log += "reveal "; return true; }
    public void LeftButton(bool d) => Log += d ? "down " : "up ";
    public void Scroll(int a) => S += a;
}
