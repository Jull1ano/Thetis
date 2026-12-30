/*  ForkLookTest.cs - Jull1ano fork of Thetis: tests of the skins' own spectrum colours (ForkLook.cs), radio off, test copies only

  THETIS_HIDPI_OPEN=looktest               ThetisART on, changed, off, on again, reset, Cancel; ends with ThetisART saved
  THETIS_HIDPI_OPEN=skinset:<skin name>    puts a skin on and leaves it (saved when the console closes)
*/

using System;
using System.Collections.Generic;
using System.Windows.Forms;

namespace Thetis
{
    public partial class Setup
    {
        public bool ForkSnapTabShown { get { return TabSetup.SelectedTab == tpAppearance && tcAppearance.SelectedTab != null && tcAppearance.SelectedTab.Name == "tpForkSnap"; } }

        private Dictionary<string, string> forkLookNow()
        {
            Dictionary<string, string> d = new Dictionary<string, string>();
            foreach (KeyValuePair<string, Control> c in forkLookControls()) d[c.Key] = ForkSkinColours.Read(c.Value);
            return d;
        }

        // what the display really draws with, beside what the controls say
        private string forkLookDrawn()
        {
            return "back " + Display.DisplayBackgroundColor.ToArgb().ToString("X8") + " grid " + Display.GridColor.ToArgb().ToString("X8") + " " +
                Display.GridPenDark.ToArgb().ToString("X8") + " " + Display.HGridColor.ToArgb().ToString("X8") + " zero " + Display.GridZeroColor.ToArgb().ToString("X8") +
                " text " + Display.GridTextColor.ToArgb().ToString("X8") + " filter " + Display.DisplayFilterColor.ToArgb().ToString("X8") +
                " peaks " + Display.DataPeaksFillColor.ToArgb().ToString("X8") + " line " + Display.DataLineColor.ToArgb().ToString("X8") +
                " fill " + Display.DataFillColor.ToArgb().ToString("X8") + " two-colour " + Display.ForkFillGradient + "/" + Display.ForkLineGradient +
                " sdruno " + ForkSdruno.Fill + " " + ForkSdruno.Shift + " " + ForkSdruno.WfShift + " " + ForkSdruno.WfRangeDb +
                " palettes " + console.RX1ColourScheme + " " + console.RX2ColourScheme + " " + console.TXColourScheme;
        }

        public void ForkSkinSet(string skin)
        {
            comboAppSkin.Text = skin;
            HighDpi.Log("skinset " + comboAppSkin.Text + " | " + forkLookDrawn());
            HighDpi.Log("skinset done");
        }

        public void ForkLookTest()
        {
            const string tag = "looktest", MINE = "AetherSDR Style", ART = "ThetisART";
            int fails = 0;
            Action<bool, string> report = (ok, s) => { if (!ok) fails++; HighDpi.Log(tag + (ok ? " PASS " : " FAIL ") + s); };
            Func<Dictionary<string, string>, IDictionary<string, string>, string> differ = (have, want) =>
            {
                string s = "";
                foreach (KeyValuePair<string, string> w in want)
                    if (!have.ContainsKey(w.Key) || have[w.Key] != w.Value) s += " " + w.Key + " " + (have.ContainsKey(w.Key) ? have[w.Key] : "-") + " want " + w.Value;
                return s;
            };
            Dictionary<string, string> before = null, art = null;
            string drawn = "", drawnArt = "";

            List<Action> plan = new List<Action>
            {
                () => comboAppSkin.Text = MINE,
                () =>
                {
                    before = forkLookNow();
                    drawn = forkLookDrawn();
                    HighDpi.Log(tag + " " + comboAppSkin.Text + ": " + drawn);
                    report(before.Count == ForkSkinColours.Names.Length && _forkLookSkin.Text == "", before.Count + " of " + ForkSkinColours.Names.Length + " controls found, shared set on");
                    report(!_btnForkLookReset.Enabled, "Skin's own colours: off for a skin without colours");
                    comboAppSkin.Text = ART;
                },
                () =>
                {
                    art = new Dictionary<string, string>(ForkTheme.Colours);
                    drawnArt = forkLookDrawn();
                    HighDpi.Log(tag + " " + comboAppSkin.Text + ": " + drawnArt);
                    report(art.Count == ForkSkinColours.Names.Length && differ(forkLookNow(), art) == "", ART + ": every colour of the skin in the controls (" + art.Count + ")" + differ(forkLookNow(), art));
                    report(drawnArt != drawn && drawnArt.Contains("sdruno True -13 15 49") && drawnArt.EndsWith("palettes SDRuno SDRuno SDRuno") && drawnArt.Contains(" zero FFC80000 ") && drawnArt.Contains(" fill E6025FA3 "),
                        "and on the display");
                    clrbtnDataLine.Color = System.Drawing.Color.FromArgb(255, 10, 200, 30);     // the user changes two things
                    ((NumericUpDown)Controls.Find("udForkSdrunoShift", true)[0]).Value = -5;
                    comboAppSkin.Text = MINE;
                },
                () =>
                {
                    report(differ(forkLookNow(), before) == "", "back on " + MINE + ": the colours from before" + differ(forkLookNow(), before));
                    report(forkLookDrawn() == drawn, "and on the display" + (forkLookDrawn() == drawn ? "" : ": " + forkLookDrawn()));
                    comboAppSkin.Text = "OE3IDE-TheBlue";                                      // a skin without the fork's extras
                },
                () =>
                {
                    report(differ(forkLookNow(), before) == "" && forkLookDrawn() == drawn, comboAppSkin.Text + ": the same shared colours" + differ(forkLookNow(), before));
                    comboAppSkin.Text = ART;
                },
                () =>
                {
                    Dictionary<string, string> now = forkLookNow();
                    report(now["clrbtnDataLine"] == "10.200.30.255" && now["udForkSdrunoShift"] == "-5" && now["comboColorPalette"] == "SDRuno" && ForkSdruno.Shift == -5f,
                        ART + " again: as it was left (line " + now["clrbtnDataLine"] + ", shift " + now["udForkSdrunoShift"] + ")");
                    forkResetSkinColours();
                    report(differ(forkLookNow(), art) == "" && forkLookDrawn() == drawnArt, "Skin's own colours: as it came" + differ(forkLookNow(), art));
                    btnApply_Click(this, EventArgs.Empty);
                },
                () => { },
                () => comboAppSkin.Text = MINE,
                () =>
                {
                    report(forkLookDrawn() == drawn, MINE + " on, not applied yet");
                    btnCancel_Click(this, EventArgs.Empty);
                },
                () => { },
                () =>
                {
                    report(comboAppSkin.Text == ART && _forkLookSkin.Text == ART, "Cancel: " + comboAppSkin.Text + " is back (colours of \"" + _forkLookSkin.Text + "\")");
                    report(differ(forkLookNow(), art) == "", "Cancel: its colours in the controls" + differ(forkLookNow(), art));
                    report(forkLookDrawn() == drawnArt, "Cancel: and on the display" + (forkLookDrawn() == drawnArt ? "" : ": " + forkLookDrawn()));
                    HighDpi.Log(tag + " " + (fails == 0 ? "ALL PASS" : fails + " FAILED"));
                }
            };
            int step = 0;
            System.Windows.Forms.Timer t = new System.Windows.Forms.Timer { Interval = 1500 };
            t.Tick += (s, e) =>
            {
                if (IsDisposed || step >= plan.Count) { t.Stop(); HighDpi.Log(tag + " done"); return; }
                try { plan[step++](); }
                catch (Exception ex) { report(false, "exception: " + ex.Message); }
            };
            t.Start();
        }
    }
}
