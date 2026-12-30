/*  ForkSnapTest.cs - Jull1ano fork of Thetis

The test hooks of SNAP (ForkSnap.cs): a made-up band in place of the radio's spectrum, so that the marks, the line and
the clicks can be checked and pictured with the radio off.

  THETIS_HIDPI_OPEN=snaptest            the checks: PASS / FAIL lines in the log, then "snaptest done"
  THETIS_HIDPI_OPEN=snapshow[:usb][:rx2][:shift]   the band left up with the mouse on a signal, for a picture; shift:
                                      SNAP off, Shift held, the mouse on a station inside the passband
  THETIS_HIDPI_OPEN=snapbins          the radio off: a tone fed to the analyzer; the FFT's bins and the columns put it on
                                      the same frequency
  THETIS_HIDPI_OPEN=snapvoice[:show][:columns]  the radio off: made-up speech in USB, then in LSB, fed to the analyzer: each voice's
                                      mark, a click and a Shift + click. With THETIS_SNAP_IQ=<16 bit I/Q wav>|<centre
                                      kHz>|<U or L>|<carriers known, kHz, with commas> a recording instead (each station's
                                      readings; it passes when nine in ten are right). show: the mouse stays on the first;
                                      columns: the stations from the display's columns, as before the FFT's bins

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

        // the same band as the FFT's bins (ForkSnapFine.Test)
        public bool Bins(int rx, double zeroHz, out double[] power, out double binHz)
        {
            const int n = 65536;
            binHz = 192000.0 / n;
            float[] dbm = new float[n];
            Fill(rx, dbm, n, zeroHz - (n / 2 + 0.5) * binHz, binHz, Display.ForkSnapNowSec);
            power = new double[n];
            for (int i = 0; i < n; i++) power[i] = Math.Pow(10.0, 0.1 * dbm[i]);
            return true;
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
            bool showShift = show && Array.IndexOf(parts, "shift") > 0;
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
            Action<int, int> press = (x, y) => pnlDisplay_MouseDown(pnlDisplay, new MouseEventArgs(MouseButtons.Left, 1, x, y, 0));
            Action<int, int> drag = (x, y) => pnlDisplay_MouseMove(pnlDisplay, new MouseEventArgs(MouseButtons.Left, 0, x, y, 0));
            Action<int, int> release = (x, y) => pnlDisplay_MouseUp(pnlDisplay, new MouseEventArgs(MouseButtons.Left, 1, x, y, 0));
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
            double c1 = 0, c2 = 0, c3 = 0;
            int fLow = 0, fHigh = 0;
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

            if (!show)
            {
                double[] hz = { 3728000, 3728500, 3728010, 14000000, 144312500, 531000, 7100000 };
                string[] want = { "3.728", "3.728.500", "3.728.010", "14.000", "144.312.500", "531", "7.100" };
                for (int i = 0; i < hz.Length; i++)
                    report(ForkSnap.Dotted(hz[i]) == want[i], "the tag's text of " + hz[i].ToString("0", ci) + ": \"" + ForkSnap.Dotted(hz[i]) + "\" want \"" + want[i] + "\"");
            }

            // ---- AM, 5 kHz step, CTUN on, the VFO in the middle of the view
            plan.Add(() =>
            {
                ForkSnap.On = !showShift;
                ForkSnap.Marks = true;
                ForkSnap.TestShift = false;     // not the keys somebody types on meanwhile
                ForkSnap.TestAlt = false;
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
                        a3 = c + 3 * k;
                        if (showShift)
                        {
                            a3 = vfoHz(1) + 3137;       // a station inside the passband, off the step
                            l.Add(ForkSnapTestScene.Tone(a3, -64));
                        }
                        scene.Set(l.ToArray());
                    }
                }
                else
                {
                    a1 = grid(start + 0.22 * width, 5000);
                    a2 = grid(start + 0.36 * width, 5000) + 1337;
                    a3 = grid(start + 0.78 * width, 5000);
                    empty = grid(start + 0.64 * width, 10);
                    scene.Set(ForkSnapTestScene.Am(a1, -75, 4000), ForkSnapTestScene.Am(a2, -82, 4000), ForkSnapTestScene.Am(a3, -62, 4500));
                }
                Display.ForkSnapTest = scene.Fill;
                ForkSnapFine.Test = scene.Bins;
                if (showShift) ForkSnap.TestShift = true;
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
                plan.Add(() => marksAre(1, "AM, 5 kHz step", new double[] { a1, a2 - 1337, a3 }));
                plan.Add(() => clickTo(1, "AM beside the carrier (5 px)", a1 + HighDpi.Px(5) * hpp, a1, 0));
                plan.Add(() => clickTo(1, "AM on a sideband of a station 1.3 kHz off the step", a2 + 2000, a2 - 1337, 0));
                plan.Add(() => clickTo(1, "empty spot (stock click)", empty, empty, Math.Max(5000, 2 * hpp)));
                plan.Add(() =>
                {
                    ForkSnapFine.Test = null;       // no FFT bins (the radio off): from the columns
                });
                plan.Add(() =>
                {
                    ForkSnap.TestShift = true;
                    clickTo(1, "Shift, no FFT bins: the carrier to 10 Hz", a2 + HighDpi.Px(3) * hpp, a2, 10);
                    ForkSnap.TestShift = false;
                    ForkSnapFine.Test = scene.Bins;
                    VFOAFreq = Math.Round((start + 0.55 * width) * 1e-6, 6);    // away again
                });
                plan.Add(() =>
                {
                    ForkSnap.TestShift = true;
                    clickTo(1, "Shift: the carrier itself on the FFT's bins, off the step", a2 + HighDpi.Px(3) * hpp, a2, 1);
                    ForkSnap.TestShift = false;
                });
                plan.Add(() =>
                {
                    // the wheel after it: back onto the step
                    double at = vfoHz(1);
                    System.Drawing.Point p = PointToClient(pnlDisplay.PointToScreen(new System.Drawing.Point(xOf(1, empty), yOf(1))));
                    ActiveControl = btnHidden;
                    Console_MouseWheel(this, new MouseEventArgs(MouseButtons.None, 0, p.X, p.Y, 120));
                    double up = vfoHz(1), wantUp = (Math.Floor(at / 5000) + 1) * 5000;
                    Console_MouseWheel(this, new MouseEventArgs(MouseButtons.None, 0, p.X, p.Y, -120));
                    double down = vfoHz(1);
                    report(up == wantUp && down == wantUp - 5000, "the wheel after a Shift + click: " + at.ToString("0", ci) + " up " + up.ToString("0", ci) + " down " + down.ToString("0", ci));
                });

                // ---- Shift with SNAP and Marks off, inside the passband and on its edge
                plan.Add(() =>
                {
                    ForkSnap.On = false;
                    ForkSnap.Marks = false;
                    ForkSnap.RaiseChanged();
                    UpdateRX1Filters(-5000, 5000);
                    VFOAFreq = Math.Round(grid(start + 0.5 * width, 5000) * 1e-6, 6);
                    c1 = vfoHz(1) + 2913;
                    c2 = vfoHz(1) - 5000;
                    c3 = grid(start + 0.8 * width, 5000) + 777;
                    scene.Set(ForkSnapTestScene.Tone(c1, -70), ForkSnapTestScene.Tone(c2, -74), ForkSnapTestScene.Am(c3, -66, 4000));
                });
                plan.Add(wait);
                plan.Add(() =>
                {
                    double v = vfoHz(1);
                    clickTo(1, "SNAP off, no Shift, on a signal inside the passband: the VFO stays", c1, v, 0);
                    ForkSnap.TestShift = true;
                    mv(xOf(1, c1) + HighDpi.Px(3), yOf(1));
                });
                plan.Add(() =>
                {
                    int was = DisplayCursorX, put = xOf(1, c1) + HighDpi.Px(3);
                    mv(put, yOf(1));
                    System.Threading.Thread.Sleep(250);     // the display thread draws on; no move of the real mouse comes in between
                    string t = Display.ForkSnapTagText(1), want = ForkSnap.Dotted(c1);
                    report(t == want, "SNAP off, Shift held inside the passband: the tag \"" + t + "\" want \"" + want + "\" (cursor put at " + put + ", before " + was + ", now " + DisplayCursorX +
                        ", the real mouse at " + pnlDisplay.PointToClient(Control.MousePosition).X + ")");
                    double v = vfoHz(1);
                    int x = xOf(1, c1), y = yOf(1);
                    fLow = radio.GetDSPRX(0, 0).RXFilterLow; fHigh = radio.GetDSPRX(0, 0).RXFilterHigh;
                    // pressed and moved: the stock drag of the whole filter
                    press(x, y);
                    report(_forkShiftPress != null, "Shift pressed on a signal inside the passband: held");
                    drag(x + 1, y);
                    bool still = radio.GetDSPRX(0, 0).RXFilterLow == fLow && _forkShiftPress != null;
                    drag(x + HighDpi.Px(10), y);
                    drag(x + HighDpi.Px(20), y);
                    int l2 = radio.GetDSPRX(0, 0).RXFilterLow, h2 = radio.GetDSPRX(0, 0).RXFilterHigh;
                    release(x + HighDpi.Px(20), y);
                    double moved = HighDpi.Px(20) * hpp;
                    report(still && vfoHz(1) == v && Math.Abs(l2 - fLow - moved) < 3 * hpp && Math.Abs(h2 - fHigh - moved) < 3 * hpp,
                        "Shift + drag inside the passband moves the filter as stock: " + fLow + " .. " + fHigh + " -> " + l2 + " .. " + h2 + " (dragged " + moved.ToString("0", ci) + " Hz), VFO " + vfoHz(1).ToString("0", ci));
                    UpdateRX1Filters(fLow, fHigh);
                });
                plan.Add(() =>
                {
                    // Shift let go before the button: a plain click, which moves nothing in the passband
                    double v = vfoHz(1);
                    int x = xOf(1, c1), y = yOf(1);
                    mv(x, y);
                    press(x, y);
                    ForkSnap.TestShift = false;
                    release(x, y);
                    report(vfoHz(1) == v && _forkShiftPress == null, "Shift let go before the button: a plain click (VFO " + vfoHz(1).ToString("0", ci) + ")");
                    ForkSnap.TestShift = true;
                    clickTo(1, "Shift + click inside the passband, SNAP off", c1 + HighDpi.Px(4) * hpp, c1, 1);
                    VFOAFreq = Math.Round(v * 1e-6, 6);
                });
                plan.Add(() =>
                {
                    // on the filter's low edge
                    double v = vfoHz(1);
                    int x = xOf(1, c2), y = yOf(1);
                    mv(x, y);
                    report(Display.HightlightFilterEdgeRX1 == -1, "the mouse is on the filter's low edge (" + Display.HightlightFilterEdgeRX1 + ")");
                    press(x, y);
                    drag(x - HighDpi.Px(10), y);
                    drag(x - HighDpi.Px(20), y);
                    int l2 = radio.GetDSPRX(0, 0).RXFilterLow;
                    release(x - HighDpi.Px(20), y);
                    report(vfoHz(1) == v && l2 < fLow - 10 * hpp, "Shift + drag on the filter's edge moves the edge: " + fLow + " -> " + l2);
                    UpdateRX1Filters(fLow, fHigh);
                });
                plan.Add(() =>
                {
                    clickTo(1, "Shift + click on the filter's edge", c2, c2, 1);
                    clickTo(1, "Shift + click beside a station, SNAP off", c3 + HighDpi.Px(5) * hpp, c3, 1);
                    ClickTuneDisplay = false;
                });
                plan.Add(wait);
                plan.Add(() =>
                {
                    // CTUN off: a press drags the spectrum, the Shift + click still tunes
                    double v = vfoHz(1);
                    clickTo(1, "CTUN off, Shift + click", c1, c1, 1);
                    report(Math.Abs(v - c1) > 100, "CTUN off: the VFO was elsewhere (" + v.ToString("0", ci) + ")");
                    ForkSnap.TestShift = false;
                    VFOAFreq = Math.Round((start + 0.5 * width) * 1e-6, 6);
                    ClickTuneDisplay = true;
                    ForkSnap.On = true;
                    ForkSnap.Marks = true;
                    ForkSnap.RaiseChanged();
                    scene.Set(ForkSnapTestScene.Am(a1, -75, 4000), ForkSnapTestScene.Am(a2, -82, 4000), ForkSnapTestScene.Am(a3, -62, 4500));
                });
                plan.Add(() => view());
                plan.Add(wait);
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
                    ForkSnap.TestAlt = false;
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
                    clickTo(1, "CW Shift: the tone itself", tone + HighDpi.Px(4) * hpp, tone, 1);
                    ForkSnap.TestShift = false;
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
                plan.Add(() =>
                {
                    // the voice now lies inside the passband: Shift + click finds its carrier there too
                    VFOAFreq = Math.Round((u1 - 200) * 1e-6, 6);
                    ForkSnap.TestShift = true;
                    clickTo(1, "USB Shift + click on a voice inside the passband", u1 + 1400, u1, 0);
                    ForkSnap.TestShift = false;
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
                    // a station inside RX2's passband
                    c1 = b1 + 2221;
                    scene.Set(ForkSnapTestScene.Tone(c1, -64), ForkSnapTestScene.Am(a1, -70, 4000));
                });
                plan.Add(wait);
                plan.Add(() =>
                {
                    double a = vfoHz(1);
                    ForkSnap.TestShift = true;
                    clickTo(2, "RX2 Shift + click inside its passband", c1, c1, 1);
                    ForkSnap.TestShift = false;
                    report(vfoHz(1) == a, "RX1 untouched by the RX2 Shift + click (" + vfoHz(1).ToString("0", ci) + ")");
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
                    ForkSnapFine.Test = null;
                    ForkSnap.TestShift = ForkSnap.TestAlt = null;
                    ForkSnap.On = wasOn;
                    ForkSnap.Marks = wasMarks;
                    ForkSnap.MarkFreqs = wasFreqs;
                    ForkSnap.Target = wasTarget;
                    ForkSnap.Inverted = wasInverted;
                    typeof(Control).GetMethod("OnMouseDown", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).Invoke(
                        _chkForkMarks, new object[] { new MouseEventArgs(MouseButtons.Right, 1, 5, 5, 0) });
                    report(SetupForm.Visible && SetupForm.ForkSnapTabShown, "a right click on Marks opens Setup > Appearance > Snap");
                    SetupForm.Hide();
                    HighDpi.Log(tag + " frames with a real mouse button held meanwhile: " + ForkSnap.TestButtons);
                    ForkSnap.Save();    // the buttons saved the test's own values on the way
                    ForkSnap.RaiseChanged();
                    HighDpi.Log(tag + " " + (fails == 0 ? "ALL PASS" : fails + " FAILED"));
                });
            }

            forkSnapRun(tag, plan, 900, () =>
            {
                // the picture: the mouse stays beside the station (USB: inside the voice)
                if (show) mv(xOf(1, a3 + (showUsb ? 1200 : 0)) + (showUsb ? 0 : HighDpi.Px(5)), yOf(1));
                return show;
            });
        }

        // the steps one after the other, then again and again last() while it says so
        private void forkSnapRun(string tag, List<Action> plan, int everyMs, Func<bool> last)
        {
            int step = 0;
            System.Windows.Forms.Timer tp = new System.Windows.Forms.Timer();
            tp.Interval = everyMs;
            tp.Tick += (s9, e9) =>
            {
                if (IsDisposed || Disposing || !Visible) { tp.Stop(); return; }
                if (step < plan.Count)
                {
                    try { plan[step++](); }
                    catch (Exception ex) { HighDpi.Log(tag + " FAIL exception: " + ex.Message); }
                }
                else if (last == null || !last()) { tp.Stop(); HighDpi.Log(tag + " done"); }
            };
            tp.Start();
        }

        // Does the bin ForkSnapFine names lie on the frequency the panadapter's columns show it at? The radio off, a tone fed
        // straight into the analyzer of RX1 (at the pace of its sample rate), its place read from both.
        [System.Runtime.InteropServices.DllImport("WDSP.dll", EntryPoint = "Spectrum", CallingConvention = System.Runtime.InteropServices.CallingConvention.Cdecl)]
        private static extern unsafe void forkFeedAnalyzer(int disp, int ss, int LO, double* pI, double* pQ);    // dINREAL is double (SpecHPSDRDLL.Spectrum, unused, says float)

        private void forkSnapBinsTest()
        {
            const string tag = "snapbins";
            CultureInfo ci = CultureInfo.InvariantCulture;
            if (PowerOn) { HighDpi.Log(tag + " FAIL the radio is on"); return; }
            int fails = 0;
            double toneHz = 0;      // from the analyzer's middle
            bool feeding = true;
            List<Action> plan = new List<Action>();
            SpecHPSDR spec = specRX.GetSpecRX(0);
            int rate = spec.SampleRate, block = spec.BlockSize;
            System.Threading.Thread feeder = new System.Threading.Thread(() =>
            {
                double[] pi = new double[Math.Max(block, 1)], pq = new double[Math.Max(block, 1)];
                double ph = 0;
                long sent = 0;
                System.Diagnostics.Stopwatch sw = System.Diagnostics.Stopwatch.StartNew();
                while (feeding && !IsDisposed)
                {
                    while (feeding && sent < sw.Elapsed.TotalSeconds * rate)
                    {
                        double w = 2.0 * Math.PI * toneHz / rate;
                        for (int i = 0; i < block; i++)
                        {
                            pi[i] = 0.01 * Math.Cos(ph);
                            pq[i] = 0.01 * Math.Sin(ph);
                            ph = (ph + w) % (2.0 * Math.PI);
                        }
                        unsafe { fixed (double* a = pi) fixed (double* b = pq) forkFeedAnalyzer(0, 0, 0, a, b); }
                        sent += block;
                    }
                    System.Threading.Thread.Sleep(2);
                }
            });
            feeder.IsBackground = true;
            double[] tones = { 12345.6, -23456.7, 31.5, -3021.3 };
            plan.Add(() =>
            {
                RX1DSPMode = DSPMode.AM;
                VFOAFreq = 7.100;
                ClickTuneDisplay = true;
                HighDpi.Log(tag + " rate " + rate + ", block " + block + ", FFT " + spec.FFTSize + " (" + ((double)rate / spec.FFTSize).ToString("0.00", ci) + " Hz a bin), view " +
                    Display.RXDisplayLow + " .. " + Display.RXDisplayHigh);
                ForkSnapFine.TestRun(true);
                toneHz = tones[0];
                feeder.Start();
            });
            foreach (double f in tones)
            {
                double want = f;
                plan.Add(() => { toneHz = want; });
                plan.Add(() => ForkSnapFine.Want(1));
                plan.Add(() => ForkSnapFine.Want(1));
                plan.Add(() =>
                {
                    ForkSnapFine.Want(1);
                    System.Threading.Thread.Sleep(300);
                    double zero, hz, bw;
                    Display.ForkSnapZeroHz(1, out zero);
                    bool ok = ForkSnapFine.Peak(1, zero, zero + want, 2000.0, out hz, out bw);
                    // the columns, as the display takes them
                    int n = spec.Pixels, flag = 0;
                    float[] px = new float[Math.Max(n, 16384)];
                    for (int t = 0; t < 100 && flag == 0; t++)
                    {
                        unsafe { fixed (float* p = px) SpecHPSDRDLL.GetPixels(0, 0, p, ref flag); }
                        if (flag == 0) System.Threading.Thread.Sleep(5);
                    }
                    int top = 0;
                    for (int i = 1; i < n; i++) if (px[i] > px[top]) top = i;
                    double hpp = (double)(Display.RXDisplayHigh - Display.RXDisplayLow) / n, col = Display.RXDisplayLow + (top + 0.5) * hpp;
                    bool inView = want > Display.RXDisplayLow && want < Display.RXDisplayHigh;
                    bool good = ok && Math.Abs(hz - zero - want) < 0.25 * bw + 0.5 && (!inView || (flag == 1 && Math.Abs(col - want) <= 1.5 * hpp));
                    if (!good) fails++;
                    HighDpi.Log(tag + " " + (good ? "PASS" : "FAIL") + " tone " + want.ToString("0.0", ci) + " Hz: bins " + (ok ? (hz - zero).ToString("0.0", ci) : "none") +
                        ", columns " + (flag == 1 ? col.ToString("0", ci) : "none") + " (" + hpp.ToString("0.0", ci) + " Hz each, " + n + ")");
                });
            }
            plan.Add(() =>
            {
                feeding = false;
                ForkSnapFine.TestRun(false);
                HighDpi.Log(tag + " " + (fails == 0 ? "ALL PASS" : fails + " FAILED"));
            });
            forkSnapRun(tag, plan, 400, null);
        }

        // ---- speech through the analyzer
        private sealed class SnapIq
        {
            public double Rate, CentreHz;       // of the sound: 0 Hz of it is CentreHz
            public float[] I, Q;

            public static SnapIq Load(string path, double centreHz)
            {
                SnapIq w = new SnapIq { CentreHz = centreHz };
                using (System.IO.BinaryReader f = new System.IO.BinaryReader(System.IO.File.OpenRead(path)))
                {
                    f.ReadBytes(12);
                    while (f.BaseStream.Position + 8 <= f.BaseStream.Length)
                    {
                        string id = System.Text.Encoding.ASCII.GetString(f.ReadBytes(4));
                        long size = Math.Min(f.ReadUInt32(), f.BaseStream.Length - f.BaseStream.Position);
                        byte[] b = f.ReadBytes((int)size);
                        if (id == "fmt ") w.Rate = BitConverter.ToUInt32(b, 4);
                        if (id != "data") continue;
                        w.I = new float[b.Length / 4];
                        w.Q = new float[b.Length / 4];
                        for (int i = 0; i < w.I.Length; i++)
                        {
                            w.I[i] = BitConverter.ToInt16(b, 4 * i) / 32768f;
                            w.Q[i] = BitConverter.ToInt16(b, 4 * i + 2) / 32768f;
                        }
                        break;
                    }
                }
                return w;
            }

            // voices at offs[] (Hz from the centre) reaching to widths[], pitches about pitch[], over a noise floor
            public static SnapIq Speech(double centreHz, bool usb, double[] offs, double[] widths, double[] pitch, double toneOff)
            {
                const double sec = 16.0;
                SnapIq w = new SnapIq { Rate = 96000.0, CentreHz = centreHz };
                int n = (int)(sec * w.Rate);
                w.I = new float[n];
                w.Q = new float[n];
                Random rnd = new Random(7);
                for (int i = 0; i < n; i++)
                {
                    double r = 2e-5 * Math.Sqrt(-2.0 * Math.Log(1.0 - rnd.NextDouble())), a = 2.0 * Math.PI * rnd.NextDouble(), p = 2.0 * Math.PI * toneOff * i / w.Rate;
                    w.I[i] = (float)(r * Math.Cos(a) + 4e-3 * Math.Cos(p));
                    w.Q[i] = (float)(r * Math.Sin(a) + 4e-3 * Math.Sin(p));
                }
                double dir = usb ? 1.0 : -1.0;
                for (int v = 0; v < offs.Length; v++)
                {
                    int at = 0;
                    while (at < n)
                    {
                        // a syllable: the pitch glides, two formants; now and then a pause
                        int len = (int)((0.14 + 0.16 * rnd.NextDouble()) * w.Rate);
                        double f0 = pitch[v] * (0.72 + 0.6 * rnd.NextDouble()), f1 = f0 * (0.88 + 0.24 * rnd.NextDouble());
                        double form1 = 350.0 + 450.0 * rnd.NextDouble(), form2 = 1000.0 + 1500.0 * rnd.NextDouble();
                        int count = (int)(widths[v] / Math.Min(f0, f1));
                        double[] amp = new double[count + 1], start = new double[count + 1];
                        for (int h = 1; h <= count; h++)
                        {
                            double f = 0.5 * (f0 + f1) * h;
                            amp[h] = f < 80.0 || f > widths[v] ? 0.0 : 3e-3 * (0.12 + Math.Exp(-Math.Pow((f - form1) / 160.0, 2)) + 0.6 * Math.Exp(-Math.Pow((f - form2) / 260.0, 2)));
                            start[h] = 2.0 * Math.PI * rnd.NextDouble();
                        }
                        double ph = 0.0;
                        for (int i = 0; i < len && at + i < n; i++)
                        {
                            double u = (double)i / len, env = Math.Sin(Math.PI * u), carrier = 2.0 * Math.PI * offs[v] * (at + i) / w.Rate;
                            ph += 2.0 * Math.PI * (f0 + (f1 - f0) * u) / w.Rate;
                            double si = 0.0, sq = 0.0;
                            for (int h = 1; h <= count; h++)
                            {
                                if (amp[h] <= 0.0) continue;
                                double p = carrier + dir * (h * ph + start[h]);
                                si += amp[h] * Math.Cos(p);
                                sq += amp[h] * Math.Sin(p);
                            }
                            w.I[at + i] += (float)(env * si);
                            w.Q[at + i] += (float)(env * sq);
                        }
                        at += len + (int)((rnd.NextDouble() < 0.2 ? 0.35 : 0.04) * w.Rate);
                    }
                }
                return w;
            }
        }

        private void forkSnapVoiceTest(string[] parts)
        {
            const string tag = "snapvoice";
            CultureInfo ci = CultureInfo.InvariantCulture;
            if (PowerOn) { HighDpi.Log(tag + " FAIL the radio is on"); return; }
            bool show = Array.IndexOf(parts, "show") > 0;
            string file = Environment.GetEnvironmentVariable("THETIS_SNAP_IQ");
            int fails = 0;
            Action<bool, string> report = (ok, what) =>
            {
                if (!ok) fails++;
                HighDpi.Log(tag + " " + (ok ? "PASS" : "FAIL") + " " + what);
            };
            SpecHPSDR spec = specRX.GetSpecRX(0);
            bool bins = Array.IndexOf(parts, "columns") < 0;
            int rate = spec.SampleRate;

            // the feeder: the sound at the analyzer's rate, its 0 Hz moved to where the panadapter has CentreHz
            object sync = new object();
            SnapIq iq = null;
            double shiftHz = 0.0, noiseOf = 1.0;
            bool feeding = true;
            System.Threading.Thread feeder = new System.Threading.Thread(() =>
            {
                const int taps = 32, phases = 512;
                // the analyzer reads its own block size, which goes with the mode: room for the largest
                double[] pi = new double[32768], pq = new double[32768], kern = new double[taps * (phases + 1)], hiss = new double[65536];
                double kernOf = 0.0, turn = 0.0;
                Random rnd = new Random(5);
                for (int i = 0; i < hiss.Length; i++) hiss[i] = 2e-6 * Math.Sqrt(-2.0 * Math.Log(1.0 - rnd.NextDouble())) * Math.Cos(2.0 * Math.PI * rnd.NextDouble());
                long sent = 0;
                System.Diagnostics.Stopwatch sw = System.Diagnostics.Stopwatch.StartNew();
                while (feeding && !IsDisposed)
                {
                    SnapIq w;
                    double shift, noise;
                    lock (sync) { w = iq; shift = shiftHz; noise = noiseOf; }
                    if (w == null) { sent = (long)(sw.Elapsed.TotalSeconds * rate); System.Threading.Thread.Sleep(5); continue; }
                    if (kernOf != w.Rate)
                    {
                        kernOf = w.Rate;
                        double cut = 0.96 * Math.Min(1.0, rate / w.Rate);
                        for (int p = 0; p <= phases; p++)
                            for (int k = 0; k < taps; k++)
                            {
                                double x = k - taps / 2 + 1 - (double)p / phases, a = Math.PI * x * cut;
                                kern[p * taps + k] = cut * (Math.Abs(a) < 1e-9 ? 1.0 : Math.Sin(a) / a) * (Math.Abs(x) < taps / 2 ? 0.5 + 0.5 * Math.Cos(2.0 * Math.PI * x / taps) : 0.0);
                            }
                    }
                    while (feeding && sent < sw.Elapsed.TotalSeconds * rate)
                    {
                        int len = w.I.Length;
                        double step = w.Rate / rate, at0 = sent * step % len;
                        int block = Math.Max(1, Math.Min(pi.Length, spec.BlockSize)), h0 = rnd.Next(hiss.Length), h1 = rnd.Next(hiss.Length);
                        for (int i = 0; i < block; i++)
                        {
                            double at = at0 + i * step;
                            int a = (int)at, p = (int)((at - a) * phases + 0.5) * taps;
                            double si = 0.0, sq = 0.0;
                            for (int k = 0; k < taps; k++)
                            {
                                int j = a + k - taps / 2 + 1;
                                if (j < 0) j += len;
                                while (j >= len) j -= len;
                                si += kern[p + k] * w.I[j];
                                sq += kern[p + k] * w.Q[j];
                            }
                            double c = Math.Cos(turn), s = Math.Sin(turn);
                            // a little noise where the sound has none (outside its band)
                            pi[i] = si * c - sq * s + noise * hiss[(h0 + i) & 65535];
                            pq[i] = si * s + sq * c + noise * hiss[(h1 + i) & 65535];
                            turn = (turn + 2.0 * Math.PI * shift / rate) % (2.0 * Math.PI);
                        }
                        unsafe { fixed (double* x = pi) fixed (double* y = pq) forkFeedAnalyzer(0, 0, 0, x, y); }
                        sent += block;
                    }
                    System.Threading.Thread.Sleep(2);
                }
            });
            feeder.IsBackground = true;

            // the columns, as the display takes them from the analyzer
            float[] px = new float[16384];
            Display.ForkSnapTestSpectrum columns = (rx, dbm, n, startHz, hzPerCol, tSec) =>
            {
                int flag = 0;
                if (rx == 1) unsafe { fixed (float* p = px) SpecHPSDRDLL.GetPixels(0, 0, p, ref flag); }
                int have = Math.Max(1, spec.Pixels);
                for (int i = 0; i < n; i++) dbm[i] = rx == 1 ? px[Math.Min(px.Length - 1, (int)((long)i * have / n))] : -140f;
            };

            Func<double, int> xOf = (hz) =>
            {
                int x;
                Display.ForkSnapXOfHz(1, hz, pnlDisplay.Width, out x);
                return x;
            };
            Func<double> vfoHz = () => Math.Round(VFOAFreq * 1e6);
            Action<int> click = (x) =>
            {
                int y = pnlDisplay.Height / 4;
                pnlDisplay_MouseMove(pnlDisplay, new MouseEventArgs(MouseButtons.None, 0, x, y, 0));
                pnlDisplay_MouseDown(pnlDisplay, new MouseEventArgs(MouseButtons.Left, 1, x, y, 0));
                pnlDisplay_MouseUp(pnlDisplay, new MouseEventArgs(MouseButtons.Left, 1, x, y, 0));
            };
            bool wasOn = ForkSnap.On, wasMarks = ForkSnap.Marks;
            List<Action> plan = new List<Action>();
            Action wait = () => { };
            double hoverHz = 0.0;

            // after the mode: the band memory brings back the step last used in it
            Action step100 = () => { for (int i = 0; i < tune_step_list.Count; i++) if (tune_step_list[i].StepHz == 100) TuneStepIndex = i; };

            Action<SnapIq, bool> tune = (w, usb) =>
            {
                ForkSnap.TestShift = false;
                ForkSnap.TestAlt = false;
                ForkSnap.On = ForkSnap.Marks = true;
                ForkSnap.RaiseChanged();
                if (rx2_enabled) RX2Enabled = false;
                if (_click_tune_display) ClickTuneDisplay = false;
                RX1DSPMode = usb ? DSPMode.USB : DSPMode.LSB;
                VFOAFreq = Math.Round(w.CentreHz * 1e-6, 6);
                ClickTuneDisplay = true;
                ForkSnapFine.TestRun(bins);
                Display.ForkSnapTest = columns;
            };
            Action<SnapIq> feed = (w) =>
            {
                double zero, s0, w0;
                Display.ForkSnapZeroHz(1, out zero);
                Display.ForkSnapViewOf(1, out s0, out w0);
                Display.ForkSnapForget();
                lock (sync) { iq = w; shiftHz = w.CentreHz - zero; noiseOf = string.IsNullOrEmpty(file) ? 200.0 : 1.0; }
                if (!feeder.IsAlive) feeder.Start();
                HighDpi.Log(tag + " " + RX1DSPMode + ", rate " + rate + ", FFT " + spec.FFTSize + " (" + ((double)rate / spec.FFTSize).ToString("0.00", ci) + " Hz a bin), blocks of " + spec.BlockSize + (bins ? "" : ", from the columns") + ", view " +
                    s0.ToString("0", ci) + " + " + w0.ToString("0", ci) + " Hz, " + (w0 / Math.Max(1, pnlDisplay.Width)).ToString("0.0", ci) + " Hz a column, step " + CurrentTuneStepHz);
            };
            Func<string> marks = () =>
            {
                List<string> l = new List<string>();
                foreach (ForkSnapEngine.Mark m in Display.ForkSnapMarksDrawn(1)) l.Add(ForkSnap.MarkKHz(m.TuneHz));
                return string.Join(" ", l.ToArray());
            };

            if (!string.IsNullOrEmpty(file))
            {
                string[] f = file.Split('|');
                double centre = double.Parse(f[1], ci) * 1000.0;
                bool usb = f[2] == "U";
                List<double> known = new List<double>();
                foreach (string s in f[3].Split(',')) known.Add(Math.Round(double.Parse(s, ci) * 1000.0));
                SnapIq w = SnapIq.Load(f[0], centre);
                int[,] n = new int[known.Count, 6];     // each: looked, found, right, Shift, sure, within 30 Hz
                string[] last = new string[known.Count];
                plan.Add(() => tune(w, usb));
                plan.Add(() => { step100(); feed(w); });
                hoverHz = known[0] + (usb ? 1300 : -1300);
                for (int i = 0; i < 8; i++) plan.Add(wait);
                double cpu0 = 0.0, busy0 = 0.0, t0 = 0.0;
                plan.Add(() =>
                {
                    cpu0 = System.Diagnostics.Process.GetCurrentProcess().TotalProcessorTime.TotalSeconds;
                    busy0 = ForkSnapFine.BusySec;
                    t0 = Display.ForkSnapNowSec;
                });
                for (int r = 0; !show && r < 90; r++)
                    plan.Add(() =>
                    {
                        double s0, w0;
                        Display.ForkSnapViewOf(1, out s0, out w0);
                        for (int i = 0; i < known.Count; i++)
                        {
                            double c = known[i], at = c + (usb ? 1300 : -1300), t, near = Math.Round(c / 500.0) * 500.0;
                            float above;
                            if (Math.Min(at, c) < s0 + 1000 || Math.Max(at, c) > s0 + w0 - 1000) continue;
                            n[i, 0]++;
                            if (!Display.ForkSnapAtX(1, xOf(at), pnlDisplay.Width, false, out t, out above)) continue;
                            n[i, 1]++;
                            if (Math.Abs(t - near) < 1.0 || Math.Abs(c - near) > 200.0 && Math.Abs(t - c) < 320.0) n[i, 2]++;
                            else last[i] += " " + ForkSnap.Dotted(t);
                            Display.ForkSnapAtX(1, xOf(at), pnlDisplay.Width, true, out t, out above);
                            n[i, 3]++;
                            if (Math.Abs(t - c) < 320.0) n[i, 4]++;
                            if (Math.Abs(t - c) <= 30.0) n[i, 5]++;
                        }
                    });
                plan.Add(() =>
                {
                    if (show) return;
                    double sec = Display.ForkSnapNowSec - t0;
                    int found = 0, right = 0, shift = 0, near = 0, looked = 0;
                    for (int i = 0; i < known.Count; i++)
                    {
                        HighDpi.Log(tag + " " + ForkSnap.Dotted(known[i]) + ": looked " + n[i, 0] + ", found " + n[i, 1] + ", right " + n[i, 2] + "; Shift within 320 Hz " + n[i, 4] + ", 30 Hz " + n[i, 5] +
                            (last[i] == null ? "" : " | wrong:" + last[i]));
                        looked += n[i, 0]; found += n[i, 1]; right += n[i, 2]; shift += n[i, 3]; near += n[i, 5];
                    }
                    HighDpi.Log(tag + " marks now: " + marks());
                    HighDpi.Log(tag + " the pitch of all " + known.Count + " stations at once: " + (100.0 * (ForkSnapFine.BusySec - busy0) / sec).ToString("0.0", ci) + " % of one core; Thetis with this test " +
                        (100.0 * (System.Diagnostics.Process.GetCurrentProcess().TotalProcessorTime.TotalSeconds - cpu0) / sec).ToString("0", ci) + " %");
                    report(right >= 0.9 * found && found > 0.5 * looked, "found " + found + " of " + looked + ", right " + right + "; Shift within 30 Hz " + near + " of " + shift);
                });
            }
            else
            {
                foreach (bool side in new bool[] { true, false })
                {
                    bool usb = side;
                    double centre = usb ? 14200000 : 7100000, dir = usb ? 1.0 : -1.0;
                    // off the step by 70 Hz; a wide one on a half kHz; one 7 Hz off a whole one; a carrier alone
                    double[] offs = { -22070, 9500, 27007 }, widths = { 2700, 3200, 2500 }, pitch = { 190, 140, 115 };
                    double[] plain = { -22000, 9500, 27000 }, exact = { -22070, 9500, 27000 };
                    if (!usb)
                        for (int i = 0; i < 3; i++)
                        {
                            offs[i] = -offs[i];
                            plain[i] = -plain[i];
                            exact[i] = -exact[i];
                        }
                    double spur = usb ? -6000 : 6000;
                    SnapIq w = null;
                    plan.Add(() =>
                    {
                        w = SnapIq.Speech(centre, usb, offs, widths, pitch, spur);
                        lock (sync) iq = new SnapIq { Rate = 96000.0, CentreHz = centre, I = new float[9600], Q = new float[9600] };     // the last band's voices go
                        tune(w, usb);
                    });
                    for (int i = 0; i < 6; i++) plan.Add(wait);
                    plan.Add(() => { step100(); feed(w); });
                    for (int i = 0; i < 12; i++) plan.Add(wait);
                    if (show && usb) { hoverHz = centre + offs[0] + 1200; break; }
                    plan.Add(() =>
                    {
                        ForkSnapEngine.Mark[] got = Display.ForkSnapMarksDrawn(1);
                        bool ok = got.Length == 3;
                        foreach (double p in plain) ok = ok && Array.Exists(got, (m) => Math.Abs(m.TuneHz - centre - p) < 1.0);
                        report(ok, RX1DSPMode + " one mark a voice, none on the carrier alone: " + marks());
                    });
                    for (int k = 0; k < 3; k++)
                    {
                        int v = k;
                        double at = centre + offs[v] + dir * 1200;
                        // the mouse on the voice for some seconds, then the clicks
                        for (int i = 0; i < 12; i++)
                            plan.Add(() =>
                            {
                                ForkSnap.TestShift = true;
                                pnlDisplay_MouseMove(pnlDisplay, new MouseEventArgs(MouseButtons.None, 0, xOf(at), pnlDisplay.Height / 4, 0));
                                double t;
                                float above;
                                Display.ForkSnapAtX(1, xOf(at), pnlDisplay.Width, true, out t, out above);
                            });
                        plan.Add(() =>
                        {
                            string text = Display.ForkSnapTagText(1);
                            click(xOf(at));
                            double got = vfoHz();
                            report(Math.Abs(got - centre - exact[v]) <= 30.0, RX1DSPMode + " Shift + click on the voice at " + ForkSnap.Dotted(centre + offs[v]) + " (pitch about " + pitch[v] + " Hz, " + widths[v] + " Hz wide): " +
                                ForkSnap.Dotted(got) + ", the tag before it \"" + text + "\"");
                            VFOAFreq = Math.Round(centre * 1e-6, 6);
                            ForkSnap.TestShift = false;
                        });
                        plan.Add(() =>
                        {
                            click(xOf(at));
                            double got = vfoHz();
                            report(Math.Abs(got - centre - plain[v]) < 1.0, RX1DSPMode + " click on it: " + ForkSnap.Dotted(got) + " want " + ForkSnap.Dotted(centre + plain[v]));
                            VFOAFreq = Math.Round(centre * 1e-6, 6);
                        });
                    }
                }
            }
            plan.Add(() =>
            {
                if (show) return;
                feeding = false;
                ForkSnapFine.TestRun(false);
                Display.ForkSnapTest = null;
                ForkSnap.TestShift = ForkSnap.TestAlt = null;
                ForkSnap.On = wasOn;
                ForkSnap.Marks = wasMarks;
                ForkSnap.RaiseChanged();
                HighDpi.Log(tag + " " + (fails == 0 ? "ALL PASS" : fails + " FAILED"));
            });
            if (show) plan.Add(() => ForkSnap.TestShift = Array.IndexOf(parts, "shift") > 0);
            forkSnapRun(tag, plan, 400, () =>
            {
                if (show) pnlDisplay_MouseMove(pnlDisplay, new MouseEventArgs(MouseButtons.None, 0, xOf(hoverHz), pnlDisplay.Height / 4, 0));
                return show;
            });
        }
    }
}
