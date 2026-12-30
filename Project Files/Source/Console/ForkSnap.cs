/*  ForkSnap.cs - Jull1ano fork of Thetis

SNAP, as AltSDR / ArtSDR have it (SpectrumView::signalSnapHz, dsp/StationFinder): a click on the panadapter or the
waterfall goes to the signal near the mouse instead of the exact pixel, and the signals found are marked.

- USB / LSB: the station the point lies in (a voice's whole block), tuned to its carrier beside the voice: on the
  tune step from 500 Hz to 1 kHz, else on 500 Hz. A carrier or a spur alone is no station: a click there is a plain click.
  The stations are found on the FFT's own bins, as in ArtSDR, not on the display's columns (ForkSnapFine).
- AM / SAM / DSB / FM / SPEC: the strongest signal within 8 px of the mouse, 10 dB or more over the noise floor shown;
  its extent is what stands 6 dB over the floor; the VFO goes to the extent's middle (a narrow one: its peak), on the
  tune step (steps over 25 kHz: on 10 Hz).
- CW and DIGL / DIGU: the peak, on the tune step up to 100 Hz, else on 10 Hz (DIG: the VFO off the tone by the click
  tune offset, as a stock click).
- Shift + click: the signal's own centre (AM / SAM: the carrier), off the step, to 10 Hz (1 Hz with FFT bins under
  10 Hz); USB / LSB: the carrier as the voice's pitch tells it, to 10 Hz (ForkSnapVoice.cs; until it is sure: on the
  grid). It works with SNAP off too, and inside the passband and on a filter edge (a drag from there is the stock one).
  While Shift is held the line and the marks show that place. Alt + click: the exact spot, no snap.
- A green triangle over each signal found (the strongest 40) with the frequency a click on it tunes (kHz); with the
  mouse near a signal a 2 px green line on it and, by choice, the frequency as a tag or a "CLICK <freq> <mode> +dB" box.

The SNAP and MARKS buttons beside and under CTUN (ForkLook.cs) switch the two, each on its own; the other options:
Setup > Appearance > Snap. Saved in fork_snap.txt in the settings folder.

This program is free software; you can redistribute it and/or modify it under the terms of the GNU
General Public License as published by the Free Software Foundation; either version 2 of the License,
or (at your option) any later version.
*/

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;

namespace Thetis
{
    // ------------------------------------------------------------------------------------------------ options
    public static class ForkSnap
    {
        public static volatile bool On = true;          // a click goes to the signal near the mouse
        public static volatile bool Marks = true;       // a triangle over each signal found
        public static volatile bool MarkFreqs = true;   // its frequency (kHz) over the triangle
        public static volatile int Target = 2;          // by the line on a snapped signal: 0 nothing, 1 the CLICK box, 2 the frequency tag
        public static volatile bool Inverted = false;   // the frequency on a plate in the SNAP colour

        public static readonly Color DefaultColour = Color.FromArgb(235, 70, 225, 110);    // ArtSDR's SNAP colour
        public static readonly Color TagText = Color.FromArgb(255, 8, 27, 13);             // the frequency on a plate
        private static volatile int _colour = DefaultColour.ToArgb();
        public static Color Colour
        {
            get { return Color.FromArgb(_colour); }
            set { _colour = value.ToArgb(); }
        }

        // The keys. Common.ShiftKeyDown (GetKeyState) is what the window's own thread has read from its messages: the
        // display thread, which draws the line and the marks, reads none and does not see the key. These ask for the key
        // itself; what is drawn follows it only while Thetis is the program in front (Shift typed elsewhere is not for it).
        // tests: as if held or not (null: the real keyboard)
        public static bool? TestShift, TestAlt;
        public static bool ShiftDown { get { return TestShift ?? keyDown(0x10); } }
        public static bool AltDown { get { return TestAlt ?? keyDown(0x12); } }
        // no mouse button held. In a test the real ones are somebody's at work elsewhere: counted, not heeded
        public static int TestButtons;
        public static bool ButtonsUp
        {
            get
            {
                bool up = Control.MouseButtons == MouseButtons.None;
                if (TestShift == null) return up;
                if (!up) TestButtons++;
                return true;
            }
        }
        public static bool ShiftShown { get { return TestShift ?? (keyDown(0x10) && inFront()); } }
        public static bool AltShown { get { return TestAlt ?? (keyDown(0x12) && inFront()); } }

        [System.Runtime.InteropServices.DllImport("user32.dll")]
        private static extern short GetAsyncKeyState(int vKey);
        [System.Runtime.InteropServices.DllImport("user32.dll")]
        private static extern IntPtr GetForegroundWindow();
        [System.Runtime.InteropServices.DllImport("user32.dll")]
        private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint processId);
        private static readonly uint _ownProcess = (uint)System.Diagnostics.Process.GetCurrentProcess().Id;
        private static bool keyDown(int vKey) { return (GetAsyncKeyState(vKey) & 0x8000) != 0; }
        private static bool inFront()
        {
            uint pid;
            GetWindowThreadProcessId(GetForegroundWindow(), out pid);
            return pid == _ownProcess;
        }

        // switched by a button or in Setup: the other one follows
        public static event Action Changed;
        public static void RaiseChanged() { Action h = Changed; if (h != null) h(); }

        private static string _file;

        public static void Load(string dataPath)
        {
            _file = System.IO.Path.Combine(dataPath ?? "", "fork_snap.txt");
            try
            {
                if (!System.IO.File.Exists(_file)) return;
                foreach (string line in System.IO.File.ReadAllLines(_file))
                {
                    string[] p = line.Split('\t');
                    if (p.Length != 2) continue;
                    int v;
                    if (p[0] == "on") On = p[1] == "1";
                    else if (p[0] == "marks") Marks = p[1] == "1";
                    else if (p[0] == "mark_freqs") MarkFreqs = p[1] == "1";
                    else if (p[0] == "target" && int.TryParse(p[1], out v) && v >= 0 && v <= 2) Target = v;
                    else if (p[0] == "inverted") Inverted = p[1] == "1";
                    else if (p[0] == "colour" && int.TryParse(p[1], out v)) _colour = v;
                }
            }
            catch { }
        }

        public static void Save()
        {
            if (string.IsNullOrEmpty(_file)) return;
            try
            {
                System.IO.File.WriteAllText(_file,
                    "on\t" + (On ? "1" : "0") + "\r\n" +
                    "marks\t" + (Marks ? "1" : "0") + "\r\n" +
                    "mark_freqs\t" + (MarkFreqs ? "1" : "0") + "\r\n" +
                    "target\t" + Target.ToString(CultureInfo.InvariantCulture) + "\r\n" +
                    "inverted\t" + (Inverted ? "1" : "0") + "\r\n" +
                    "colour\t" + _colour.ToString(CultureInfo.InvariantCulture) + "\r\n");
            }
            catch { }
        }

        // 144312500 -> "144312.5", 7100000 -> "7100" (kHz, one decimal only when it is not whole)
        public static string MarkKHz(double hz)
        {
            long tenths = (long)Math.Round(hz / 100.0, MidpointRounding.AwayFromZero);
            return tenths % 10 == 0 ? (tenths / 10).ToString(CultureInfo.InvariantCulture)
                                    : (tenths / 10.0).ToString("0.0", CultureInfo.InvariantCulture);
        }

        // The tag's frequency: 3728000 -> "3.728", 3728500 -> "3.728.500" (the Hz only when they are not 000)
        public static string Dotted(double hz)
        {
            string digits = Math.Abs((long)Math.Round(hz, MidpointRounding.AwayFromZero)).ToString(CultureInfo.InvariantCulture);
            System.Text.StringBuilder sb = new System.Text.StringBuilder(digits.Length + 4);
            for (int i = 0; i < digits.Length; i++)
            {
                if (i > 0 && (digits.Length - i) % 3 == 0) sb.Append('.');
                sb.Append(digits[i]);
            }
            string s = sb.ToString();
            return s.EndsWith(".000", StringComparison.Ordinal) ? s.Substring(0, s.Length - 4) : s;
        }
    }

    // what the receiver's mode means for a snap
    public struct ForkSnapMode
    {
        public bool None;           // no snap in this mode (DRM)
        public bool Cw;             // CWL / CWU
        public bool Dig;            // DIGL / DIGU: as CW, the VFO off the tone by VfoOffsetHz
        public bool Usb, Lsb;       // a voice's station, its carrier
        public bool Carrier;        // AM / SAM: Shift goes to the carrier
        public double StepHz;       // the tune step
        public double PassWidthHz;  // the filter's width
        public double VfoOffsetHz;  // VFO = signal + this
        public string Name;         // for the CLICK box
        public int Rx;              // whose FFT bins a Shift snap may ask (0: none)
        public double ZeroHz;       // the frequency of the FFT's middle bin
        public bool Ssb { get { return Usb || Lsb; } }
    }

    // ------------------------------------------------------------------------------------------------ the FFT's own bins
    // With Shift held a carrier is found on the analyzer's FFT bins (tens of Hz), not on the display's columns (about
    // 100 Hz each at a usual zoom, a kHz and more at the full span), as in ArtSDR. The bins are fetched only while they
    // are wanted, on a thread of their own (each fetch waits for the next FFT), and averaged over about 0.2 s, so that
    // noise does not move the peak from one FFT to the next.
    // In USB / LSB the same thread takes an FFT four times a second (more often a short one) for the station finder, and
    // keeps the last seconds of the band for the voices' pitch. The columns the finder was given before are the mean of
    // some 50 Hz to a few hundred each: on recordings of 40 m and 20 m it found half as many stations on them.
    public static class ForkSnapFine
    {
        // tests: the bins of a made-up band (power, lowest frequency first, zeroHz at the middle one)
        public delegate bool Source(int rx, double zeroHz, out double[] power, out double binHz);
        public static volatile Source Test;

        private const int MaxFft = 262144;      // what the analyzers are made for (ChannelMaster's cmaster.c)
        private const double FreshSec = 0.5, AverageSec = 0.2, WantSec = 0.5;

        private sealed class Bins
        {
            public readonly object Sync = new object();
            public double[] Power = new double[0], Next = new double[0];
            public int N;                       // 0: none yet
            public double BinHz, ZeroHz, T;     // the middle bin is on ZeroHz; T: when
            // the analyzer writes here. Never freed, and always the largest size: after a timeout it may still write once
            public IntPtr Raw = IntPtr.Zero;
            public double WantUntil = -1.0;
            // USB / LSB
            public double VoicesUntil = -1.0, LoHz, HiHz;   // wanted till then, for this part of the band
            public double NextT = -1.0;
            public double SeenZeroHz = double.NaN, SeenT;   // the receiver is on it since then
            public float[] Levels = new float[0];
            public readonly ForkSnapVoices Voices = new ForkSnapVoices();
        }
        private static readonly Bins[] _bins = { new Bins(), new Bins() };
        private static readonly System.Threading.AutoResetEvent _wake = new System.Threading.AutoResetEvent(false);
        private static readonly object _startSync = new object();
        private static System.Threading.Thread _thread;
        private static bool _logged;

        // the bins of receiver rx are of use for the next half second
        public static void Want(int rx)
        {
            Bins b = _bins[rx == 2 ? 1 : 0];
            lock (b.Sync) b.WantUntil = Display.ForkSnapNowSec + WantSec;
            start();
        }

        // USB / LSB: receiver rx shows loHz .. hiHz; its stations are of use for the next half second
        public static void WantVoices(int rx, double loHz, double hiHz)
        {
            Bins b = _bins[rx == 2 ? 1 : 0];
            lock (b.Sync)
            {
                b.VoicesUntil = Display.ForkSnapNowSec + WantSec;
                b.LoHz = loHz;
                b.HiHz = hiHz;
            }
            start();
        }

        // the mouse is on the station the finder has at carrierHz, its voice beginning at edgeHz: its pitch is of use
        public static void AskVoice(int rx, double carrierHz, double edgeHz, bool usb)
        {
            if (rx == 1 || rx == 2) _bins[rx - 1].Voices.Ask(carrierHz, edgeHz, usb, Display.ForkSnapNowSec);
        }

        // the carrier of that station as its pitch tells it; false: not sure
        public static bool VoiceCarrier(int rx, double carrierHz, bool usb, out double hz)
        {
            hz = carrierHz;
            return (rx == 1 || rx == 2) && _bins[rx - 1].Voices.Carrier(carrierHz, usb, Display.ForkSnapNowSec, out hz);
        }

        private static void start()
        {
            lock (_startSync)
            {
                if (_thread == null)
                {
                    _thread = new System.Threading.Thread(run);
                    _thread.Name = "ForkSnapFine";
                    _thread.IsBackground = true;
                    _thread.Start();
                }
            }
            _wake.Set();
        }

        // a click: wait up to ms for the first bins, if none are here yet and some can come; USB / LSB: for the pitch of the
        // station at carrierHz, if it was not looked at yet
        public static void WaitVoice(int rx, double carrierHz, bool usb, int ms)
        {
            Bins b = _bins[rx == 2 ? 1 : 0];
            if (Test != null || (!Display.console.PowerOn && !_testRun)) return;
            double end = Display.ForkSnapNowSec + ms * 0.001;
            while (Display.ForkSnapNowSec < end && !b.Voices.Looked(carrierHz, usb, Display.ForkSnapNowSec)) System.Threading.Thread.Sleep(5);
        }
        public static void WaitFresh(int rx, int ms)
        {
            Want(rx);
            Bins b = _bins[rx == 2 ? 1 : 0];
            if (Test == null && !Display.console.PowerOn) return;
            double end = Display.ForkSnapNowSec + ms * 0.001;
            while (Display.ForkSnapNowSec < end)
            {
                double zero;
                if (!Display.ForkSnapZeroHz(rx, out zero)) return;
                lock (b.Sync) if (usable(b, zero)) return;
                System.Threading.Thread.Sleep(5);
            }
        }

        private static bool usable(Bins b, double zeroHz)
        {
            return b.N > 0 && Display.ForkSnapNowSec - b.T <= FreshSec && Math.Abs(b.ZeroHz - zeroHz) <= 0.5;
        }

        private static void run()
        {
            while (true)
            {
                bool any = false;
                for (int rx = 1; rx <= 2; rx++)
                {
                    Bins b = _bins[rx - 1];
                    bool bins, voices;
                    double now = Display.ForkSnapNowSec;
                    lock (b.Sync)
                    {
                        bins = now <= b.WantUntil;
                        voices = now <= b.VoicesUntil && Test == null;  // (a test's made-up bins have no sound in them)
                    }
                    if (!bins && !voices) continue;
                    any = true;
                    bool due = voices && (now >= b.NextT || b.NextT > now + 1.0);
                    try
                    {
                        if (bins || due) fetch(rx, b, bins, due);
                        if (voices)
                        {
                            long t0 = System.Diagnostics.Stopwatch.GetTimestamp();
                            b.Voices.Work(Display.ForkSnapNowSec);
                            BusySec += (System.Diagnostics.Stopwatch.GetTimestamp() - t0) / (double)System.Diagnostics.Stopwatch.Frequency;
                        }
                    }
                    catch (Exception ex)
                    {
                        if (!_logged) { _logged = true; HighDpi.Log("snap bins: " + ex.Message); }
                    }
                }
                if (any) System.Threading.Thread.Sleep(15);
                else _wake.WaitOne();
            }
        }

        private static unsafe void fetch(int rx, Bins b, bool bins, bool voices)
        {
            Console c = Display.console;
            double zero, zero1, binHz;
            if (c == null || !Display.ForkSnapZeroHz(rx, out zero)) return;
            double[] p;
            int n;
            Source test = Test;
            if (test != null)
            {
                if (!test(rx, zero, out p, out binHz) || p == null || p.Length < 16 || binHz <= 0.0) return;
                n = p.Length;
            }
            else
            {
                if (!c.PowerOn && !_testRun) return;    // no FFTs then
                SpecHPSDR spec = c.specRX.GetSpecRX(rx - 1);
                n = spec.FFTSize;
                if (n < 16 || n > MaxFft || spec.Stitches != 1 || spec.SampleRate <= 0) return;
                binHz = (double)spec.SampleRate / n;
                if (b.Raw == IntPtr.Zero) b.Raw = System.Runtime.InteropServices.Marshal.AllocHGlobal(MaxFft * 2 * sizeof(double));
                double* raw = (double*)b.Raw;
                int got = 0;
                if (!c._spectrum_mutex.WaitOne(100)) return;    // as 0 BEAT: one asks the analyzer at a time
                try { SpecHPSDRDLL.SnapSpectrumTimeout(rx - 1, 0, 0, raw, 250, ref got); }
                finally { c._spectrum_mutex.ReleaseMutex(); }
                if (got == 0) return;
                if (voices) takeVoices(rx, b, raw, n, binHz, zero);
                if (!bins) return;
                if (b.Next.Length != n) b.Next = new double[n];
                p = b.Next;
                for (int i = 0; i < n; i++) p[i] = raw[2 * i] * raw[2 * i] + raw[2 * i + 1] * raw[2 * i + 1];
            }
            // the receiver moved meanwhile: not known which frequency these bins are of
            if (!Display.ForkSnapZeroHz(rx, out zero1) || Math.Abs(zero1 - zero) > 0.5) return;
            double now = Display.ForkSnapNowSec;
            lock (b.Sync)
            {
                if (b.N == n && b.Power.Length == n && b.BinHz == binHz && usable(b, zero))
                {
                    double k = 1.0 - Math.Exp(-(now - b.T) / AverageSec);
                    double[] avg = b.Power;
                    for (int i = 0; i < n; i++) avg[i] += k * (p[i] - avg[i]);
                }
                else
                {
                    if (b.Power.Length != n) b.Power = new double[n];
                    Array.Copy(p, b.Power, n);
                }
                b.N = n;
                b.BinHz = binHz;
                b.ZeroHz = zero;
                b.T = now;
            }
        }

        // USB / LSB: one FFT (n bins of re, im; the middle one on zeroHz) for the station finder and for the voices' pitch
        private static unsafe void takeVoices(int rx, Bins b, double* raw, int n, double binHz, double zeroHz)
        {
            double now = Display.ForkSnapNowSec, length = 1.0 / binHz, zero1;
            b.NextT = now + Math.Max(0.1, Math.Min(0.25, 0.36 * length));   // the FFTs' middle parts, one after the other
            if (!Display.ForkSnapZeroHz(rx, out zero1) || Math.Abs(zero1 - zeroHz) > 0.5) return;
            if (!(Math.Abs(b.SeenZeroHz - zeroHz) <= 0.5))
            {
                b.SeenZeroHz = zeroHz;
                b.SeenT = now;
            }
            if (now - b.SeenT < 0.6 * length) return;   // the receiver moved while this FFT's sound came in
            double lo, hi;
            lock (b.Sync)
            {
                lo = b.LoHz;
                hi = b.HiHz;
            }
            int mid = n / 2;
            // the pieces for the pitch: the view and a voice's width each side
            int i0 = Math.Max(0, (int)Math.Floor((lo - 5000.0 - zeroHz) / binHz) + mid), i1 = Math.Min(n - 1, (int)Math.Ceiling((hi + 5000.0 - zeroHz) / binHz) + mid);
            if (binHz <= ForkVoicePitch.MostBinHz && i1 - i0 >= 16)
            {
                float[] re, im;
                b.Voices.Room(i1 - i0 + 1, out re, out im);
                for (int i = i0; i <= i1; i++)
                {
                    re[i - i0] = (float)(raw[2 * i] * 1e6);     // any scale will do; this keeps the noise's squares off a float's end
                    im[i - i0] = (float)(raw[2 * i + 1] * 1e6);
                }
                b.Voices.Keep(i1 - i0 + 1, zeroHz + (i0 - mid) * binHz, binHz, now);
            }
            // the finder: the mean power of as many bins as fit into 50 Hz; more of the band than is shown, for its noise floor
            int g = 1;
            while (2 * g * binHz <= 50.0) g *= 2;
            double edge = 0.48 * n * binHz;     // the band's last few percent lie on the receiver's own filter
            double from = Math.Max(lo - 15000.0, zeroHz - edge), to = Math.Min(hi + 15000.0, zeroHz + edge);
            int g0 = Math.Max(0, (int)Math.Floor(((from - zeroHz) / binHz + mid) / g)), g1 = Math.Min(n / g - 1, (int)Math.Ceiling(((to - zeroHz) / binHz + mid) / g));
            int c = g1 - g0 + 1;
            if (c < 40) return;
            if (b.Levels.Length < c) b.Levels = new float[c];
            for (int k = 0; k < c; k++)
            {
                double p = 0.0;
                for (int i = (g0 + k) * g; i < (g0 + k + 1) * g; i++) p += raw[2 * i] * raw[2 * i] + raw[2 * i + 1] * raw[2 * i + 1];
                b.Levels[k] = (float)db(p / g);
            }
            Display.ForkSnapFeed(rx, b.Levels, c, zeroHz + (g0 * g - mid + 0.5 * (g - 1)) * binHz, g * binHz, 2.0 * binHz, from, to, now);
        }

        // tests: fetch with the radio off too (the test feeds the analyzer itself)
        public static double BusySec;       // spent on the voices' pitch
        private static volatile bool _testRun;
        public static void TestRun(bool on) { _testRun = on; }

        // The strongest bin within reachHz (3 bins at least) of nearHz, between bins a parabola through the three around
        // it. false: no bins of now (the radio off, or the receiver just moved)
        public static bool Peak(int rx, double zeroHz, double nearHz, double reachHz, out double hz, out double binHz)
        {
            hz = nearHz;
            binHz = 0.0;
            if (rx < 1 || rx > 2) return false;
            Bins b = _bins[rx - 1];
            lock (b.Sync)
            {
                if (!usable(b, zeroHz)) return false;
                double bw = b.BinHz, reach = Math.Max(reachHz, 3.0 * bw);
                double[] p = b.Power;
                int mid = b.N / 2;
                int i0 = Math.Max(1, (int)Math.Floor((nearHz - reach - zeroHz) / bw) + mid);
                int i1 = Math.Min(b.N - 2, (int)Math.Ceiling((nearHz + reach - zeroHz) / bw) + mid);
                if (i0 > i1) return false;
                int top = i0;
                for (int i = i0 + 1; i <= i1; i++)
                    if (p[i] > p[top]) top = i;
                double a = db(p[top - 1]), v = db(p[top]), z = db(p[top + 1]), den = a - 2.0 * v + z;
                double d = den < 0.0 ? Math.Max(-0.5, Math.Min(0.5, 0.5 * (a - z) / den)) : 0.0;
                hz = zeroHz + (top - mid + d) * bw;
                binHz = bw;
                return true;
            }
        }

        private static double db(double power) { return 10.0 * Math.Log10(Math.Max(power, 1e-300)); }
    }

    // ------------------------------------------------------------------------------------------------ the finder
    // One receiver's panadapter: the columns as last drawn, each column's level held (falling 8 dB/s, so a voice's whole
    // width counts, not one syllable), the noise floor shown (the 20th percentile of the held levels) and, in USB / LSB,
    // the stations. Fed by the display thread, asked by it (marks, the line under the mouse) and by the mouse handlers.
    // The floor is taken from the held levels, not from the frame's as in ArtSDR: with AVG off the noise's held peaks
    // stand 10 dB and more over the frame's 20th percentile, and every column would be a signal.
    public sealed class ForkSnapEngine
    {
        public const float NoDataAt = -190f;        // a column at or under this (before the offset) has no data
        private const float NONE = -1000f;
        private const float HoldFallDbs = 8f;
        private const float SnapAboveDb = 10f, EdgeAboveDb = 6f;
        private const double StaleSec = 0.6;        // no frame for this long: nothing to snap to
        public const int MaxMarks = 40;
        public static volatile bool FloorOfFrame;   // tests: the floor from the frame's columns, as ArtSDR takes it

        public struct Mark
        {
            public double PosHz;    // where it is drawn
            public double TuneHz;   // what a click on it tunes
            public float AboveDb;   // over the noise floor
        }

        private readonly object _sync = new object();
        private float[] _cols = new float[0], _hold = new float[0], _scratch = new float[0];
        private int _n;
        private double _start, _hpp, _holdStart, _t = -1.0, _noiseT = -1.0;
        private float _noise;
        private bool _noiseValid, _have;
        private readonly ForkStationFinder _stations = new ForkStationFinder();
        private bool _ssb;
        private double _grid = 500.0, _fedT = -1.0;     // the carriers' grid; when the finder was last given the FFT's bins
        private const double FedSec = 1.0;              // without them for this long (the radio off): the columns

        public void Reset()
        {
            lock (_sync)
            {
                if (!_have && !_noiseValid) return;
                _have = false;
                _noiseValid = false;
                _n = 0;
                _t = _noiseT = _fedT = -1.0;
                _stations.Reset();
            }
        }

        // USB / LSB: one spectrum for the station finder from the FFT's bins (ForkStationFinder.Add)
        public void Feed(float[] db, int n, double firstHz, double stepHz, double resolutionHz, double loHz, double hiHz, double tSec)
        {
            lock (_sync)
            {
                if (!_have || !_ssb) return;
                _stations.Add(db, 0, n, firstHz, stepHz, resolutionHz, loHz, hiHz, tSec);
                _fedT = tSec;
            }
        }

        // One frame: data[i] + offset (dBm) is column i's level; column i covers startHz + i * hzPerCol and one column on
        public void Update(float[] data, int n, float offset, double startHz, double hzPerCol, double tSec, ForkSnapMode m)
        {
            lock (_sync)
            {
                if (data == null || n <= 0 || n > data.Length || hzPerCol <= 0.0 || m.None) { Reset(); return; }
                if (_cols.Length != n) _cols = new float[n];
                for (int i = 0; i < n; i++)
                {
                    float v = data[i];
                    _cols[i] = (float.IsNaN(v) || v <= NoDataAt) ? NONE : v + offset;
                }

                bool fresh = !_have || _hold.Length != n || hzPerCol != _hpp || tSec < _t;
                if (fresh)
                {
                    if (_hold.Length != n) _hold = new float[n];
                    Array.Copy(_cols, _hold, n);
                    _holdStart = startHz;
                    _noiseValid = false;    // another zoom or the first frame: the floor is this frame's
                }
                else
                {
                    // the held levels move with the view by whole columns (what is left of a column is kept for the next
                    // move, so a view that creeps - tuning with CTUN off - does not leave them behind)
                    long k = (long)Math.Round((startHz - _holdStart) / hzPerCol, MidpointRounding.AwayFromZero);
                    if (k != 0)
                    {
                        if (k >= n || k <= -n)
                        {
                            Array.Copy(_cols, _hold, n);
                            _noiseValid = false;    // a jump past the whole view (a band change)
                        }
                        else
                        {
                            float[] moved = new float[n];
                            for (int x = 0; x < n; x++)
                            {
                                long src = x + k;
                                moved[x] = src >= 0 && src < n ? _hold[src] : _cols[x];
                            }
                            _hold = moved;
                        }
                        _holdStart += k * hzPerCol;
                    }
                    float fall = HoldFallDbs * (float)Math.Max(0.0, Math.Min(0.5, tSec - _t));
                    for (int x = 0; x < n; x++)
                        _hold[x] = Math.Max(_cols[x], _hold[x] - fall);
                }
                _n = n;
                _start = startHz;
                _hpp = hzPerCol;
                _t = tSec;
                _have = true;

                // the noise floor of what is shown: the 20th percentile of the held levels of the columns with data
                if (!_noiseValid || tSec - _noiseT >= 0.05 || tSec < _noiseT)
                {
                    if (_scratch.Length < n) _scratch = new float[n];
                    float[] src = FloorOfFrame ? _cols : _hold;
                    int c = 0;
                    for (int i = 0; i < n; i++)
                        if (_cols[i] > NONE) _scratch[c++] = src[i];
                    if (c >= 16)
                    {
                        Array.Sort(_scratch, 0, c);
                        float k20 = _scratch[c / 5];
                        _noise = _noiseValid ? _noise + (k20 - _noise) * 0.2f : k20;
                        _noiseValid = true;
                        _noiseT = tSec;
                    }
                    else
                    {
                        _noiseValid = false;
                    }
                }

                // USB / LSB: the stations, from the FFT's bins (Feed); while there are none, from the columns with data
                _ssb = m.Ssb;
                if (m.Ssb)
                {
                    int c0 = 0, c1 = n - 1;
                    while (c0 < n && _cols[c0] <= NONE) c0++;
                    while (c1 > c0 && _cols[c1] <= NONE) c1--;
                    if (c1 - c0 >= 8 && !(_fedT >= 0.0 && Math.Abs(tSec - _fedT) < FedSec))
                    {
                        _stations.Add(_cols, c0, c1 - c0 + 1, startHz + (c0 + 0.5) * hzPerCol, hzPerCol, hzPerCol,
                            startHz + c0 * hzPerCol, startHz + (c1 + 1) * hzPerCol, tSec);
                    }
                    double grid = 500.0;    // carriers sit on the step from 500 Hz to 1 kHz, else on 500 Hz
                    if (m.StepHz >= 500.0 && m.StepHz <= 1000.0) grid = m.StepHz;
                    _grid = grid;
                    _stations.Update(m.Usb, grid, 0.0, tSec);
                }
                else
                {
                    _stations.Reset();
                    _fedT = -1.0;
                }
            }
        }

        public bool NoiseFloor(out float noiseDb)
        {
            lock (_sync)
            {
                noiseDb = _noise;
                return _have && _noiseValid;
            }
        }

        private bool usable(double tSec)
        {
            return _have && _noiseValid && _n > 0 && _hpp > 0.0 && _hold.Length == _n && tSec - _t <= StaleSec && tSec >= _t - StaleSec;
        }

        private static double onStep(double hz, double step)
        {
            return step > 0.0 ? Math.Round(hz / step, MidpointRounding.AwayFromZero) * step : hz;
        }

        // how far a station's voice stands over the noise floor shown, within 1 kHz of its carrier (its mark's height)
        private float stationAbove(ForkStationFinder.Station st)
        {
            double reach = Math.Min(1000.0, Math.Abs(st.FarHz - st.CarrierHz));
            double lo = st.FarHz > st.CarrierHz ? st.CarrierHz : st.CarrierHz - reach;
            int c0 = (int)Math.Floor((lo - _start) / _hpp), c1 = (int)Math.Floor((lo + reach - _start) / _hpp);
            float top = _noise;
            for (int i = Math.Max(0, c0); i <= Math.Min(_n - 1, c1); i++)
                top = Math.Max(top, _hold[i]);
            return top - _noise;
        }

        // Where a station's carrier is: the finder's, on the grid. Shift: what the voice's pitch says, once that is sure, to
        // 10 Hz (on 500 Hz when within 20 Hz of it, as most stations mean to be). A pitch that puts it into another cell of
        // the grid counts without Shift too: the finder took the voice's edge wrong.
        private double carrierOf(ForkStationFinder.Station st, ForkSnapMode m, bool exact)
        {
            double hz;
            if (!ForkSnapFine.VoiceCarrier(m.Rx, st.CarrierHz, m.Usb, out hz)) return st.CarrierHz;
            if (exact)
            {
                double near = onStep(hz, 500.0);
                return Math.Abs(hz - near) <= 20.0 ? near : onStep(hz, 10.0);
            }
            return Math.Abs(hz - st.CarrierHz) > 0.5 * _grid + 10.0 ? onStep(hz, _grid) : st.CarrierHz;
        }

        // The signal near hz (within radiusCols columns): the VFO frequency a click there tunes, and how far the signal
        // stands over the noise floor. false: no signal there (a plain click).
        public bool SnapAt(double hz, int radiusCols, ForkSnapMode m, bool exact, double tSec, out double tuneHz, out float aboveDb)
        {
            tuneHz = 0.0;
            aboveDb = 0f;
            lock (_sync)
            {
                if (m.None || !usable(tSec)) return false;
                int n = _n;
                double hpp = _hpp;
                int c0 = (int)Math.Floor((hz - _start) / hpp);
                if (c0 < 0 || c0 >= n) return false;
                float noise = _noise;
                float[] lv = _hold;

                if (m.Ssb)  // the station under the mouse
                {
                    ForkStationFinder.Station st;
                    if (!_stations.At(hz, radiusCols * hpp, out st)) return false;
                    aboveDb = stationAbove(st);
                    ForkSnapFine.AskVoice(m.Rx, st.CarrierHz, st.NearHz, m.Usb);
                    tuneHz = carrierOf(st, m, exact) + m.VfoOffsetHz;
                    return true;
                }

                int best = -1;
                float bestV = noise + SnapAboveDb;
                for (int i = Math.Max(0, c0 - radiusCols); i <= Math.Min(n - 1, c0 + radiusCols); i++)
                {
                    float v = lv[i];
                    if (v > bestV || (best >= 0 && v == bestV && Math.Abs(i - c0) < Math.Abs(best - c0)))
                    {
                        best = i;
                        bestV = v;
                    }
                }
                if (best < 0) return false;
                aboveDb = bestV - noise;

                double maxSideHz = Math.Max(3000.0, 0.75 * m.PassWidthHz);
                int maxCols = Math.Max(1, (int)Math.Ceiling(maxSideHz / hpp));
                float edgeDb = noise + EdgeAboveDb;
                int lo = best, hi = best;
                for (int i = best - 1; i >= 0 && best - i <= maxCols && lv[i] > edgeDb; i--) lo = i;
                for (int i = best + 1; i < n && i - best <= maxCols && lv[i] > edgeDb; i++) hi = i;

                bool tone = m.Cw || m.Dig;
                double sig;
                double q = hpp >= 10.0 ? 10.0 : 1.0;    // Shift: as finely as the trace tells it
                if (tone || hi - lo < 3 || (exact && m.Carrier))
                {
                    double d = 0.0; // the peak between columns (a parabola through the three around it)
                    if (best > 0 && best < n - 1)
                    {
                        double a = lv[best - 1], b = lv[best], cc = lv[best + 1];
                        double den = a - 2.0 * b + cc;
                        if (den < 0.0 && a > NONE && cc > NONE)
                            d = Math.Max(-0.5, Math.Min(0.5, 0.5 * (a - cc) / den));
                    }
                    sig = _start + (best + d + 0.5) * hpp;
                    double fine, binHz;
                    if (exact && ForkSnapFine.Peak(m.Rx, m.ZeroHz, sig, 1.5 * hpp, out fine, out binHz))
                    {
                        sig = fine;     // the carrier on the FFT's own bins, within a column and a half of the column's
                        q = binHz >= 10.0 ? 10.0 : 1.0;
                    }
                }
                else
                {
                    sig = _start + (0.5 * (lo + hi) + 0.5) * hpp;
                }

                double v0 = sig + m.VfoOffsetHz;
                if (exact)
                {
                    tuneHz = onStep(v0, q);
                }
                else if (tone)
                    tuneHz = m.StepHz > 0.0 && m.StepHz <= 100.0 ? onStep(v0, m.StepHz) : onStep(v0, 10.0);
                else
                    tuneHz = m.StepHz > 0.0 && m.StepHz <= 25000.0 ? onStep(v0, m.StepHz) : onStep(v0, 10.0);
                return true;
            }
        }

        // The signals in view (the strongest MaxMarks), in frequency order
        public List<Mark> BuildMarks(int radiusCols, ForkSnapMode m, bool exact, double tSec)
        {
            List<Mark> marks = new List<Mark>();
            lock (_sync)
            {
                if (m.None || !usable(tSec)) return marks;
                int n = _n;
                int r = Math.Max(1, radiusCols);
                if (m.Ssb)  // one mark a station, on its carrier
                {
                    foreach (ForkStationFinder.Station st in _stations.Shown)
                    {
                        double c = carrierOf(st, m, exact);
                        if (c >= _start && c < _start + n * _hpp)
                            marks.Add(new Mark { PosHz = c, TuneHz = c + m.VfoOffsetHz, AboveDb = stationAbove(st) });
                    }
                    marks.Sort((a, b) => b.AboveDb.CompareTo(a.AboveDb));
                    if (marks.Count > MaxMarks) marks.RemoveRange(MaxMarks, marks.Count - MaxMarks);
                }
                else
                {
                    float floorDb = _noise + SnapAboveDb;
                    List<int> peaks = new List<int>();
                    for (int i = 0; i < n; i++)
                    {
                        float v = _hold[i];
                        if (v <= floorDb) continue;
                        bool top = true;
                        for (int k = Math.Max(0, i - r); k <= Math.Min(n - 1, i + r) && top; k++)
                            top = !(_hold[k] > v || (k < i && _hold[k] == v));
                        if (top) peaks.Add(i);
                    }
                    float[] hold = _hold;
                    peaks.Sort((a, b) => hold[b].CompareTo(hold[a]));
                    if (peaks.Count > MaxMarks) peaks.RemoveRange(MaxMarks, peaks.Count - MaxMarks);
                    foreach (int i in peaks)
                    {
                        double peakHz = _start + (i + 0.5) * _hpp;
                        double tune;
                        float above;
                        if (!SnapAt(peakHz, r, m, exact, tSec, out tune, out above)) continue;
                        bool dup = false;
                        foreach (Mark k in marks)
                            if (Math.Abs(k.TuneHz - tune) < 1.0) { dup = true; break; }
                        if (dup) continue;
                        marks.Add(new Mark { PosHz = tune - m.VfoOffsetHz, TuneHz = tune, AboveDb = above });
                    }
                }
            }
            marks.Sort((a, b) => a.PosHz.CompareTo(b.PosHz));
            return marks;
        }
    }

    // ------------------------------------------------------------------------------------------------ SSB stations
    // The SSB stations in a spectrum (ArtSDR's dsp/StationFinder, rc103.8). Reading one column at a time gave each strong
    // syllable of a voice, each spur and each carrier a mark of its own. Here the whole span is explained by stations,
    // each a block of audio up to about 2.8 kHz wide that begins beside its carrier:
    // - the spectrum on a fixed grid of cells (50 Hz where the columns resolve them), each over the noise floor around
    //   it in that same frame (a static crash lifts both, and counts for nothing);
    // - each cell's activity, quick to rise and slow to fall: a voice fills its whole width within a second or two; what
    //   stands alone and narrow (a spur, a carrier, CW) is taken out;
    // - the set of stations that explains the most activity: none nearer than 2 kHz to the next, each with its edge where
    //   the quiet strip beside a carrier ends. This fork: the level must fall there too, by a good part of the voice's own
    //   (a voice wider than 2.7 kHz, or with splatter beside it, was taken for two, and its edge for one inside it);
    // - a station's carrier on the grid (500 Hz or the step), the voice beginning 50 - 450 Hz from it.
    public sealed class ForkStationFinder
    {
        public struct Station
        {
            public double CarrierHz;
            public double NearHz, FarHz;    // where its voice begins (beside the carrier) and ends
            public float AboveDb;           // its strongest level over the noise floor near the carrier (held)
        }

        private sealed class Track
        {
            public Station S;
            public double First, Last;      // seen
            public bool Shown;
        }

        private const double AddSec = 0.045, UpdateSec = 0.15;
        private const double RiseSec = 0.6, FallSec = 4.0;              // a cell's activity
        private const float HoldFallDbs = 8.0f;
        private const float ActiveDb = 6.0f, ActiveSpanDb = 10.0f;      // over the floor: 0 at 6 dB, 1 at 16
        private const double FloorWindowHz = 12500.0;                   // each side
        private const double MaskReachHz = 3000.0;
        private const float MaskUnderDb = 24.0f;
        private const double VoiceHz = 2700.0, MinSpacingHz = 2000.0;
        private const double EdgeInHz = 300.0, EdgeOutHz = 400.0;
        private const double GapHz = 130.0;     // the voice begins about this far from the carrier (40 m and 20 m: 50 - 250 Hz)
        private const float StationCost = 4.0f, CrowdCost = 5.0f, CellCost = 0.05f;   // in 50 Hz cells of full activity
        private const double StepHz = 250.0;                            // each side of an edge
        private const float StepCost = 1.0f, StepPart = 0.4f;           // for each dB the fall there lacks of this part of the voice's level
        private const double ShowSec = 0.45, KeepSec = 2.0;
        // Within a voice's width of a station shown in the last MemorySec another one must be seen this long: a voice
        // changes shape from one word to the next, a second station beside it stays
        private const double NextToHz = 2900.0, NextToSec = 3.0, MemorySec = 10.0;
        private const double SteadySec = 1.5, SteadyWideHz = 3600.0;   // steady and wider than any voice (a radar): not stations
        private const double LeastHz = 350.0;                           // a voice fills at least this much
        private const float kNone = -1000.0f;

        private double _cell;       // Hz
        private double _bin;        // Hz, the spectrum's: a carrier is some bins wide
        private long _k0;           // cell i covers (_k0 + i) * _cell ... + _cell
        private float[] _active = new float[0];     // 0 .. 1
        private float[] _steady = new float[0];     // 0 .. 1: how much of the last seconds it was fully active
        private float[] _hold = new float[0];       // dB over the floor, falling
        private float[] _mask = new float[0];       // dB over the floor: what a strong station near by leaks is under this
        private float[] _level = new float[0];      // scratch: this frame's cells
        private double _addT = -1.0, _updateT = -1.0;
        private int _frames;
        private bool _usb;
        private readonly List<Track> _tracks = new List<Track>();
        private readonly List<Station> _shown = new List<Station>();

        public List<Station> Shown { get { return _shown; } }

        private static double cellFor(double binHz)
        {
            return 50.0 * Math.Max(1.0, Math.Ceiling(binHz / 50.0));
        }

        private static int lround(double v)
        {
            return (int)Math.Round(v, MidpointRounding.AwayFromZero);
        }

        public void Reset()
        {
            _cell = 0.0;
            _active = new float[0];
            _steady = new float[0];
            _hold = new float[0];
            _mask = new float[0];
            _tracks.Clear();
            _shown.Clear();
            _addT = _updateT = -1.0;
            _frames = 0;
        }

        // The cells the next frame covers: what is known of them is kept (a pan), at another cell size read across (a zoom)
        private void regrid(double cell, long k0, int n)
        {
            if (cell == _cell && k0 == _k0 && n == _active.Length) return;
            float[] active = new float[n], steady = new float[n], hold = new float[n];
            if (_cell > 0.0)
            {
                for (int i = 0; i < n; i++)
                {
                    double hz = ((double)k0 + i + 0.5) * cell;
                    long src = (long)Math.Floor(hz / _cell) - _k0;
                    if (src >= 0 && src < _active.Length)
                    {
                        active[i] = _active[src];
                        steady[i] = _steady[src];
                        hold[i] = _hold[src];
                    }
                }
            }
            _active = active;
            _steady = steady;
            _hold = hold;
            _mask = new float[n];
            _cell = cell;
            _k0 = k0;
        }

        // One spectrum frame: level db[first + i] (dB, i < n) at firstHz + i * binHz (resolutionHz: how far apart the
        // spectrum tells two carriers), trusted from validLoHz to validHiHz, at time t (s)
        public void Add(float[] db, int first, int n, double firstHz, double binHz, double resolutionHz, double validLoHz, double validHiHz, double t)
        {
            if (n <= 0 || binHz <= 0.0) return;
            double dt = _addT < 0.0 || t < _addT ? 0.05 : Math.Min(t - _addT, 0.5);
            if (_addT >= 0.0 && t >= _addT && t - _addT < AddSec) return;
            double lo = Math.Max(validLoHz, firstHz), hi = Math.Min(validHiHz, firstHz + (n - 1) * binHz);
            double cell = cellFor(Math.Max(binHz, resolutionHz));
            long k0 = (long)Math.Ceiling(lo / cell), k1 = (long)Math.Floor(hi / cell);
            if (k1 - k0 < 40) return;
            _addT = t;
            _bin = Math.Max(resolutionHz, 1.0);
            int cells = (int)(k1 - k0);
            regrid(cell, k0, cells);

            if (_level.Length != cells) _level = new float[cells];
            for (int i = 0; i < cells; i++) _level[i] = kNone;
            int i0 = Math.Max(0, (int)Math.Ceiling((k0 * cell - firstHz) / binHz));
            int i1 = Math.Min(n - 1, (int)Math.Floor((k1 * cell - firstHz) / binHz));
            for (int i = i0; i <= i1; i++)
            {
                long k = (long)Math.Floor((firstHz + i * binHz) / cell) - k0;
                if (k >= 0 && k < cells)
                {
                    float v = db[first + i];
                    if (v > _level[k]) _level[k] = v;
                }
            }
            for (int i = 1; i + 1 < cells; i++)
                if (_level[i] == kNone)
                    _level[i] = Math.Max(_level[i - 1], _level[i + 1]);

            // The noise floor around each cell: the lower quartile of the 25 kHz about it, at knots, interpolated
            int half = Math.Max(40, (int)(FloorWindowHz / cell));
            int count = cells;
            int knotsN = Math.Max(1, (count + half - 1) / half);
            float[] knots = new float[knotsN];
            float[] sample = new float[2 * half];
            for (int q = 0; q < knotsN; q++)
            {
                int c = q * half + half / 2;
                int sn = 0;
                for (int i = Math.Max(0, c - half); i < Math.Min(count, c + half); i++)
                    if (_level[i] > -300.0f) sample[sn++] = _level[i];
                if (sn == 0)
                {
                    knots[q] = q == 0 ? 0.0f : knots[q - 1];
                    continue;
                }
                Array.Sort(sample, 0, sn);
                knots[q] = sample[sn / 4];
            }
            float up = (float)(1.0 - Math.Exp(-dt / RiseSec)), down = (float)(1.0 - Math.Exp(-dt / FallSec));
            _frames = Math.Min(_frames + 1, 1000);
            float even = (float)Math.Max(1.0 - Math.Exp(-dt / SteadySec), 1.0 / _frames);
            float fall = HoldFallDbs * (float)dt;
            for (int i = 0; i < count; i++)
            {
                double x = (i - half / 2) / (double)half;
                int q = Math.Max(0, Math.Min(knotsN - 1, (int)Math.Floor(x)));
                int q1 = Math.Min(q + 1, knotsN - 1);
                float w = (float)Math.Max(0.0, Math.Min(1.0, x - q));
                float floorDb = knots[q] + (knots[q1] - knots[q]) * w;
                float over = _level[i] > -300.0f ? Math.Max(0.0f, _level[i] - floorDb) : 0.0f;
                _hold[i] = Math.Max(over, _hold[i] - fall);
                float a = Math.Max(0.0f, Math.Min(1.0f, (over - Math.Max(ActiveDb, _mask[i])) / ActiveSpanDb));
                _active[i] += (a - _active[i]) * (a > _active[i] ? up : down);
                _steady[i] += ((a > 0.7f ? 1.0f : 0.0f) - _steady[i]) * even;
            }
        }

        private void find(bool usb, double gridHz, double gridOffsetHz, List<Station> outList)
        {
            outList.Clear();
            int n = _active.Length;
            if (n == 0 || _cell <= 0.0) return;
            double cellHz = _cell;
            Func<double, int> cellsOf = (hz) => Math.Max(1, lround(hz / cellHz));
            // z: the activity with audio rising to the right (LSB mirrored); narrow things standing alone taken out
            float[] z = new float[n];
            {
                int nearC = cellsOf(Math.Max(150.0, 4.0 * _bin)), farC = Math.Max(nearC + 1, cellsOf(Math.Max(300.0, 6.0 * _bin)));
                float[] act = _active;
                float[] y = (float[])_active.Clone();
                for (int i = 0; i < n; i++)
                {
                    float v = act[i];
                    if (v < 0.3f) continue;
                    float flank = 0.0f;
                    for (int d = nearC; d <= farC; d++)
                    {
                        if (i - d >= 0 && act[i - d] > flank) flank = act[i - d];
                        if (i + d < n && act[i + d] > flank) flank = act[i + d];
                    }
                    if (flank < 0.35f * v)
                        for (int d = -(nearC - 1); d <= nearC - 1; d++)
                            if (i + d >= 0 && i + d < n)
                                y[i + d] = Math.Min(y[i + d], flank);
                }
                // a run of steady activity wider than any voice (an over-the-horizon radar, a wide data signal)
                int hole = cellsOf(400.0), wideRun = cellsOf(SteadyWideHz);
                for (int i = 0; i < n;)
                {
                    if (_steady[i] < 0.7f) { i++; continue; }
                    int last = i, k = i;
                    for (; k < n && k - last <= hole; k++)
                        if (_steady[k] >= 0.7f) last = k;
                    if (last - i >= wideRun)
                    {
                        int pad = cellsOf(3000.0);  // its skirts too
                        for (int d = Math.Max(0, i - pad); d < Math.Min(n, last + pad); d++) y[d] = 0.0f;
                    }
                    i = k;
                }
                for (int i = 0; i < n; i++) z[i] = usb ? y[i] : y[n - 1 - i];
            }
            float unit = (float)(_cell / 50.0);
            float[] sum = new float[n + 1];
            for (int i = 0; i < n; i++) sum[i + 1] = sum[i] + z[i] * unit;
            Func<int, int, float> total = (a, b) =>
            {
                a = Math.Max(0, Math.Min(n, a));
                b = Math.Max(0, Math.Min(n, b));
                return b > a ? sum[b] - sum[a] : 0.0f;
            };
            int wide = cellsOf(VoiceHz), space = Math.Max(1, cellsOf(MinSpacingHz)), inC = cellsOf(EdgeInHz), before = cellsOf(EdgeOutHz);
            float[] held = new float[n + 1];
            for (int i = 0; i < n; i++) held[i + 1] = held[i] + _hold[usb ? i : n - 1 - i];
            int stepC = cellsOf(StepHz);
            Func<int, float> edge = (e) =>
            {
                float inside = (held[Math.Min(n, e + stepC)] - held[e]) / stepC, outside = (held[e] - held[Math.Max(0, e - stepC)]) / stepC;
                return total(e, e + inC) - total(e - before, e) - StepCost * Math.Max(0.0f, StepPart * inside - (inside - outside));
            };
            Func<int, int, float> cover = (e, w) => total(e, e + w) - CellCost * unit * w;
            // best[e]: the most that stations beginning at cell e or later explain; one begins at first[e], the next at next[e]
            float[] best = new float[n + 1];
            int[] next = new int[n + 1], first = new int[n + 1];
            float[] begin = new float[n + 1];   // a station at e with everything after it
            for (int i = 0; i <= n; i++) { next[i] = -1; first[i] = -1; }
            for (int e = n - 1; e >= 0; e--)
            {
                float own = edge(e) - StationCost;
                float v = cover(e, wide) + (e + wide <= n ? best[e + wide] : 0.0f);
                int nx = e + wide <= n ? first[e + wide] : -1;
                for (int b = e + space; b < Math.Min(n, e + wide); b++)
                {
                    float u = cover(e, b - e) + begin[b] - CrowdCost;
                    if (u > v)
                    {
                        v = u;
                        nx = b;
                    }
                }
                begin[e] = own + v;
                next[e] = nx;
                best[e] = best[e + 1];
                first[e] = first[e + 1];
                if (e >= before && own + v > best[e])
                {
                    best[e] = own + v;
                    first[e] = e;
                }
            }
            long k0 = _k0;
            Func<double, double> hzOf = (c) => ((double)k0 + (usb ? c : n - c)) * cellHz;  // the frequency of z's cell boundary c
            double dir = usb ? 1.0 : -1.0;
            List<float> lowList = new List<float>();
            for (int e = first[0]; e >= 0; e = next[e])
            {
                int end = next[e] >= 0 ? Math.Min(e + wide, next[e]) : e + wide;
                // the edge: the first cell near e as active as the voice beside the carrier is
                lowList.Clear();
                for (int i = e; i < Math.Min(n, e + cellsOf(1200.0)); i++) lowList.Add(z[i]);
                lowList.Sort();
                float q75 = lowList[Math.Min(lowList.Count - 1, lowList.Count * 3 / 4)];
                float refA = Math.Max(0.15f, 0.4f * q75);
                int at = e;
                {
                    // of the steps up in activity near e the outermost one nearly as high as the highest (what another
                    // station left beside this one is a low step)
                    int w4 = cellsOf(200.0), i0 = Math.Max(0, e - cellsOf(300.0)), i1 = Math.Min(n - 1, e + cellsOf(600.0));
                    Func<int, float> stepUp = (i) => (total(i, i + w4) - total(i - w4, i)) / (unit * w4);
                    float top = 0.0f;
                    for (int i = i0; i < i1; i++)
                        if (z[i] > refA) top = Math.Max(top, stepUp(i));
                    for (int i = i0; i < i1; i++)
                        if (z[i] > refA && stepUp(i) >= 0.6f * top)
                        {
                            at = i;
                            break;
                        }
                }
                int filled = 0;
                for (int i = at; i < Math.Min(n, end); i++)
                    filled += z[i] > 0.2f ? 1 : 0;
                if (filled * _cell < LeastHz + 4.0 * _bin) continue;
                Station s = new Station();
                s.NearHz = hzOf(at) + dir * (0.5 * (_cell - 50.0) + _bin);    // less the cell's and the spectrum's own width
                s.FarHz = hzOf(Math.Min(n, end));
                double cost = 1e30;
                double guess = Math.Round((s.NearHz - dir * GapHz - gridOffsetHz) / gridHz, MidpointRounding.AwayFromZero);
                for (int d = -2; d <= 2; d++)
                {
                    double c = (guess + d) * gridHz + gridOffsetHz;
                    double gap = dir * (s.NearHz - c);
                    double p = Math.Abs(gap - GapHz) / 200.0 + Math.Max(0.0, -gap - 50.0) / 60.0;
                    if (gridHz < 750.0 && Math.Abs(Math.IEEERemainder(c, 1000.0)) > 1.0)
                        p += 0.5 + _bin / 250.0;
                    bool known = false;
                    foreach (Station k in _shown)
                        if (Math.Abs(k.CarrierHz - c) < 1.0) { known = true; break; }
                    if (!known)
                        foreach (Track k in _tracks)
                            if (k.Shown && Math.Abs(k.S.CarrierHz - c) < 1.0) { known = true; break; }
                    if (known) p -= 0.6;    // the one shown already, unless another is clearly better
                    if (p < cost)
                    {
                        cost = p;
                        s.CarrierHz = c;
                    }
                }
                for (int i = Math.Max(0, at); i < Math.Min(n, at + cellsOf(1000.0)); i++)
                    s.AboveDb = Math.Max(s.AboveDb, _hold[usb ? i : n - 1 - i]);
                outList.Add(s);
            }
            if (!usb) outList.Reverse();
        }

        // The stations now; gridHz / gridOffsetHz: the frequencies carriers sit on
        public List<Station> Update(bool usb, double gridHz, double gridOffsetHz, double t)
        {
            if (_updateT >= 0.0 && t >= _updateT && t - _updateT < UpdateSec && usb == _usb) return _shown;
            if (usb != _usb)
            {
                _tracks.Clear();
                _shown.Clear();
            }
            _usb = usb;
            _updateT = t;
            int n = _active.Length;
            if (n == 0) return _shown;
            // what a strong voice leaks beside it (the FFT window, splatter): its level (what is 250 Hz wide) less MaskUnderDb
            {
                int w = Math.Max(1, lround(250.0 / _cell)), reach = Math.Max(1, lround(MaskReachHz / _cell));
                float[] solid = new float[n];
                for (int i = 0; i + w <= n; i++)
                {
                    float v = _hold[i];
                    for (int d = 1; d < w; d++) v = Math.Min(v, _hold[i + d]);
                    solid[i + w / 2] = v;
                }
                if (_mask.Length != n) _mask = new float[n];
                int[] dq = new int[n];  // a sliding maximum over +/- reach
                int head = 0, tail = 0;
                for (int i = 0; i < n + reach; i++)
                {
                    if (i < n)
                    {
                        while (tail > head && solid[dq[tail - 1]] <= solid[i]) tail--;
                        dq[tail++] = i;
                    }
                    int c = i - reach;
                    if (c >= 0 && c < n)
                    {
                        while (head < tail && dq[head] < c - reach) head++;
                        _mask[c] = head < tail ? solid[dq[head]] - MaskUnderDb : 0.0f;
                    }
                }
            }
            List<Station> now = new List<Station>();
            find(usb, gridHz, gridOffsetHz, now);
            foreach (Station s in now)
            {
                Track hit = null;
                foreach (Track k in _tracks)
                    if (Math.Abs(k.S.CarrierHz - s.CarrierHz) < 1.0) hit = k;
                if (hit != null)
                {
                    if (hit.Shown && t - hit.Last > KeepSec) hit.First = t;
                    hit.S = s;
                    hit.Last = t;
                }
                else
                {
                    _tracks.Add(new Track { S = s, First = t, Last = t, Shown = false });
                }
            }
            _tracks.RemoveAll((k) => t - k.Last > (k.Shown ? MemorySec : 0.5) || k.Last > t);
            _tracks.Sort((a, b) => a.Shown != b.Shown ? (a.Shown ? -1 : 1) : a.First.CompareTo(b.First));
            _shown.Clear();
            foreach (Track k in _tracks)
            {
                if (k.Shown ? t - k.Last > KeepSec : t - k.Last > 0.01) continue;
                if (!k.Shown)
                {
                    bool beside = false;
                    foreach (Track o in _tracks)
                        if (o.Shown && Math.Abs(o.S.CarrierHz - k.S.CarrierHz) < NextToHz) { beside = true; break; }
                    if (t - k.First < (beside ? NextToSec : ShowSec)) continue;
                    // the same station read differently: instead of the one shown, once that has not been seen for a while
                    bool taken = false;
                    foreach (Station o in _shown)
                        if (Math.Abs(o.CarrierHz - k.S.CarrierHz) < MinSpacingHz - 100.0) { taken = true; break; }
                    if (taken) continue;
                }
                k.Shown = true;
                _shown.Add(k.S);
            }
            // a station that took another's place: the other is forgotten
            _tracks.RemoveAll((k) =>
            {
                if (!(k.Shown && t - k.Last > KeepSec)) return false;
                foreach (Station o in _shown)
                    if (Math.Abs(o.CarrierHz - k.S.CarrierHz) < MinSpacingHz - 100.0) return true;
                return false;
            });
            _shown.Sort((a, b) => a.CarrierHz.CompareTo(b.CarrierHz));
            return _shown;
        }

        // The station a point of the spectrum belongs to (its voice, the quiet strip beside its carrier, or within nearHz
        // of the carrier); false: none
        public bool At(double hz, double nearHz, out Station hit)
        {
            hit = new Station();
            bool found = false;
            double bestD = 1e30;
            foreach (Station s in _shown)
            {
                double lo = Math.Min(s.CarrierHz, s.FarHz), hi = Math.Max(s.CarrierHz, s.FarHz);
                double d = hz < lo ? lo - hz : hz > hi ? hz - hi : 0.0;
                if (d > nearHz) continue;
                double c = d * 10.0 + Math.Abs(hz - s.CarrierHz);  // inside one first, then the nearer carrier
                if (c < bestD)
                {
                    bestD = c;
                    hit = s;
                    found = true;
                }
            }
            return found;
        }
    }

    // ------------------------------------------------------------------------------------------------ the display
    partial class Display
    {
        private static readonly ForkSnapEngine[] _forkSnap = { new ForkSnapEngine(), new ForkSnapEngine() };

        // the line under the mouse, found while the panadapter is drawn, used again over that receiver's waterfall
        private struct ForkSnapCursor
        {
            public bool Valid;
            public float X, LineW;
            public double Frame;    // the frame it was found in
        }
        private static readonly ForkSnapCursor[] _forkSnapCursor = new ForkSnapCursor[2];

        // as last drawn (tests)
        private static volatile ForkSnapEngine.Mark[][] _forkSnapDrawn = { new ForkSnapEngine.Mark[0], new ForkSnapEngine.Mark[0] };
        private static readonly int[] _forkSnapLabels = new int[2];
        private static readonly string[] _forkSnapTagText = { "", "" };
        public static ForkSnapEngine.Mark[] ForkSnapMarksDrawn(int rx) { return _forkSnapDrawn[rx == 2 ? 1 : 0]; }
        public static int ForkSnapLabelsDrawn(int rx) { return _forkSnapLabels[rx == 2 ? 1 : 0]; }
        public static string ForkSnapTagText(int rx) { return _forkSnapTagText[rx == 2 ? 1 : 0]; }

        // tests: a made-up spectrum in place of the radio's (levels in dBm as shown; null: off)
        public delegate void ForkSnapTestSpectrum(int rx, float[] dbm, int n, double startHz, double hzPerCol, double tSec);
        public static volatile ForkSnapTestSpectrum ForkSnapTest;

        private static SharpDX.DirectWrite.TextFormat _forkSnapMarkFont, _forkSnapTagFont, _forkSnapBoxFont;
        private static SharpDX.DirectWrite.Factory _forkSnapFontsOf;

        private static void forkSnapReleaseFonts()
        {
            if (_forkSnapMarkFont != null) SharpDX.Utilities.Dispose(ref _forkSnapMarkFont);
            if (_forkSnapTagFont != null) SharpDX.Utilities.Dispose(ref _forkSnapTagFont);
            if (_forkSnapBoxFont != null) SharpDX.Utilities.Dispose(ref _forkSnapBoxFont);
            _forkSnapMarkFont = _forkSnapTagFont = _forkSnapBoxFont = null;
            _forkSnapFontsOf = null;
        }

        private static bool forkSnapFonts()
        {
            if (fontFactory == null || _d2dRenderTarget == null) return false;
            if (_forkSnapFontsOf == fontFactory && _forkSnapMarkFont != null) return true;
            forkSnapReleaseFonts();
            float k = _d2dRenderTarget.DotsPerInch.Width * HighDpi.FontScale / 72f;
            _forkSnapMarkFont = new SharpDX.DirectWrite.TextFormat(fontFactory, "Arial", 6.75f * k);   // 9 px at 100 %
            _forkSnapTagFont = new SharpDX.DirectWrite.TextFormat(fontFactory, "Arial", 7.5f * k);     // 10 px
            _forkSnapBoxFont = new SharpDX.DirectWrite.TextFormat(fontFactory, "Arial", 8.25f * k);    // 11 px
            _forkSnapFontsOf = fontFactory;
            return true;
        }

        // The frequency (Hz) the display's zero stands for: the VFO, or the centre with CTUN on. Display.VFOA / VFOB hold
        // it cut to whole Hz ((long)(MHz * 1e6) can come out 1 Hz low); the console's own values say which whole Hz it is
        private static double forkSnapBaseHz(int rx)
        {
            long v = rx == 1 ? vfoa_hz : vfob_hz;
            try
            {
                double a = Math.Round((rx == 1 ? console.CentreFrequency : console.CentreRX2Frequency) * 1e6);
                if (Math.Abs(a - v) <= 1.0) return a;
                double b = Math.Round((rx == 1 ? console.VFOAFreq : console.VFOBFreq) * 1e6);
                if (Math.Abs(b - v) <= 1.0) return b;
            }
            catch { }
            return v;
        }

        // The view: the frequency of the left edge as the frequency scale labels it (the frequency a click there tunes),
        // and the Hz across the whole width
        private static bool forkSnapView(int rx, out double startHz, out double widthHz)
        {
            int low = rx == 1 ? rx_display_low : rx2_display_low, high = rx == 1 ? rx_display_high : rx2_display_high;
            widthHz = high - low;
            startHz = 0.0;
            if (widthHz <= 0.0) return false;
            int rit = 0;
            try { if (rx == 1 && !console.CTuneDisplay) rit = rit_hz; } catch { }
            startHz = forkSnapBaseHz(rx) + rit + getCWSideToneShift(rx) + low;
            return true;
        }

        // the frequency, as the scale labels it, of the middle of receiver rx's FFT
        public static bool ForkSnapZeroHz(int rx, out double zeroHz)
        {
            double width;
            if (!forkSnapView(rx, out zeroHz, out width)) return false;
            zeroHz -= rx == 1 ? rx_display_low : rx2_display_low;
            return true;
        }

        private static ForkSnapMode forkSnapMode(int rx)
        {
            DSPMode mode = rx == 1 ? rx1_dsp_mode : rx2_dsp_mode;
            ForkSnapMode m = new ForkSnapMode();
            m.Name = mode.ToString();
            m.None = mode == DSPMode.DRM || mode == DSPMode.FIRST || mode == DSPMode.LAST;
            m.Cw = mode == DSPMode.CWL || mode == DSPMode.CWU;
            m.Dig = mode == DSPMode.DIGL || mode == DSPMode.DIGU;
            m.Usb = mode == DSPMode.USB;
            m.Lsb = mode == DSPMode.LSB;
            m.Carrier = mode == DSPMode.AM || mode == DSPMode.SAM;
            double zero;
            if (ForkSnapZeroHz(rx, out zero))
            {
                m.Rx = rx;
                m.ZeroHz = zero;
            }
            m.PassWidthHz = Math.Abs(rx == 1 ? rx1_filter_high - rx1_filter_low : rx2_filter_high - rx2_filter_low);
            try
            {
                m.StepHz = console.CurrentTuneStepHz;
                // as a stock click: the tone lands on the click tune offset (RX1: unless the filter is shown at the mouse)
                if (mode == DSPMode.DIGL && (rx == 2 || !click_tune_filter)) m.VfoOffsetHz = console.DIGLClickTuneOffset;
                else if (mode == DSPMode.DIGU && (rx == 2 || !click_tune_filter)) m.VfoOffsetHz = -console.DIGUClickTuneOffset;
            }
            catch { }
            return m;
        }

        private static int forkSnapRadiusCols()
        {
            return Math.Max(1, (int)Math.Round(8f * HighDpi.Scale / Math.Max(1, m_nDecimation)));
        }

        public static double ForkSnapNowSec { get { return _high_perf_timer.ElapsedMsec * 0.001; } }

        // The mouse handlers: the VFO frequency (Hz) a click at pixel x of receiver rx's panadapter or waterfall tunes;
        // false: no signal there
        public static bool ForkSnapAtX(int rx, int x, int panelWidth, bool exact, out double tuneHz, out float aboveDb)
        {
            tuneHz = 0.0;
            aboveDb = 0f;
            double start, width;
            if (panelWidth <= 0 || localMox(rx) || !forkSnapView(rx, out start, out width)) return false;
            double hz = start + (x + 0.5) / panelWidth * width;
            return _forkSnap[rx == 2 ? 1 : 0].SnapAt(hz, forkSnapRadiusCols(), forkSnapMode(rx), exact, ForkSnapNowSec, out tuneHz, out aboveDb);
        }

        // tests: what the finders hold is forgotten (the made-up band was swapped), by the display thread before the
        // next frame's band (a frame under way still carries the last one)
        private static volatile bool _forkSnapForget1, _forkSnapForget2;
        public static void ForkSnapForget()
        {
            _forkSnapForget1 = true;
            _forkSnapForget2 = true;
        }

        // a spectrum for receiver rx's station finder (ForkSnapFine's thread)
        public static void ForkSnapFeed(int rx, float[] db, int n, double firstHz, double stepHz, double resolutionHz, double loHz, double hiHz, double tSec)
        {
            _forkSnap[rx == 2 ? 1 : 0].Feed(db, n, firstHz, stepHz, resolutionHz, loHz, hiHz, tSec);
        }

        // receiver rx in USB / LSB
        public static bool ForkSnapSsb(int rx, out bool usb)
        {
            DSPMode mode = rx == 1 ? rx1_dsp_mode : rx2_dsp_mode;
            usb = mode == DSPMode.USB;
            return usb || mode == DSPMode.LSB;
        }

        public static bool ForkSnapViewOf(int rx, out double startHz, out double widthHz)
        {
            return forkSnapView(rx, out startHz, out widthHz);
        }

        // tests: where the frequency (Hz, as the scale labels it) is on receiver rx's panadapter, in pixels
        public static bool ForkSnapXOfHz(int rx, double hz, int panelWidth, out int x)
        {
            x = 0;
            double start, width;
            if (!forkSnapView(rx, out start, out width)) return false;
            x = (int)Math.Floor((hz - start) / width * panelWidth);
            return true;
        }

        // the columns from the test spectrum, when one is set (both the drawn copy and the untouched one)
        private static void forkSnapTestFill(int rx, float[] data, float[] dataCopy, int n, float fOffset)
        {
            ForkSnapTestSpectrum test = ForkSnapTest;
            if (test == null || data == null || n <= 0 || n > data.Length) return;
            if (rx == 1 && _forkSnapForget1) { _forkSnapForget1 = false; _forkSnap[0].Reset(); }
            if (rx == 2 && _forkSnapForget2) { _forkSnapForget2 = false; _forkSnap[1].Reset(); }
            double start, width;
            if (!forkSnapView(rx, out start, out width)) return;
            test(rx, data, n, start, width / n, m_dElapsedFrameStart * 0.001);
            for (int i = 0; i < n; i++) data[i] -= fOffset;
            if (dataCopy != null && dataCopy.Length >= n) Array.Copy(data, dataCopy, n);
        }

        // a rectangle on whole pixels (the render target is moved half a pixel for lines)
        private static void forkSnapFill(SharpDX.Direct2D1.Brush b, float x, float y, float w, float h)
        {
            if (b == null || w <= 0f || h <= 0f) return;
            _d2dRenderTarget.FillRectangle(new SharpDX.RectangleF(x - 0.5f, y - 0.5f, w, h), b);
        }

        // Would a left click at the mouse tune receiver rx to the mouse (and so to a snapped signal)? shift: a Shift + click
        // on a signal does so inside the passband, on a filter edge and with CTUN off as well.
        public static bool ForkSnapClickTunes(int rx, int W, int cx, int cy, bool shift)
        {
            if (_spot_highlighted) return false;
            if (shift)
            {
                if (HighlightNotch != null) return false;           // the press is the notch's
                if (rx == 1 ? m_bHighlightNumberScaleRX1 : m_bHighlightNumberScaleRX2) return false;
                return cy >= (rx == 2 ? displayTargetHeight / 2 : 0) + HighDpi.Px(15);     // the drag strip
            }
            bool crosshair = current_click_tune_mode != ClickTuneMode.Off;
            bool ctun = rx == 1 ? _rx1ClickDisplayCTUN : _rx2ClickDisplayCTUN;
            if (!crosshair && !ctun) return false;                  // a press there drags the spectrum
            if (rx == 1 ? m_nHightlightFilterEdgeRX1 != 0 : m_nHightlightFilterEdgeRX2 != 0) return false;
            if (rx == 1 ? m_bHighlightNumberScaleRX1 : m_bHighlightNumberScaleRX2) return false;
            if (!crosshair)
            {
                int top = rx == 2 ? displayTargetHeight / 2 : 0;
                if (cy < top + HighDpi.Px(15)) return false;        // the drag strip
                // the passband, from the VFO line to the far filter edge: a click there moves nothing
                int fl, fr;
                getFilterXPositions(rx, W, false, isRxDuplex(rx), out fl, out fr);
                int low = rx == 1 ? rx_display_low : rx2_display_low, high = rx == 1 ? rx_display_high : rx2_display_high;
                int diff = rx == 1 ? freq_diff : rx2_freq_diff;
                int vfoX = high > low ? (int)((float)(-diff - low) / (high - low) * W) : 0;
                int a = Math.Min(Math.Min(fl, fr), vfoX - HighDpi.Px(3)), b = Math.Max(Math.Max(fl, fr), vfoX + HighDpi.Px(3));
                if (cx >= a && cx <= b) return false;
            }
            return true;
        }

        // Called at the end of the panadapter of receiver rx (inside its clip): feeds the finder with this frame, draws
        // the marks and, with the mouse near a signal, the line and its tag / CLICK box
        private static void forkSnapPanadapter(int rx, float[] dataCopy, int n, float fOffset, int W, int H, int nVerticalShift, int grid_max, float dbmToPixel, bool local_mox)
        {
            int ri = rx == 2 ? 1 : 0;
            ForkSnapEngine eng = _forkSnap[ri];
            _forkSnapCursor[ri].Valid = false;
            double start, width;
            // fed with SNAP and Marks off too: Shift asks for a signal at any moment, and the held levels and the stations
            // need a second or two of the band
            if (local_mox || n < 8 || W <= 0 || !forkSnapView(rx, out start, out width))
            {
                eng.Reset();
                if (_forkSnapDrawn[ri].Length != 0) _forkSnapDrawn[ri] = new ForkSnapEngine.Mark[0];
                _forkSnapLabels[ri] = 0;
                _forkSnapTagText[ri] = "";
                return;
            }
            ForkSnapMode m = forkSnapMode(rx);
            double t = m_dElapsedFrameStart * 0.001;
            eng.Update(dataCopy, n, fOffset, start, width / n, t, m);
            float noise;
            if (!eng.NoiseFloor(out noise) || !forkSnapFonts())
            {
                if (_forkSnapDrawn[ri].Length != 0) _forkSnapDrawn[ri] = new ForkSnapEngine.Mark[0];
                _forkSnapLabels[ri] = 0;
                _forkSnapTagText[ri] = "";
                return;
            }

            float sc = Math.Max(1f, HighDpi.Scale);
            int r = forkSnapRadiusCols();
            bool exact = ForkSnap.ShiftShown;
            Color colour = ForkSnap.Colour;
            SharpDX.Direct2D1.Brush ink = getDXBrushForColour(colour);
            float yTop = nVerticalShift, yBottom = nVerticalShift + H;
            float yMarks = yTop + (float)Math.Round(18f * sc);     // under the frequency scale's labels

            // ---- the mouse near a signal: where a click would tune
            bool lineOn = false;
            double lineTune = 0.0;
            float lineAbove = 0f;
            int cx = display_cursor_x, cy = display_cursor_y;
            bool mine = cx >= 0 && cx < W && cy >= 0 && (_rx2_enabled ? (cy > displayTargetHeight / 2) == (rx == 2) : rx == 1);
            if (m.Ssb) ForkSnapFine.WantVoices(rx, start, start + width);
            else if (exact && (mine || ForkSnap.Marks)) ForkSnapFine.Want(rx);
            if ((ForkSnap.On || exact) && mine && ink != null && !ForkSnap.AltShown && ForkSnap.ButtonsUp && ForkSnapClickTunes(rx, W, cx, cy, exact))
                lineOn = eng.SnapAt(start + (cx + 0.5) / W * width, r, m, exact, t, out lineTune, out lineAbove);

            // ---- the marks: the triangles first, then the labels, strongest signal first, each over its triangle, else
            // right / left of it, else lifted a line or two; dropped only when every place overlaps a label or a triangle
            int labels = 0;
            if (ForkSnap.Marks && ink != null)
            {
                List<ForkSnapEngine.Mark> marks = eng.BuildMarks(r, m, exact, t);
                _forkSnapDrawn[ri] = marks.ToArray();
                float tri = (float)Math.Round(4f * sc), lift = (float)Math.Round(3f * sc), gap = (float)Math.Round(2f * sc);
                List<float[]> placed = new List<float[]>();     // x, y, w, h, above, mark index
                List<SharpDX.RectangleF> boxes = new List<SharpDX.RectangleF>();
                List<string> texts = new List<string>();
                for (int k = 0; k < marks.Count; k++)
                {
                    ForkSnapEngine.Mark mk = marks[k];
                    float x = (float)Math.Round((mk.PosHz - start) / width * W);
                    if (x < 0 || x > W) continue;   // on the step it can lie just outside the view
                    string lbl = ForkSnap.MarkKHz(mk.TuneHz);
                    SizeF sz = measureStringDX2D(lbl, _forkSnapMarkFont);
                    float y = (float)Math.Round((grid_max - (noise + mk.AboveDb)) * dbmToPixel + nVerticalShift - lift);
                    // a signal that reaches the top: its mark stays under the frequency scale, on the signal's own line
                    float least = yMarks + tri + sz.Height + 1f;
                    bool onTrace = y < least;
                    y = Math.Max(least, Math.Min(yBottom, y));
                    for (int row = 0; row < (int)tri; row++)    // the triangle, its point at (x, y)
                        forkSnapFill(ink, x - row, y - 1 - row, 2 * row + 1, 1);
                    boxes.Add(new SharpDX.RectangleF(x - tri, y - tri, 2 * tri, tri));
                    // the mark the line stands on: its frequency is in the tag, and the line would cross its label
                    if (!(lineOn && Math.Abs(mk.TuneHz - lineTune) < 1.0))
                        placed.Add(new float[] { x, y, sz.Width, sz.Height, mk.AboveDb, texts.Count, onTrace ? 1f : 0f });
                    texts.Add(lbl);
                }
                if (ForkSnap.MarkFreqs)
                {
                    placed.Sort((a, b) => b[4].CompareTo(a[4]));
                    foreach (float[] p in placed)
                    {
                        float px = p[0], py = p[1], pw = p[2], ph = p[3];
                        float above = py - tri - ph - 1f, beside = py - tri - 0.5f * ph;
                        float[] over = { px - 0.5f * pw, above };                       // over the triangle
                        float[] right = { px + tri + gap, beside }, left = { px - tri - gap - pw, beside };
                        float[][] tries = p[6] > 0f
                            ? new float[][] { right, left, over }                       // the signal's line runs through "over"
                            : new float[][] { over, right, left,
                                              new float[] { px - 0.5f * pw, above - ph - gap },         // a line up
                                              new float[] { px - 0.5f * pw, above - 2f * (ph + gap) } };
                        foreach (float[] at in tries)
                        {
                            float rx0 = (float)Math.Round(at[0]), ry0 = (float)Math.Round(at[1]);
                            if (rx0 < 0 || rx0 + pw > W || ry0 < yMarks || ry0 + ph > yBottom) continue;
                            bool hit = false;
                            foreach (SharpDX.RectangleF b in boxes)
                                if (rx0 < b.Right + gap && b.Left < rx0 + pw + gap && ry0 < b.Bottom && b.Top < ry0 + ph) { hit = true; break; }
                            if (hit) continue;
                            drawStringDX2D(texts[(int)p[5]], _forkSnapMarkFont, ink, rx0, ry0);
                            boxes.Add(new SharpDX.RectangleF(rx0, ry0, pw, ph));
                            labels++;
                            break;
                        }
                    }
                }
            }
            else if (_forkSnapDrawn[ri].Length != 0)
            {
                _forkSnapDrawn[ri] = new ForkSnapEngine.Mark[0];
            }
            _forkSnapLabels[ri] = labels;

            // ---- the line: 2 px where a click tunes, and beside it the tag or the CLICK box, at the foot of the spectrum
            // (just over the waterfall), clear of the frequency scale
            string tagText = "";
            if (lineOn)
            {
                double tune = lineTune;
                float above = lineAbove;
                {
                    float lineW = Math.Max(1f, (float)Math.Round(sc)) * 2f;
                    float x0 = (float)Math.Round((tune - m.VfoOffsetHz - start) / width * W - 0.5f * lineW);
                    if (x0 + lineW > 0 && x0 < W)
                    {
                        forkSnapFill(ink, x0, yTop, lineW, H);
                        _forkSnapCursor[ri].Valid = true;
                        _forkSnapCursor[ri].X = x0;
                        _forkSnapCursor[ri].LineW = lineW;
                        _forkSnapCursor[ri].Frame = m_dElapsedFrameStart;

                        float gap = (float)Math.Round(4f * sc), foot = yBottom - (float)Math.Round(3f * sc);
                        float padX = (float)Math.Round(5f * sc), padY = (float)Math.Round(2f * sc);
                        if (ForkSnap.Target == 2)
                        {
                            // the frequency a click tunes: in the SNAP colour, or dark on a plate in that colour
                            tagText = ForkSnap.Dotted(tune);
                            SizeF sz = measureStringDX2D(tagText, _forkSnapTagFont);
                            if (!ForkSnap.Inverted) padX = padY = 0f;
                            float w = sz.Width + 2f * padX, h = sz.Height + 2f * padY;
                            float bx = x0 + lineW + gap, top = (float)Math.Round(Math.Max(yTop, foot - h));
                            if (bx + w > W) bx = x0 - gap - w;
                            bx = (float)Math.Round(bx);
                            Color solid = Color.FromArgb(255, colour);
                            SharpDX.Direct2D1.Brush text = getDXBrushForColour(ForkSnap.Inverted ? ForkSnap.TagText : solid);
                            if (ForkSnap.Inverted)
                            {
                                SharpDX.Direct2D1.RoundedRectangle rr = new SharpDX.Direct2D1.RoundedRectangle();
                                rr.Rect = new SharpDX.RectangleF(bx - 0.5f, top - 0.5f, w, h);
                                rr.RadiusX = rr.RadiusY = (float)Math.Round(3f * sc);
                                _d2dRenderTarget.FillRoundedRectangle(rr, getDXBrushForColour(solid));
                            }
                            drawStringDX2D(tagText, _forkSnapTagFont, text, bx + padX, top + padY);
                        }
                        else if (ForkSnap.Target == 1)
                        {
                            // "CLICK <freq> <mode> +NN dB" in a box: where a click tunes and how far the signal stands
                            // over the noise floor
                            tagText = "CLICK  " + ForkSnap.Dotted(tune) + " " + m.Name + "  +" + Math.Max(0f, above).ToString("0", CultureInfo.InvariantCulture) + " dB";
                            SizeF sz = measureStringDX2D(tagText, _forkSnapBoxFont);
                            float w = sz.Width + 2f * padX, h = sz.Height + 2f * padY;
                            float bx = x0 + lineW + gap, top = (float)Math.Round(Math.Max(yTop, foot - h));
                            if (bx + w > W) bx = x0 - gap - w;
                            bx = (float)Math.Round(bx);
                            Color dark = Color.FromArgb(225, colour.R * 12 / 100, colour.G * 12 / 100, colour.B * 12 / 100);
                            SharpDX.Direct2D1.RoundedRectangle rr = new SharpDX.Direct2D1.RoundedRectangle();
                            rr.Rect = new SharpDX.RectangleF(bx, top, w, h);
                            rr.RadiusX = rr.RadiusY = (float)Math.Round(3f * sc);
                            _d2dRenderTarget.FillRoundedRectangle(rr, getDXBrushForColour(dark));
                            _d2dRenderTarget.DrawRoundedRectangle(rr, ink, Math.Max(1f, (float)Math.Round(sc)));
                            drawStringDX2D(tagText, _forkSnapBoxFont, ink, bx + padX, top + padY);
                        }
                    }
                }
            }
            _forkSnapTagText[ri] = tagText;
        }

        // Called at the end of receiver rx's waterfall: the snapped line goes on through it
        private static void forkSnapWaterfall(int rx, int nVerticalShift, int W, int H)
        {
            int ri = rx == 2 ? 1 : 0;
            if (!_forkSnapCursor[ri].Valid || _forkSnapCursor[ri].Frame != m_dElapsedFrameStart) return;
            SharpDX.Direct2D1.Brush ink = getDXBrushForColour(ForkSnap.Colour);
            forkSnapFill(ink, _forkSnapCursor[ri].X, nVerticalShift, _forkSnapCursor[ri].LineW, H);
        }
    }

    // ------------------------------------------------------------------------------------------------ the console
    public partial class Console
    {
        // A left press at x on receiver rx's panadapter / waterfall that tunes to the mouse (freq, MHz): with SNAP on and a
        // signal near the mouse, that signal's frequency instead. Alt: the exact spot. (With Shift the press never comes
        // here over a signal: forkShiftDown below.)
        private double forkSnapClick(int rx, int x, bool fromMouse, double freq)
        {
            if (!fromMouse || !ForkSnap.On || _mox || ForkSnap.AltDown) return freq;
            double tune;
            float above;
            if (!Display.ForkSnapAtX(rx, x, pnlDisplay.Width, ForkSnap.ShiftDown, out tune, out above)) return freq;
            return Math.Round(tune * 1e-6, 6);
        }

        // Shift + click on a signal (as ArtSDR): the VFO on the signal's own centre, off the tune step, wherever the signal
        // is - inside the passband, on a filter edge, SNAP and CTUN on or off. Those presses start a drag in stock Thetis
        // (the filter, its edge, the VFO, the spectrum), and still do: the press is held, and let go within 3 px with Shift
        // still down it is the click; moved further, or let go without Shift, it goes on as if it had not been held.
        private MouseEventArgs _forkShiftPress;     // the press held, else null
        private int _forkShiftRx;
        private double _forkShiftHz;                // where the click would go, as found at the press
        private bool _forkShiftPass;                // that press on its way to the stock handler

        private bool forkShiftOnSignal(MouseEventArgs e, out int rx, out double tuneHz)
        {
            rx = rx2_enabled && e.Y > pnlDisplay.Height / 2 ? 2 : 1;
            tuneHz = 0.0;
            if (_forkShiftPass || _mox || !ForkSnap.ShiftDown || ForkSnap.AltDown) return false;
            DisplayMode d = Display.CurrentDisplayMode;
            if (d != DisplayMode.PANADAPTER && d != DisplayMode.WATERFALL && d != DisplayMode.PANAFALL && d != DisplayMode.PANASCOPE) return false;
            if (!Display.ForkSnapClickTunes(rx, pnlDisplay.Width, e.X, e.Y, true)) return false;
            float above;
            return Display.ForkSnapAtX(rx, e.X, pnlDisplay.Width, true, out tuneHz, out above);
        }

        // in pnlDisplay_MouseDown, once nothing else (a notch, the AGC lines, the dBm scale ...) took the press
        private bool forkShiftDown(MouseEventArgs e)
        {
            _forkShiftPress = null;
            if (!forkShiftOnSignal(e, out _forkShiftRx, out _forkShiftHz)) return false;
            bool usb;
            if (!Display.ForkSnapSsb(_forkShiftRx, out usb)) ForkSnapFine.Want(_forkShiftRx);
            _forkShiftPress = e;
            return true;
        }

        private void forkShiftPassOn(object sender)
        {
            MouseEventArgs press = _forkShiftPress;
            _forkShiftPress = null;
            _forkShiftPass = true;
            try { pnlDisplay_MouseDown(sender, press); }
            finally { _forkShiftPass = false; }
        }

        // first in pnlDisplay_MouseMove; true: the press is still held, the move is nobody's
        private bool forkShiftMove(object sender, MouseEventArgs e)
        {
            if (_forkShiftPress == null) return false;
            if ((e.Button & MouseButtons.Left) == 0) { _forkShiftPress = null; return false; }
            if (Math.Abs(e.X - _forkShiftPress.X) < HighDpi.Px(PAN_DRAG_THRESHOLD_PX) &&
                Math.Abs(e.Y - _forkShiftPress.Y) < HighDpi.Px(PAN_DRAG_THRESHOLD_PX)) return true;
            forkShiftPassOn(sender);
            return false;
        }

        // first in pnlDisplay_MouseUp; true: it was the Shift + click, done
        private bool forkShiftUp(object sender, MouseEventArgs e)
        {
            if (_forkShiftPress == null || e.Button != MouseButtons.Left) return false;
            if (!ForkSnap.ShiftDown) { forkShiftPassOn(sender); return false; }     // a plain click after all
            MouseEventArgs press = _forkShiftPress;
            _forkShiftPress = null;
            int rx = _forkShiftRx;
            bool usb;
            if (Display.ForkSnapSsb(rx, out usb)) ForkSnapFine.WaitVoice(rx, _forkShiftHz, usb, 150);
            else ForkSnapFine.WaitFresh(rx, 150);
            double tune;
            float above;
            if (!Display.ForkSnapAtX(rx, press.X, pnlDisplay.Width, true, out tune, out above)) tune = _forkShiftHz;
            double mhz = Math.Round(tune * 1e-6, 6);
            bool redCross = current_click_tune_mode == ClickTuneMode.VFOB;  // the VFO each click tune mode tunes, as stock
            if (rx2_enabled && redCross && (chkVFOSplit.Checked || chkEnableMultiRX.Checked)) VFOASubFreq = mhz;
            else if (rx2_enabled ? rx == 2 : redCross) VFOBFreq = mhz;
            else VFOAFreq = mhz;
            return true;
        }
    }

    // ------------------------------------------------------------------------------------------------ Setup
    public partial class Setup
    {
        private CheckBox forkSnapCheck(Control parent, string name, string text, int x, int y, bool on)
        {
            CheckBox c = new CheckBox();
            c.Name = name;
            c.Text = text;
            c.AutoSize = false;
            c.Size = new Size(HighDpi.Px(420), HighDpi.Px(20));
            c.Location = new Point(HighDpi.Px(x), HighDpi.Px(y));
            c.Checked = on;
            parent.Controls.Add(c);
            return c;
        }

        // Jull1ano fork: Setup > Appearance > Snap: SNAP and its marks
        private void addForkSnapTab()
        {
            if (tcAppearance == null) return;
            TabPage tp = new TabPage("Snap");
            tp.Name = "tpForkSnap";
            tp.BackColor = SystemColors.Control;
            tp.Padding = new Padding(3);

            GroupBox grp = new GroupBox();
            grp.Name = "grpForkSnap";
            grp.Text = "Snap to signals (as ArtSDR)";
            grp.Location = new Point(HighDpi.Px(8), HighDpi.Px(8));
            grp.Size = new Size(HighDpi.Px(700), HighDpi.Px(190));

            CheckBox chkOn = forkSnapCheck(grp, "chkForkSnapOn", "Snap: a click goes to the signal near the mouse", 12, 22, ForkSnap.On);
            CheckBox chkMarks = forkSnapCheck(grp, "chkForkSnapMarks", "Mark the signals found", 12, 48, ForkSnap.Marks);
            CheckBox chkFreqs = forkSnapCheck(grp, "chkForkSnapMarkFreqs", "Show their frequencies", 32, 72, ForkSnap.MarkFreqs);
            forkNnrLabel(grp, "Show where a click will tune:", 12, 100, 190);
            ComboBox cmb = new ComboBox();
            cmb.Name = "comboForkSnapTarget";
            cmb.DropDownStyle = ComboBoxStyle.DropDownList;
            cmb.Items.AddRange(new object[] { "The line only", "The line and a CLICK box", "The line and the frequency" });
            cmb.Location = new Point(HighDpi.Px(204), HighDpi.Px(98));
            cmb.Width = HighDpi.Px(228);
            cmb.SelectedIndex = Math.Max(0, Math.Min(2, ForkSnap.Target));
            grp.Controls.Add(cmb);
            CheckBox chkInv = forkSnapCheck(grp, "chkForkSnapInverted", "The frequency on a plate in that colour", 32, 126, ForkSnap.Inverted);
            forkNnrLabel(grp, "Colour:", 12, 156, 60);
            ColorButton clr = new ColorButton();
            clr.Name = "clrbtnForkSnap";
            clr.Size = new Size(HighDpi.Px(40), HighDpi.Px(23));
            clr.Location = new Point(HighDpi.Px(76), HighDpi.Px(154));
            clr.Color = Color.FromArgb(255, ForkSnap.Colour);
            grp.Controls.Add(clr);
            ButtonTS btnDef = new ButtonTS();
            btnDef.Name = "btnForkSnapColourDefault";
            btnDef.Text = "Default";
            btnDef.Size = new Size(HighDpi.Px(80), HighDpi.Px(24));
            btnDef.Location = new Point(HighDpi.Px(124), HighDpi.Px(153));
            grp.Controls.Add(btnDef);

            Action enable = () =>
            {
                chkFreqs.Enabled = chkMarks.Checked;    // the marks show with SNAP off too
                cmb.Enabled = chkOn.Checked;
                chkInv.Enabled = chkOn.Checked && cmb.SelectedIndex == 2;
            };
            bool loading = false;
            EventHandler apply = (s, e) =>
            {
                if (loading) return;
                ForkSnap.On = chkOn.Checked;
                ForkSnap.Marks = chkMarks.Checked;
                ForkSnap.MarkFreqs = chkFreqs.Checked;
                if (cmb.SelectedIndex >= 0) ForkSnap.Target = cmb.SelectedIndex;
                ForkSnap.Inverted = chkInv.Checked;
                ForkSnap.Colour = Color.FromArgb(ForkSnap.DefaultColour.A, clr.Color);
                ForkSnap.Save();
                enable();
                ForkSnap.RaiseChanged();
            };
            ForkSnap.Changed += () =>   // the console's SNAP / MARKS buttons
            {
                if (IsDisposed || (chkOn.Checked == ForkSnap.On && chkMarks.Checked == ForkSnap.Marks)) return;
                loading = true;
                chkOn.Checked = ForkSnap.On;
                chkMarks.Checked = ForkSnap.Marks;
                loading = false;
                enable();
            };
            chkOn.CheckedChanged += apply;
            chkMarks.CheckedChanged += apply;
            chkFreqs.CheckedChanged += apply;
            chkInv.CheckedChanged += apply;
            cmb.SelectedIndexChanged += apply;
            clr.Changed += apply;
            btnDef.Click += (s, e) => clr.Color = Color.FromArgb(255, ForkSnap.DefaultColour);
            enable();
            toolTip1.SetToolTip(chkOn, "A click on the panadapter or the waterfall tunes to the signal within 8 px of the mouse, not to the exact pixel.\r\n" +
                "Shift + click: the signal's own centre, off the tune step (with Snap off too). Alt + click: the exact spot, no snap.");
            toolTip1.SetToolTip(chkMarks, "A small triangle over each signal found (the strongest 40 in view)");
            toolTip1.SetToolTip(chkFreqs, "Over each triangle the frequency a click on it tunes, in kHz");
            toolTip1.SetToolTip(cmb, "With the mouse near a signal a line shows where a click will tune. Beside it, at the foot of the spectrum: nothing,\r\n" +
                "a box with the frequency, the mode and how far the signal stands over the noise, or the frequency alone.");
            toolTip1.SetToolTip(clr, "The colour of the marks, the line and the frequency");
            tp.Controls.Add(grp);

            GroupBox how = new GroupBox();
            how.Name = "grpForkSnapHow";
            how.Text = "How it works";
            how.Location = new Point(HighDpi.Px(8), HighDpi.Px(206));
            how.Size = new Size(HighDpi.Px(700), HighDpi.Px(166));
            forkNnrLabel(how, "AM, SAM, DSB, FM: the strongest signal within 8 px of the mouse that stands 10 dB or more over the noise floor; " +
                "the VFO goes to its middle, on the tune step.\r\n" +
                "USB, LSB: the voice the mouse is in; the VFO goes to its carrier, beside the voice (on the tune step from 500 Hz to 1 kHz, " +
                "else on 500 Hz). A carrier alone is no station. With Shift: the carrier as the voice's pitch tells it, to 10 Hz, after a few seconds of speech.\r\n" +
                "CW, DIGL, DIGU: the peak, on the tune step up to 100 Hz, else on 10 Hz.\r\n" +
                "Shift + click: the signal's own centre (AM: the carrier) to 10 Hz, off the step - with Snap off too, and inside " +
                "the passband. The next wheel notch goes back onto the step. Alt + click: the exact spot.\r\n" +
                "A click tunes to the mouse with CTUN on (or with click tune on); inside the passband a click moves nothing, as before.",
                12, 20, 676, 140);
            tp.Controls.Add(how);
            tcAppearance.TabPages.Add(tp);
        }
    }
}
