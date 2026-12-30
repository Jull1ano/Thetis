/*  ForkSnapTest.cs - Jull1ano fork of Thetis

The test hooks of SNAP (ForkSnap.cs): a made-up band in place of the radio's spectrum, so that the marks, the line and
the clicks can be checked and pictured with the radio off.

  THETIS_HIDPI_OPEN=snaptest            the checks: PASS / FAIL lines in the log, then "snaptest done"
  THETIS_HIDPI_OPEN=snapshow[:usb][:rx2]   the band left up with the mouse on a signal, for a picture

This program is free software; you can redistribute it and/or modify it under the terms of the GNU
General Public License as published by the Free Software Foundation; either version 2 of the License,
or (at your option) any later version.
*/

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Windows.Forms;

namespace Thetis
{
    // A made-up band: carriers with sidebands, voices and tones over a noise floor, each at its frequency, so that it
    // stays put when the view moves
    public sealed class ForkSnapTestScene
    {
        public struct Sig
        {
            public double Hz;       // the carrier (a voice: its suppressed one)
            public float Dbm;       // the top level
            public int Kind;        // 0 AM (carrier + sidebands), 1 a USB voice, 2 an LSB voice, 3 a tone
            public double WidthHz;  // AM: each sideband; a voice: how far it reaches from the carrier
        }

        private volatile Sig[] _sigs = new Sig[0];
        public float NoiseDbm = -118f;
        public volatile bool RawNoise;  // the noise as with AVG off: each column's power exponentially distributed

        // another band: what the finders held of the last one is forgotten (a station that goes off the air keeps its
        // mark until its held level has fallen, some seconds for a strong one)
        public void Set(params Sig[] sigs)
        {
            _sigs = sigs ?? new Sig[0];
            Display.ForkSnapForget();
        }
        public static Sig Am(double hz, float dbm, double sideHz) { return new Sig { Hz = hz, Dbm = dbm, Kind = 0, WidthHz = sideHz }; }
        public static Sig Usb(double hz, float dbm, double widthHz) { return new Sig { Hz = hz, Dbm = dbm, Kind = 1, WidthHz = widthHz }; }
        public static Sig Lsb(double hz, float dbm, double widthHz) { return new Sig { Hz = hz, Dbm = dbm, Kind = 2, WidthHz = widthHz }; }
        public static Sig Tone(double hz, float dbm) { return new Sig { Hz = hz, Dbm = dbm, Kind = 3 }; }

        private static float jitter(int a, int b)   // -0.5 .. 0.5
        {
            unchecked
            {
                uint h = (uint)a * 2654435761u ^ (uint)b * 2246822519u;
                h ^= h >> 15;
                h *= 2246822519u;
                h ^= h >> 13;
                return (h & 0xFFFF) / 65535f - 0.5f;
            }
        }

        public void Fill(int rx, float[] dbm, int n, double startHz, double hzPerCol, double tSec)
        {
            Sig[] sigs = _sigs;
            int frame = (int)(tSec * 20.0);
            for (int i = 0; i < n; i++)
            {
                double fc = startHz + (i + 0.5) * hzPerCol;
                float v;
                if (RawNoise)
                {
                    double u = Math.Max(1e-4, Math.Min(0.9999, jitter((int)Math.Floor(fc / hzPerCol), (int)(tSec * 30.0)) + 0.5));
                    v = NoiseDbm + 10f * (float)Math.Log10(-Math.Log(u));
                }
                else
                {
                    v = NoiseDbm + 5f * jitter((int)Math.Floor(fc / hzPerCol), frame);
                }
                foreach (Sig s in sigs)
                {
                    double d = fc - s.Hz;
                    float lv = -1000f;
                    if (s.Kind == 0 || s.Kind == 3)
                    {
                        double dc = d / hzPerCol;   // a peak a few columns wide: a parabola in dB
                        if (Math.Abs(dc) < 2.5) lv = s.Dbm - 6f * (float)(dc * dc);
                        if (s.Kind == 0 && Math.Abs(d) <= s.WidthHz)
                        {
                            int slice = (int)Math.Floor(Math.Abs(d) / 300.0);
                            float sb = s.Dbm - 24f - 8f * (float)(Math.Abs(d) / s.WidthHz) + 3f * (float)Math.Sin(6.2832 * (0.8 * tSec + slice * 0.37));
                            if (sb > lv) lv = sb;
                        }
                    }
                    else
                    {
                        double a = s.Kind == 1 ? d : -d;    // into the voice
                        if (a >= 200.0 && a <= s.WidthHz)
                        {
                            int slice = (int)Math.Floor(a / 250.0);
                            lv = s.Dbm - 6f - 6f * (float)Math.Sin(6.2832 * (0.9 * tSec + slice * 0.37)) - 6f * (float)(a / s.WidthHz);
                        }
                    }
                    if (lv > v) v = lv;
                }
                dbm[i] = v;
            }
        }
    }

    public partial class Console
    {
        // a click on the button, as Windows sends it
        private void _chkForkSnap_Click() { InvokeOnClick(_chkForkSnap, EventArgs.Empty); }
        private void _chkForkMarks_Click() { InvokeOnClick(_chkForkMarks, EventArgs.Empty); }

        private void forkSnapTest(string[] parts)
        {
            string tag = parts[0];
            bool show = tag == "snapshow";
            bool showUsb = show && parts.Length > 1 && parts[1] == "usb";
            CultureInfo ci = CultureInfo.InvariantCulture;
            ForkSnapTestScene scene = new ForkSnapTestScene();
            int fails = 0;
            Action<bool, string> report = (ok, what) =>
            {
                if (!ok) fails++;
                HighDpi.Log(tag + " " + (ok ? "PASS" : "FAIL") + " " + what);
            };
            Func<int, double> vfoHz = (rx) => Math.Round((rx == 2 ? VFOBFreq : VFOAFreq) * 1e6);
            Func<int, int> yOf = (rx) => rx == 2 ? pnlDisplay.Height * 5 / 8 : (rx2_enabled ? pnlDisplay.Height / 8 : pnlDisplay.Height / 4);
            Action<int, int> mv = (x, y) => pnlDisplay_MouseMove(pnlDisplay, new MouseEventArgs(MouseButtons.None, 0, x, y, 0));
            Action<int, int> click = (x, y) =>
            {
                mv(x, y);
                pnlDisplay_MouseDown(pnlDisplay, new MouseEventArgs(MouseButtons.Left, 1, x, y, 0));
                pnlDisplay_MouseUp(pnlDisplay, new MouseEventArgs(MouseButtons.Left, 1, x, y, 0));
            };
            Func<int, double, int> xOf = (rx, hz) =>
            {
                int x;
                Display.ForkSnapXOfHz(rx, hz, pnlDisplay.Width, out x);
                return x;
            };
            Func<int, int, double> hzOfX = (rx, x) =>
            {
                double s, w;
                Display.ForkSnapViewOf(rx, out s, out w);
                return s + (x + 0.5) / pnlDisplay.Width * w;
            };
            Action<int> setStep = (hz) =>
            {
                for (int i = 0; i < tune_step_list.Count; i++)
                    if (tune_step_list[i].StepHz == hz) { TuneStepIndex = i; return; }
                HighDpi.Log(tag + " FAIL no " + hz + " Hz tune step");
            };
            Func<double, double, double> grid = (hz, g) => Math.Round(hz / g, MidpointRounding.AwayFromZero) * g;
            Func<int, string> marksText = (rx) =>
            {
                List<string> l = new List<string>();
                foreach (ForkSnapEngine.Mark m in Display.ForkSnapMarksDrawn(rx))
                    l.Add(ForkSnap.MarkKHz(m.TuneHz) + " (+" + m.AboveDb.ToString("0", ci) + ")");
                return string.Join(" ", l.ToArray());
            };
            // the marks are exactly these frequencies (Hz)
            Action<int, string, double[]> marksAre = (rx, what, want) =>
            {
                ForkSnapEngine.Mark[] got = Display.ForkSnapMarksDrawn(rx);
                bool ok = got.Length == want.Length;
                foreach (double w in want)
                {
                    bool found = false;
                    foreach (ForkSnapEngine.Mark m in got) if (Math.Abs(m.TuneHz - w) < 1.0) found = true;
                    ok = ok && found;
                }
                List<string> wl = new List<string>();
                foreach (double w in want) wl.Add(ForkSnap.MarkKHz(w));
                report(ok, "RX" + rx + " marks " + what + ": " + marksText(rx) + " | labels " + Display.ForkSnapLabelsDrawn(rx) + " | want " + string.Join(" ", wl.ToArray()));
            };
            // a click at the frequency moves the VFO to want (within tolHz)
            Action<int, string, double, double, double> clickTo = (rx, what, atHz, want, tolHz) =>
            {
                int x = xOf(rx, atHz);
                double before = vfoHz(rx);
                click(x, yOf(rx));
                double got = vfoHz(rx);
                report(Math.Abs(got - want) <= tolHz, "RX" + rx + " " + what + ": click x " + x + " (" + hzOfX(rx, x).ToString("0", ci) + " Hz) VFO " +
                    before.ToString("0", ci) + " -> " + got.ToString("0", ci) + " want " + want.ToString("0", ci) + (tolHz > 0.5 ? " +-" + tolHz.ToString("0", ci) : ""));
            };

            double start = 0, width = 0, hpp = 0;
            double a1 = 0, a2 = 0, a3 = 0, empty = 0, tone = 0, u1 = 0, u2 = 0, spur = 0, l1 = 0, b1 = 0;
            bool wasOn = ForkSnap.On, wasMarks = ForkSnap.Marks, wasFreqs = ForkSnap.MarkFreqs, wasInverted = ForkSnap.Inverted;
            int wasTarget = ForkSnap.Target;
            bool wasSync = VFOSync;
            Action view = () =>
            {
                Display.ForkSnapViewOf(1, out start, out width);
                hpp = width / Math.Max(1, pnlDisplay.Width);
            };
            Action wait = () => { };
            List<Action> plan = new List<Action>();

            // ---- AM, 5 kHz step, CTUN on, the VFO in the middle of the view
            plan.Add(() =>
            {
                ForkSnap.On = true;
                ForkSnap.Marks = true;
                ForkSnap.MarkFreqs = true;
                ForkSnap.Inverted = false;
                ForkSnap.RaiseChanged();
                if (!show) ForkSnap.Target = 2;
                if (rx2_enabled) RX2Enabled = false;
                if (show && Array.IndexOf(parts, "rx2") > 0) RX2Enabled = true;
                if (_click_tune_display) ClickTuneDisplay = false;
                RX1DSPMode = showUsb ? DSPMode.USB : DSPMode.AM;
                VFOAFreq = showUsb ? 14.200 : 7.100;
                ClickTuneDisplay = true;
                setStep(showUsb ? 100 : 5000);
            });
            plan.Add(() =>
            {
                view();
                HighDpi.Log(tag + " view " + start.ToString("0", ci) + " + " + width.ToString("0", ci) + " Hz, " + hpp.ToString("0.0", ci) + " Hz/px, panel " +
                    pnlDisplay.Width + " x " + pnlDisplay.Height + ", scale " + HighDpi.Scale.ToString("0.00", ci) + ", CTUN " + _click_tune_display +
                    ", click tune mode " + current_click_tune_mode + ", step " + CurrentTuneStepHz + ", display " + Display.CurrentDisplayMode + ", power " + PowerOn);
                if (show)
                {
                    if (showUsb)
                    {
                        // a busy SSB band: voices on whole and half kHz, a carrier alone, two tones
                        double c = grid(start + 0.5 * width, 1000);
                        double k = Math.Max(1.0, Math.Floor(0.07 * width / 1000.0)) * 1000.0;
                        scene.Set(ForkSnapTestScene.Usb(c - 5 * k, -84, 2600), ForkSnapTestScene.Usb(c - 4 * k + 500, -72, 2700),
                            ForkSnapTestScene.Usb(c - 3 * k, -90, 2400), ForkSnapTestScene.Usb(c - 2 * k, -78, 2700),
                            ForkSnapTestScene.Usb(c + 2 * k, -66, 2800), ForkSnapTestScene.Usb(c + 3 * k + 500, -88, 2500),
                            ForkSnapTestScene.Usb(c + 4 * k, -80, 2700), ForkSnapTestScene.Usb(c + 5 * k, -93, 2300),
                            ForkSnapTestScene.Tone(c + 1.4 * k, -85));
                        a3 = c + 2 * k;
                    }
                    else
                    {
                        // a broadcast band: carriers every 5 kHz at many levels
                        List<ForkSnapTestScene.Sig> l = new List<ForkSnapTestScene.Sig>();
                        double c = grid(start + 0.5 * width, 5000);
                        double k = Math.Max(1.0, Math.Floor(0.045 * width / 5000.0)) * 5000.0;
                        float[] lv = { -96, -70, -84, -58, -90, -76, -101, -66, -88, -62, -94, -74, -81, -68, -98, -72, -86, -60 };
                        int j = 0;
                        for (int i = -9; i <= 9; i++)
                        {
                            if (i == 0) continue;   // the VFO's place
                            l.Add(ForkSnapTestScene.Am(c + i * k, lv[j++ % lv.Length], 4200));
                        }
                        scene.Set(l.ToArray());
                        a3 = c + 3 * k;
                    }
                }
                else
                {
                    a1 = grid(start + 0.22 * width, 5000);
                    a2 = grid(start + 0.36 * width, 5000) + 1300;
                    a3 = grid(start + 0.78 * width, 5000);
                    empty = grid(start + 0.64 * width, 10);
                    scene.Set(ForkSnapTestScene.Am(a1, -75, 4000), ForkSnapTestScene.Am(a2, -82, 4000), ForkSnapTestScene.Am(a3, -62, 4500));
                }
                Display.ForkSnapTest = scene.Fill;
            });
            plan.Add(wait);
            plan.Add(wait);

            if (show)
            {
                // the mouse a few pixels off a signal, kept there
                plan.Add(() =>
                {
                    HighDpi.Log(tag + " marks: " + marksText(1) + " | labels " + Display.ForkSnapLabelsDrawn(1));
                });
            }
            else
            {
                plan.Add(() => marksAre(1, "AM, 5 kHz step", new double[] { a1, a2 - 1300, a3 }));
                plan.Add(() => clickTo(1, "AM beside the carrier (5 px)", a1 + HighDpi.Px(5) * hpp, a1, 0));
                plan.Add(() => clickTo(1, "AM on a sideband of a station 1.3 kHz off the step", a2 + 2000, a2 - 1300, 0));
                plan.Add(() => clickTo(1, "empty spot (stock click)", empty, empty, Math.Max(5000, 2 * hpp)));
                plan.Add(() =>
                {
                    ForkSnap.TestShift = true;
                    clickTo(1, "Shift: the carrier itself, off the step", a2 + HighDpi.Px(3) * hpp, a2, 10);
                    ForkSnap.TestShift = null;
                });
                plan.Add(() =>
                {
                    // the mouse beside the strongest station: the tag reads the frequency a click tunes
                    mv(xOf(1, a3) + HighDpi.Px(5), yOf(1));
                });
                plan.Add(() =>
                {
                    string t = Display.ForkSnapTagText(1), want = ForkSnap.Dotted(a3);
                    report(t == want, "RX1 tag with the mouse beside a station: \"" + t + "\" want \"" + want + "\"");
                    ForkSnap.Target = 1;
                });
                plan.Add(() =>
                {
                    string t = Display.ForkSnapTagText(1);
                    report(t.StartsWith("CLICK  " + ForkSnap.Dotted(a3) + " AM  +"), "RX1 CLICK box: \"" + t + "\"");
                    ForkSnap.Target = 0;
                });
                plan.Add(() =>
                {
                    string t = Display.ForkSnapTagText(1);
                    report(t == "", "RX1 nothing by the line: \"" + t + "\"");
                    ForkSnap.Target = 2;
                    ForkSnap.TestAlt = true;
                });
                plan.Add(() =>
                {
                    string t = Display.ForkSnapTagText(1);
                    report(t == "", "RX1 Alt held: no tag (\"" + t + "\")");
                    setStep(10);
                    double at = a3 + HighDpi.Px(6) * hpp;
                    clickTo(1, "Alt + click beside a station: the exact spot", at, hzOfX(1, xOf(1, at)), Math.Max(10, 1.5 * hpp));
                    report(Math.Abs(vfoHz(1) - a3) > 2 * hpp, "RX1 Alt + click did not snap (VFO " + vfoHz(1).ToString("0", ci) + ", station " + a3.ToString("0", ci) + ")");
                    ForkSnap.TestAlt = null;
                });
                plan.Add(() =>
                {
                    _chkForkSnap_Click();
                    report(!ForkSnap.On && !_chkForkSnap.Checked, "the SNAP button: off");
                    double at = a1 + HighDpi.Px(6) * hpp;
                    clickTo(1, "SNAP off: the exact spot", at, hzOfX(1, xOf(1, at)), Math.Max(10, 1.5 * hpp));
                    report(Math.Abs(vfoHz(1) - a1) > 2 * hpp, "RX1 SNAP off did not snap (VFO " + vfoHz(1).ToString("0", ci) + ", station " + a1.ToString("0", ci) + ")");
                });
                plan.Add(() =>
                {
                    report(Display.ForkSnapMarksDrawn(1).Length == 3 && Display.ForkSnapTagText(1) == "", "RX1 SNAP off: the marks stay, no line (" + Display.ForkSnapMarksDrawn(1).Length + " marks, \"" + Display.ForkSnapTagText(1) + "\")");
                    _chkForkMarks_Click();
                });
                plan.Add(() =>
                {
                    report(!ForkSnap.Marks && !_chkForkMarks.Checked && !_chkForkSnap.Checked && Display.ForkSnapMarksDrawn(1).Length == 0, "both buttons off: no marks (" + Display.ForkSnapMarksDrawn(1).Length + ")");
                    _chkForkSnap_Click();
                    report(ForkSnap.On && _chkForkSnap.Checked, "the SNAP button: on");
                    setStep(5000);
                });
                plan.Add(() =>
                {
                    report(Display.ForkSnapMarksDrawn(1).Length == 0, "RX1 marks off: none drawn (" + Display.ForkSnapMarksDrawn(1).Length + ")");
                    clickTo(1, "marks off, SNAP still on", a3 + HighDpi.Px(5) * hpp, a3, 0);
                    ForkSnap.Marks = true;
                });

                // ---- noise as with AVG off: one carrier, no marks on the noise's own peaks
                plan.Add(() =>
                {
                    scene.RawNoise = true;
                    ForkSnapEngine.FloorOfFrame = true;
                    scene.Set(ForkSnapTestScene.Tone(a1, -85));
                });
                for (int i = 0; i < 3; i++) plan.Add(wait);
                plan.Add(() =>
                {
                    HighDpi.Log(tag + " noise as with AVG off, the floor taken from the frame (as ArtSDR): " + Display.ForkSnapMarksDrawn(1).Length + " marks");
                    ForkSnapEngine.FloorOfFrame = false;
                    scene.Set(ForkSnapTestScene.Tone(a1, -85));
                });
                for (int i = 0; i < 3; i++) plan.Add(wait);
                plan.Add(() =>
                {
                    marksAre(1, "noise as with AVG off, the floor from the held levels", new double[] { a1 });
                    double at = empty + 7000, tune;
                    float above;
                    bool found = Display.ForkSnapAtX(1, xOf(1, at), pnlDisplay.Width, false, out tune, out above);
                    report(!found, "RX1 noise as with AVG off: no signal for SNAP on the noise" + (found ? " (found " + tune.ToString("0", ci) + " +" + above.ToString("0", ci) + " dB)" : ""));
                    scene.RawNoise = false;
                });

                // ---- CW: a tone, the step 100 Hz (on the step), then Shift (the tone itself)
                plan.Add(() =>
                {
                    RX1DSPMode = DSPMode.CWU;
                    setStep(100);
                });
                plan.Add(() =>
                {
                    setStep(100);
                    view();
                    tone = grid(start + 0.30 * width, 100) + 30;
                    scene.Set(ForkSnapTestScene.Tone(tone, -88));
                });
                plan.Add(wait);
                plan.Add(wait);
                plan.Add(() =>
                {
                    marksAre(1, "CWU, 100 Hz step", new double[] { tone - 30 });
                    clickTo(1, "CW beside a tone, on the 100 Hz step", tone - HighDpi.Px(5) * hpp, tone - 30, 0);
                });
                plan.Add(() =>
                {
                    VFOAFreq = Math.Round((start + 0.6 * width) * 1e-6, 6);    // away again
                });
                plan.Add(() =>
                {
                    ForkSnap.TestShift = true;
                    clickTo(1, "CW Shift: the tone itself", tone + HighDpi.Px(4) * hpp, tone, 10);
                    ForkSnap.TestShift = null;
                });

                // ---- USB: two voices (carriers on a whole kHz and on a half), a carrier alone
                plan.Add(() =>
                {
                    RX1DSPMode = DSPMode.USB;
                    VFOAFreq = Math.Round((start + 0.5 * width) * 1e-6, 6);
                });
                plan.Add(() =>
                {
                    setStep(100);   // after the mode: the band memory brings back the step last used in it
                    view();
                    u1 = grid(start + 0.25 * width, 1000);
                    u2 = grid(start + 0.72 * width, 1000) + 500;
                    spur = grid(start + 0.40 * width, 10);
                    scene.Set(ForkSnapTestScene.Usb(u1, -80, 2700), ForkSnapTestScene.Usb(u2, -86, 2600), ForkSnapTestScene.Tone(spur, -70));
                });
                for (int i = 0; i < 6; i++) plan.Add(wait);
                plan.Add(() =>
                {
                    marksAre(1, "USB: one a voice, on its carrier; none on the carrier alone", new double[] { u1, u2 });
                    clickTo(1, "USB in the middle of a voice", u1 + 1400, u1, 0);
                });
                plan.Add(() => clickTo(1, "USB near the far end of the other voice", u2 + 2200, u2, 0));
                plan.Add(() =>
                {
                    // a carrier alone is no station: SNAP finds nothing there, the click is the stock one (on the tune step)
                    double at = spur + HighDpi.Px(4) * hpp, tune;
                    float above;
                    bool found = Display.ForkSnapAtX(1, xOf(1, at), pnlDisplay.Width, false, out tune, out above);
                    report(!found, "RX1 USB beside a carrier alone: no signal for SNAP" + (found ? " (found " + tune.ToString("0", ci) + ")" : ""));
                    clickTo(1, "USB beside a carrier alone: a plain click", at, hzOfX(1, xOf(1, at)), Math.Max(CurrentTuneStepHz, 1.5 * hpp));
                });

                // ---- LSB: a voice under its carrier
                plan.Add(() =>
                {
                    RX1DSPMode = DSPMode.LSB;
                    VFOAFreq = Math.Round((start + 0.5 * width) * 1e-6, 6);
                });
                plan.Add(() =>
                {
                    setStep(100);
                    view();
                    l1 = grid(start + 0.30 * width, 1000);
                    scene.Set(ForkSnapTestScene.Lsb(l1, -78, 2700));
                });
                for (int i = 0; i < 6; i++) plan.Add(wait);
                plan.Add(() =>
                {
                    marksAre(1, "LSB", new double[] { l1 });
                    clickTo(1, "LSB in the middle of a voice", l1 - 1500, l1, 0);
                });

                // ---- RX2: its own panadapter, its own VFO
                plan.Add(() =>
                {
                    RX1DSPMode = DSPMode.AM;
                    setStep(5000);
                    if (wasSync) VFOSync = false;   // the two VFOs each on their own
                    RX2Enabled = true;
                    if (_click_tune_rx2_display) ClickTuneRX2Display = false;
                    RX2DSPMode = DSPMode.AM;
                    VFOBFreq = 7.100;
                    ClickTuneRX2Display = true;
                });
                plan.Add(() =>
                {
                    double s2, w2;
                    Display.ForkSnapViewOf(2, out s2, out w2);
                    b1 = grid(s2 + 0.30 * w2, 5000);
                    view();
                    a1 = grid(start + 0.70 * width, 5000);
                    scene.Set(ForkSnapTestScene.Am(b1, -72, 4000), ForkSnapTestScene.Am(a1, -70, 4000));
                    HighDpi.Log(tag + " RX2 on " + rx2_enabled + ", VFO sync was " + wasSync + ", CTUN RX2 " + _click_tune_rx2_display + ", view " + s2.ToString("0", ci) + " + " + w2.ToString("0", ci) +
                        " Hz, RX1 view " + start.ToString("0", ci) + " + " + width.ToString("0", ci));
                });
                plan.Add(wait);
                plan.Add(wait);
                plan.Add(() =>
                {
                    double s2, w2;
                    Display.ForkSnapViewOf(2, out s2, out w2);
                    double hpp2 = w2 / Math.Max(1, pnlDisplay.Width);
                    double a = vfoHz(1);
                    clickTo(2, "RX2 AM beside the carrier", b1 + HighDpi.Px(5) * hpp2, b1, 0);
                    report(vfoHz(1) == a, "RX1 untouched by the RX2 click (" + vfoHz(1).ToString("0", ci) + ")");
                });
                plan.Add(() =>
                {
                    double b = vfoHz(2);
                    clickTo(1, "RX1 AM beside the carrier, RX2 on", a1 + HighDpi.Px(5) * hpp, a1, 0);
                    report(vfoHz(2) == b, "RX2 untouched by the RX1 click (" + vfoHz(2).ToString("0", ci) + ")");
                });
                plan.Add(() =>
                {
                    RX2Enabled = false;
                    if (wasSync) VFOSync = true;
                    Display.ForkSnapTest = null;
                    ForkSnap.On = wasOn;
                    ForkSnap.Marks = wasMarks;
                    ForkSnap.MarkFreqs = wasFreqs;
                    ForkSnap.Target = wasTarget;
                    ForkSnap.Inverted = wasInverted;
                    typeof(Control).GetMethod("OnMouseDown", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).Invoke(
                        _chkForkMarks, new object[] { new MouseEventArgs(MouseButtons.Right, 1, 5, 5, 0) });
                    report(SetupForm.Visible && SetupForm.ForkSnapTabShown, "a right click on Marks opens Setup > Appearance > Snap");
                    SetupForm.Hide();
                    ForkSnap.Save();    // the buttons saved the test's own values on the way
                    ForkSnap.RaiseChanged();
                    HighDpi.Log(tag + " " + (fails == 0 ? "ALL PASS" : fails + " FAILED"));
                });
            }

            int step = 0;
            System.Windows.Forms.Timer tp = new System.Windows.Forms.Timer();
            tp.Interval = 900;
            tp.Tick += (s9, e9) =>
            {
                if (IsDisposed || Disposing || !Visible) { tp.Stop(); return; }
                if (step < plan.Count)
                {
                    try { plan[step++](); }
                    catch (Exception ex) { HighDpi.Log(tag + " FAIL exception: " + ex.Message); }
                }
                else if (show)
                {
                    // the picture: the mouse stays beside the station (USB: inside the voice)
                    mv(xOf(1, a3 + (showUsb ? 1200 : 0)) + (showUsb ? 0 : HighDpi.Px(5)), yOf(1));
                }
                else { tp.Stop(); HighDpi.Log(tag + " done"); }
            };
            tp.Start();
        }
    }
}
