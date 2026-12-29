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
    public void LeftButton(bool d) => Log += d ? "down " : "up ";
    public void Scroll(int a) => S += a;
}
