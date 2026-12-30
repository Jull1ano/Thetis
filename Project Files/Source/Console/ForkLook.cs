/*  ForkLook.cs - Jull1ano fork of Thetis

    The SDRuno look of ArtSDR (AltSDR), for the skin "ThetisART" and for any other:

    - ForkSdruno: the gradient (black, deep blue, violet, magenta, orange, white) and how a level becomes a colour, as
      ArtSDR's Palettes.cpp and SpectrumRenderer.cpp do it: by the level over the noise floor, on the spectrum and on the
      waterfall. The noise is deep blue on every band and at every dBm scale, signals go to violet, magenta and orange.
    - Display (partial): the spectrum's fill brush and the waterfall's "SDRuno" palette (ColorScheme.SDRuno).
    - Setup (partial): Appearance > RX Display > "SDRuno look (as ArtSDR)", and the spectrum colours a skin brings along
      (<ForkTheme><Colours> in its xml). Such a skin has its own set of the colours listed in ForkLookNames: choosing it
      puts them into Setup's controls, choosing another skin puts back what was there before. What the user changes while
      it is on is kept for that skin (fork_skin_colours.txt). Skins without <Colours> share one set, as always.
*/

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;
using SharpDX;
using SharpDX.Direct2D1;
using Color = System.Drawing.Color;
using Point = System.Drawing.Point;
using Rectangle = System.Drawing.Rectangle;

namespace Thetis
{
    public static class ForkSdruno
    {
        // ArtSDR's gradient "SDRuno" (the stops of SDRuno's Spectran Ext palette, at their places in it)
        private static readonly int[] _pos = { 0, 28, 85, 142, 213, 255 };
        private static readonly int[] _rgb = { 0x000002, 0x02004E, 0x4D00CC, 0xCF156A, 0xFAA200, 0xFFFFFF };

        // ArtSDR's values
        public const float DefaultShift = -13f;     // spectrum: Shift, % of its range
        public const float DefaultWfShift = 15f;    // waterfall: Shift, % of its range
        public const float DefaultWfRange = 49f;    // waterfall: dB from the first colour to the last
        private const float MarginDb = 10f;         // the noise floor stands this far over the waterfall's first colour
        private const float Black = 0.0075f;        // spectrum: Black 3 % at 25 %: the lowest pixels fade to black
        // ArtSDR colours the fill by the height on its display, whose scale keeps the noise low: the noise floor at 10 % of
        // the height, 88 dB from bottom to top. Thetis' dBm scale is the user's, so the fill goes by the level instead
        private const float NoiseAt = 0.10f, RangeDb = 88f;

        public static volatile bool Fill = false;   // the fill under the spectrum line in this gradient
        public static volatile float Shift = DefaultShift;
        public static volatile float WfShift = DefaultWfShift;
        public static volatile float WfRangeDb = DefaultWfRange;

        // the gradient at s (0 .. 1), each channel 0 .. 255
        public static void At(float s, out float r, out float g, out float b)
        {
            float p = Math.Max(0f, Math.Min(1f, s)) * 255f;
            int i = 0;
            while (i < _pos.Length - 2 && p >= _pos[i + 1]) i++;
            float f = Math.Max(0f, Math.Min(1f, (p - _pos[i]) / (_pos[i + 1] - _pos[i])));
            int a = _rgb[i], c = _rgb[i + 1];
            r = lerp((a >> 16) & 255, (c >> 16) & 255, f);
            g = lerp((a >> 8) & 255, (c >> 8) & 255, f);
            b = lerp(a & 255, c & 255, f);
        }
        private static float lerp(int a, int b, float f) { return a + (b - a) * f; }

        // the spectrum's fill at height h of the panadapter (0 bottom .. 1 top); the noise floor stands at height noise
        // (less than 0: under the display), the scale is range dB high
        public static Color FillAt(float h, int alpha, float noise, float range)
        {
            float r, g, b;
            float t = h >= noise ? NoiseAt + (h - noise) * range / RangeDb : NoiseAt * h / noise;
            At(t - Shift / 100f, out r, out g, out b);
            float k = 1f - (float)Math.Exp(-h / (1.5f * Black));
            return Color.FromArgb(alpha, (int)(r * k + 0.5f), (int)(g * k + 0.5f), (int)(b * k + 0.5f));
        }

        // heights for the brush (and one at the noise floor): evenly, closer together where the lowest pixels fade to black
        public static readonly float[] FillStops = fillStops();
        private static float[] fillStops()
        {
            List<float> t = new List<float> { 0f, 0.003f, 0.006f, 0.01f, 0.02f, 0.03f, 0.045f };
            for (int i = 4; i <= 64; i++) t.Add(i / 64f);
            return t.ToArray();
        }

        // the waterfall's colours for k = 0 .. 1 over its range, in WF_COLOURS steps (0xRRGGBB); made again when Shift changes
        public const int WF_COLOURS = 1024;
        private static int[] _wf;
        private static float _wfFor = float.NaN;
        public static int[] WaterfallColours()
        {
            float shift = WfShift;
            int[] c = _wf;
            if (c != null && _wfFor == shift) return c;
            c = new int[WF_COLOURS];
            for (int i = 0; i < WF_COLOURS; i++)
            {
                float r, g, b;
                At(i / (WF_COLOURS - 1f) - shift / 100f, out r, out g, out b);
                c[i] = ((int)(r + 0.5f) << 16) | ((int)(g + 0.5f) << 8) | (int)(b + 0.5f);
            }
            _wf = c;
            _wfFor = shift;
            return c;
        }

        // the noise floor of one waterfall row, as ArtSDR's: the level a fifth of the columns are under (dBm); NaN: no data
        private const int BINS = 520;               // 0.5 dB each from -220 dBm
        public static float RowFloor(float[] v, int n, int[] hist)
        {
            Array.Clear(hist, 0, BINS);
            int count = 0;
            for (int i = 0; i < n; i++)
            {
                float x = v[i];
                if (!(x > -195f) || x > 39f) continue;      // columns without data (-200)
                hist[(int)((x + 220f) * 2f)]++;
                count++;
            }
            if (count < 50) return float.NaN;
            float want = count * 0.2f, sum = 0f;
            for (int k = 0; k < BINS; k++)
            {
                if (sum + hist[k] >= want) return -220f + (k + (want - sum) / Math.Max(1, hist[k])) * 0.5f;
                sum += hist[k];
            }
            return float.NaN;
        }
        public static int[] NewHistogram() { return new int[BINS]; }

        // the waterfall's first colour for a noise floor
        public static float WfBottom(float floorDbm) { return floorDbm - MarginDb; }
    }

    // ------------------------------------------------------------------------------------------------ the display
    partial class Display
    {
        private static readonly float[] _forkWfFloor = { float.NaN, float.NaN }, _forkFillFloor = { float.NaN, float.NaN };
        private static readonly int[] _forkWfHist = ForkSdruno.NewHistogram();
        public static float ForkWaterfallFloor(int rx) { return _forkWfFloor[rx == 2 ? 1 : 0]; }

        private static string forkSdrunoKey(int alpha, float noise, int range)
        {
            return ForkSdruno.Fill ? "sdruno " + ForkSdruno.Shift.ToString("R", CultureInfo.InvariantCulture) + " " + alpha + " " +
                noise.ToString("R", CultureInfo.InvariantCulture) + " " + range : "";
        }

        // where the noise floor of the drawn spectrum stands, as a part of the height; smoothed, in steps of 0.25 dB (no
        // colour step to see, and no new brush for every frame)
        private static float forkSdrunoNoise(int ri, float[] data, int n, float offset, int grid_max, int grid_min)
        {
            float now = ForkSdruno.RowFloor(data, n, _forkWfHist) + offset, was = _forkFillFloor[ri];
            if (!float.IsNaN(now))
                _forkFillFloor[ri] = float.IsNaN(was) || float.IsInfinity(was) ? now : was + (now - was) * (Math.Abs(now - was) > 6f ? 0.3f : 0.05f);
            float floor = float.IsNaN(_forkFillFloor[ri]) ? grid_min + 9f : _forkFillFloor[ri];
            return (float)Math.Round((floor - grid_min) * 4f) * 0.25f / Math.Max(1, grid_max - grid_min);
        }

        // the VFO line where the fill covers it: over the fill, as in ArtSDR (the grid with the line is drawn before the fill)
        private static void forkSdrunoZeroLine(int x, float[] data, int n, float offset, int W, int H, int nVerticalShift, int grid_max, float dbmToPixel)
        {
            if (!ForkSdruno.Fill || m_bUseLinearGradient || x < 0 || x >= W || n < 1) return;
            float y = (grid_max - (data[Math.Min(n - 1, x / Math.Max(1, m_nDecimation))] + offset)) * dbmToPixel;
            if (y >= H) return;
            forkVfoLine(m_bDX2_grid_zero_pen, _forkVfoLineX, nVerticalShift + Math.Max(0f, y), nVerticalShift + H);
        }

        // The VFO line (RX1, RX2 and TX; the panadapter and, when shown there, the waterfall) at x: 1 px wide at 100 %, 2 px
        // at 200 %, on whole pixels - as ArtSDR's. Stock: twice that, soft on both sides.
        private static float _forkVfoLineX;     // of the panadapter being drawn, for the piece over the SDRuno fill
        private static void forkVfoLine(SharpDX.Direct2D1.Brush b, float x, float y0, float y1)
        {
            float w = Math.Max(1f, (float)Math.Round(HighDpi.Scale));
            forkSnapFill(b, (float)Math.Round(x - 0.5f * w), y0, w, y1 - y0);
        }

        // the fill brush: ForkSdruno's colours from the panadapter's bottom to its top
        private static SharpDX.Direct2D1.LinearGradientBrush forkSdrunoFill(int top, int bottom, int alpha, float noise, int range)
        {
            List<float> at = new List<float>(ForkSdruno.FillStops);
            if (noise > 0f && noise < 1f) { at.Add(noise); at.Sort(); }
            GradientStop[] stops = new GradientStop[at.Count];
            for (int i = 0; i < at.Count; i++)
                stops[i] = new GradientStop() { Color = convertColour(ForkSdruno.FillAt(at[i], alpha, noise, range)), Position = at[i] };
            using (GradientStopCollection coll = new GradientStopCollection(_d2dRenderTarget, stops))
            {
                return new SharpDX.Direct2D1.LinearGradientBrush(_d2dRenderTarget, new SharpDX.Direct2D1.LinearGradientBrushProperties()
                {
                    StartPoint = new Vector2(0, bottom),
                    EndPoint = new Vector2(0, top)
                }, coll);
            }
        }

        // One waterfall row in the SDRuno palette. With the waterfall AGC on (and not transmitting) the levels follow the
        // noise floor: the same look on every band and at every dBm scale. With it off, or on TX, the Low / High levels.
        private static float forkSdrunoRow(int rx, bool local_mox, float[] wf, float[] raw, float offset, int n, byte[] row, int pixelSize, byte alpha, float low, float high)
        {
            int ri = rx == 2 ? 1 : 0;
            if (!local_mox && (rx == 1 ? rx1_waterfall_agc : rx2_waterfall_agc))
            {
                float now = ForkSdruno.RowFloor(wf, n, _forkWfHist), was = _forkWfFloor[ri];
                if (!float.IsNaN(now))
                    _forkWfFloor[ri] = float.IsNaN(was) ? now : was + (now - was) * (Math.Abs(now - was) > 12f ? 0.5f : 0.2f);
                if (!float.IsNaN(_forkWfFloor[ri]))
                {
                    low = ForkSdruno.WfBottom(_forkWfFloor[ri]) - (rx == 1 ? m_fWaterfallAGCOffsetRX1 : m_fWaterfallAGCOffsetRX2);
                    high = low + ForkSdruno.WfRangeDb;
                }
            }
            int[] colours = ForkSdruno.WaterfallColours();
            float k = (ForkSdruno.WF_COLOURS - 1) / Math.Max(1f, high - low), minimum = 200f;
            for (int i = 0; i < n; i++)
            {
                float at = (wf[i] - low) * k;
                int c = colours[at > 0f ? (at < ForkSdruno.WF_COLOURS - 1 ? (int)(at + 0.5f) : ForkSdruno.WF_COLOURS - 1) : 0];
                int p = i * m_nDecimation * pixelSize;
                row[p] = (byte)c;
                row[p + 1] = (byte)(c >> 8);
                row[p + 2] = (byte)(c >> 16);
                row[p + 3] = alpha;
                float un = raw[i] + offset;     // Thetis' own waterfall AGC goes on from the not notched data
                if (un < minimum) minimum = un;
            }
            return minimum;
        }
    }

    // ------------------------------------------------------------------------------------------------ the skins' colours
    public static class ForkSkinColours
    {
        // the only controls a skin may set; the alpha sliders before their colours (a slider set by the program tells nobody,
        // the colour's change then takes it along)
        public static readonly string[] Names =
        {
            "tbBackgroundAlpha", "clrbtnBackground", "tbGridCourseAlpha", "clrbtnGrid", "tbGridFineAlpha", "clrbtnGridFine",
            "tbHGridColorAlpha", "clrbtnHGridColor", "clrbtnZeroLine", "clrbtnText", "tbRX1FilterAlpha", "clrbtnFilter",
            "tbActiveSpectralPeakAlpha", "clrbtnActiveSpectralPeak", "tbDataLineAlpha", "clrbtnDataLine", "tbDataFillAlpha", "clrbtnDataFill",
            "chkPanadpatorGradient", "chkForkFillGradient", "chkForkLineGradient",
            "udForkSdrunoShift", "udForkSdrunoWfShift", "udForkSdrunoWfRange", "chkForkSdrunoFill",
            "comboColorPalette", "comboRX2ColorPalette", "comboColorPalette_tx", "clrbtnForkSnap"
        };

        // fork_skin_colours.txt: skin <tab> control <tab> value; the skin "" is the set all skins without own colours share
        public static Dictionary<string, Dictionary<string, string>> Load(string file)
        {
            Dictionary<string, Dictionary<string, string>> all = new Dictionary<string, Dictionary<string, string>>();
            try
            {
                if (System.IO.File.Exists(file))
                    foreach (string line in System.IO.File.ReadAllLines(file))
                    {
                        string[] p = line.Split('\t');
                        if (p.Length != 3) continue;
                        if (!all.ContainsKey(p[0])) all[p[0]] = new Dictionary<string, string>();
                        if (Array.IndexOf(Names, p[1]) >= 0) all[p[0]][p[1]] = p[2];
                    }
            }
            catch (Exception ex) { HighDpi.Log("skin colours: " + ex.Message); }
            return all;
        }

        public static void Save(string file, Dictionary<string, Dictionary<string, string>> all)
        {
            try
            {
                System.Text.StringBuilder sb = new System.Text.StringBuilder();
                foreach (KeyValuePair<string, Dictionary<string, string>> s in all)
                    foreach (KeyValuePair<string, string> v in s.Value)
                        sb.Append(s.Key).Append('\t').Append(v.Key).Append('\t').Append(v.Value).Append("\r\n");
                System.IO.File.WriteAllText(file, sb.ToString());
            }
            catch (Exception ex) { HighDpi.Log("skin colours: " + ex.Message); }
        }

        // a control's value as the database writes it
        public static string Read(Control c)
        {
            CultureInfo ci = CultureInfo.InvariantCulture;
            if (c is ColorButton b) return b.Color.R + "." + b.Color.G + "." + b.Color.B + "." + b.Color.A;
            if (c is CheckBox k) return k.Checked.ToString(ci);
            if (c is TrackBar t) return t.Value.ToString(ci);
            if (c is NumericUpDown n) return n.Value.ToString(ci);
            if (c is ComboBox m) return m.Text;
            return null;
        }

        public static void Write(Control c, string v)
        {
            CultureInfo ci = CultureInfo.InvariantCulture;
            int i;
            decimal d;
            bool on;
            if (c is ColorButton b)
            {
                string[] p = v.Split('.');
                int r, g, l, a;
                if (p.Length == 4 && int.TryParse(p[0], out r) && int.TryParse(p[1], out g) && int.TryParse(p[2], out l) && int.TryParse(p[3], out a))
                {
                    b.Color = Color.FromArgb(a & 255, r & 255, g & 255, l & 255);
                    b.Automatic = "";
                }
            }
            else if (c is CheckBox k) { if (bool.TryParse(v, out on)) k.Checked = on; }
            else if (c is TrackBar t) { if (int.TryParse(v, NumberStyles.Integer, ci, out i)) t.Value = Math.Max(t.Minimum, Math.Min(t.Maximum, i)); }
            else if (c is NumericUpDown n) { if (decimal.TryParse(v, NumberStyles.Number, ci, out d)) n.Value = Math.Max(n.Minimum, Math.Min(n.Maximum, d)); }
            else if (c is ComboBox m) { if (m.Items.Contains(v)) m.Text = v; }
        }
    }

    // ------------------------------------------------------------------------------------------------ Setup
    public partial class Setup
    {
        // the skin whose own colours are in the controls now, "" the shared set. A hidden box, so that the database keeps it
        // together with the colours: they always belong to each other, also after a crash or Cancel
        private TextBoxTS _forkLookSkin;
        private ButtonTS _btnForkLookReset;

        // Appearance > RX Display > "SDRuno look (as ArtSDR)", under Gradients (fork)
        private void addForkSdrunoOptions()
        {
            Control[] f = Controls.Find("grpForkFillGradient", true);
            if (f.Length == 0) return;
            Control anchor = f[0];
            foreach (ComboBox cb in new ComboBox[] { comboColorPalette, comboRX2ColorPalette, comboColorPalette_tx })
                if (!cb.Items.Contains("SDRuno")) cb.Items.Add("SDRuno");

            GroupBox grp = new GroupBox();
            grp.Name = "grpForkSdruno";
            grp.Text = "SDRuno look (as ArtSDR)";
            grp.Location = new Point(anchor.Left, anchor.Bottom + HighDpi.Px(4));
            grp.Size = new Size(anchor.Width, HighDpi.Px(69));

            CheckBoxTS chk = new CheckBoxTS();
            chk.Name = "chkForkSdrunoFill";
            chk.Text = "Spectrum fill";
            chk.AutoSize = false;
            chk.Size = new Size(HighDpi.Px(110), HighDpi.Px(20));
            chk.Location = new Point(HighDpi.Px(8), HighDpi.Px(18));
            chk.Checked = ForkSdruno.Fill;
            grp.Controls.Add(chk);
            forkNnrLabel(grp, "Shift:", 142, 19, 34);
            NumericUpDownTS shift = forkSdrunoBox(grp, "udForkSdrunoShift", 176, 18, -100, 100, ForkSdruno.Shift);
            forkNnrLabel(grp, "%", 228, 19, 18);
            forkNnrLabel(grp, "Waterfall SDRuno:", 8, 43, 130);
            forkNnrLabel(grp, "Shift:", 142, 43, 34);
            NumericUpDownTS wfShift = forkSdrunoBox(grp, "udForkSdrunoWfShift", 176, 42, -100, 100, ForkSdruno.WfShift);
            forkNnrLabel(grp, "%", 228, 43, 18);
            forkNnrLabel(grp, "Range:", 256, 43, 42);
            NumericUpDownTS wfRange = forkSdrunoBox(grp, "udForkSdrunoWfRange", 300, 42, 20, 120, ForkSdruno.WfRangeDb);
            forkNnrLabel(grp, "dB", 352, 43, 24);

            ButtonTS reset = new ButtonTS();
            reset.Name = "btnForkLookReset";
            reset.Text = "Skin's own colours";
            reset.Size = new Size(HighDpi.Px(124), HighDpi.Px(24));
            reset.Location = new Point(HighDpi.Px(256), HighDpi.Px(15));
            reset.Click += (s, e) => forkResetSkinColours();
            grp.Controls.Add(reset);
            _btnForkLookReset = reset;

            _forkLookSkin = new TextBoxTS();
            _forkLookSkin.Name = "txtForkLookSkin";
            _forkLookSkin.Visible = false;
            _forkLookSkin.TabStop = false;
            grp.Controls.Add(_forkLookSkin);

            EventHandler apply = (s, e) =>
            {
                ForkSdruno.Shift = (float)shift.Value;
                ForkSdruno.WfShift = (float)wfShift.Value;
                ForkSdruno.WfRangeDb = (float)wfRange.Value;
                ForkSdruno.Fill = chk.Checked;
            };
            chk.CheckedChanged += apply;
            shift.ValueChanged += apply;
            wfShift.ValueChanged += apply;
            wfRange.ValueChanged += apply;

            toolTip1.SetToolTip(chk, "The fill under the spectrum line in ArtSDR's SDRuno colours: the noise deep blue, signals violet, magenta, orange with\r\n" +
                "their level over the noise floor, whatever the dBm scale shows; with the Data Fill alpha. Wins over the two-colour\r\n" +
                "fill; the Gradients tab's own gradient wins over both.");
            toolTip1.SetToolTip(shift, "Moves the colours down (less than 0: weaker signals reach magenta) or up, in % of the range. -13: as in ArtSDR.");
            toolTip1.SetToolTip(wfShift, "Waterfall palette SDRuno (Setup > Display > RX1 / RX2 > Waterfall > Palette): higher = darker noise, less than 0 = bluer noise.\r\n" +
                "15: as in ArtSDR.");
            toolTip1.SetToolTip(wfRange, "Waterfall palette SDRuno with the waterfall's AGC on: the dB from its first colour to its last. The levels follow the\r\n" +
                "noise floor, whatever the dBm scale shows; smaller = weaker signals reach magenta. 49: as in ArtSDR.\r\n" +
                "With the AGC off the palette goes from the Low to the High level.");
            toolTip1.SetToolTip(reset, "The spectrum and waterfall colours of the skin that is on, as it came (for a skin with its own colours, as ThetisART)");
            toolTip1.SetToolTip(comboAppSkin, "ThetisART has its own spectrum and waterfall colours: choosing it puts them into RX Display, choosing another\r\n" +
                "skin puts yours back. What you change while it is on is kept for it.");
            anchor.Parent.Controls.Add(grp);
        }

        private NumericUpDownTS forkSdrunoBox(Control parent, string name, int x, int y, int min, int max, float value)
        {
            NumericUpDownTS n = new NumericUpDownTS();
            n.Name = name;
            n.Minimum = min;
            n.Maximum = max;
            n.Value = Math.Max(min, Math.Min(max, (decimal)Math.Round(value)));
            n.Location = new Point(HighDpi.Px(x), HighDpi.Px(y));
            n.Size = new Size(HighDpi.Px(50), HighDpi.Px(20));
            parent.Controls.Add(n);
            return n;
        }

        private string forkSkinColoursFile()
        {
            return System.IO.Path.Combine(console != null && !string.IsNullOrEmpty(console.AppDataPath) ? console.AppDataPath : Console.ForkDefaultDataPath(), "fork_skin_colours.txt");
        }

        private Dictionary<string, Control> forkLookControls()
        {
            Dictionary<string, Control> d = new Dictionary<string, Control>();
            foreach (string n in ForkSkinColours.Names)
            {
                Control[] f = Controls.Find(n, true);
                if (f.Length > 0) d[n] = f[0];
                else HighDpi.Log("skin colours: no control " + n);
            }
            return d;
        }

        // after a skin is put on (its xml is in ForkTheme): the colours that go with it into the controls
        private void forkSkinColours(string skin)
        {
            if (_forkLookSkin == null) return;
            if (_btnForkLookReset != null) _btnForkLookReset.Enabled = ForkTheme.Colours.Count > 0;
            if (_gettingOptions) return;    // Cancel: the database puts them back itself (forkAfterCancel)
            string from = _forkLookSkin.Text, to = ForkTheme.Colours.Count > 0 ? skin : "";
            if (from == to) return;

            Dictionary<string, Control> ctl = forkLookControls();
            string file = forkSkinColoursFile();
            Dictionary<string, Dictionary<string, string>> all = ForkSkinColours.Load(file);
            Dictionary<string, string> now = new Dictionary<string, string>();
            foreach (KeyValuePair<string, Control> c in ctl) now[c.Key] = ForkSkinColours.Read(c.Value);
            all[from] = now;
            ForkSkinColours.Save(file, all);

            Dictionary<string, string> want = new Dictionary<string, string>();
            if (to != "")
                foreach (KeyValuePair<string, string> v in ForkTheme.Colours) want[v.Key] = v.Value;            // as it came
            Dictionary<string, string> kept;
            if (all.TryGetValue(to, out kept))
                foreach (KeyValuePair<string, string> v in kept) want[v.Key] = v.Value;                         // as the user left it
            else if (to == "")
            {
                want["chkForkSdrunoFill"] = "False";    // no shared set kept (the file is gone): at least the SDRuno look off
                want["comboColorPalette"] = want["comboRX2ColorPalette"] = want["comboColorPalette_tx"] = "Enhanced";
            }
            forkWriteColours(ctl, want);
            _forkLookSkin.Text = to;
            HighDpi.Log("skin colours: \"" + from + "\" kept, \"" + to + "\" on (" + want.Count + " values" + (kept != null ? ", as left" : "") + ")");
        }

        private static void forkWriteColours(Dictionary<string, Control> ctl, Dictionary<string, string> want)
        {
            foreach (string n in ForkSkinColours.Names)
            {
                Control c;
                string v;
                if (ctl.TryGetValue(n, out c) && want.TryGetValue(n, out v)) ForkSkinColours.Write(c, v);
            }
        }

        private void forkResetSkinColours()
        {
            if (ForkTheme.Colours.Count == 0) return;
            forkWriteColours(forkLookControls(), ForkTheme.Colours);
        }

        // Cancel took the skin change back: the database restored the colours it knows. The two plain check boxes are not in
        // it, and an alpha slider it moved told nobody: the colours say it again
        private void forkAfterCancel()
        {
            if (_forkLookSkin == null) return;
            Dictionary<string, Control> ctl = forkLookControls();
            Dictionary<string, string> kept, two = new Dictionary<string, string>();
            if (ForkSkinColours.Load(forkSkinColoursFile()).TryGetValue(_forkLookSkin.Text, out kept))
                foreach (string n in new string[] { "chkForkFillGradient", "chkForkLineGradient" })
                    if (kept.ContainsKey(n)) two[n] = kept[n];
            forkWriteColours(ctl, two);
            foreach (KeyValuePair<string, Control> c in ctl)
                if (c.Value is ColorButton b) b.Color = b.Color;
        }

        // Appearance > Snap, from the console's SNAP / MARKS buttons (right click)
        public void ShowForkSnapTab()
        {
            Show();
            Focus();
            WindowState = FormWindowState.Normal;
            TabSetup.SelectedTab = tpAppearance;
            Control[] f = Controls.Find("tpForkSnap", true);
            if (f.Length > 0) tcAppearance.SelectedTab = (TabPage)f[0];
        }
    }

    // ------------------------------------------------------------------------------------------------ the console's buttons
    public partial class Console
    {
        private CheckBox _chkForkSnap, _chkForkMarks;

        // SNAP right of CTUN (a click snaps with CTUN on), MARKS in the free row under it: the same as Setup > Appearance > Snap
        private void forkCreateSnapButtons()
        {
            int pitch = chkFWCATU.Top - chkDisplayAVG.Top;
            _chkForkSnap = forkSnapButton("chkForkSnap", "SNAP", new Rectangle(chkDisplayPeak.Left, chkFWCATU.Top, chkDisplayPeak.Width, chkFWCATU.Height),
                "SNAP on / off: a click goes to the signal near the mouse (a right click opens its settings)",
                () => ForkSnap.On = !ForkSnap.On);
            _chkForkMarks = forkSnapButton("chkForkMarks", "Marks", new Rectangle(chkFWCATU.Left, chkFWCATU.Top + pitch, chkFWCATU.Width, chkFWCATU.Height),
                "Marks on / off: a mark with the frequency over every signal found (a right click opens its settings)",
                () => ForkSnap.Marks = !ForkSnap.Marks);
            ForkSnap.Changed += forkSyncSnapButtons;
            forkSyncSnapButtons();
        }

        private CheckBox forkSnapButton(string name, string text, Rectangle at, string tip, Action flip)
        {
            CheckBox b = new CheckBox();    // not a CheckBoxTS: the database would keep its state beside fork_snap.txt
            b.Name = name;
            b.Text = text;
            b.Appearance = chkFWCATU.Appearance;
            b.FlatStyle = chkFWCATU.FlatStyle;
            b.TextAlign = chkFWCATU.TextAlign;
            b.AutoCheck = false;
            b.TabStop = false;
            b.Bounds = at;
            b.Click += (s, e) => { flip(); ForkSnap.Save(); ForkSnap.RaiseChanged(); };
            b.MouseDown += (s, e) => { if (IsRightButton(e) && !IsSetupFormNull) SetupForm.ShowForkSnapTab(); };
            toolTip1.SetToolTip(b, tip);
            panelDisplay2.Controls.Add(b);
            forkDressSnapButton(b);
            return b;
        }

        // CTUN's colours (its pictures: Skin.forkPictures)
        private void forkDressSnapButton(CheckBox b)
        {
            b.FlatAppearance.BorderSize = chkFWCATU.FlatAppearance.BorderSize;
            b.FlatAppearance.BorderColor = chkFWCATU.FlatAppearance.BorderColor;
            b.FlatAppearance.CheckedBackColor = chkFWCATU.FlatAppearance.CheckedBackColor;
            b.FlatAppearance.MouseDownBackColor = chkFWCATU.FlatAppearance.MouseDownBackColor;
            b.FlatAppearance.MouseOverBackColor = chkFWCATU.FlatAppearance.MouseOverBackColor;
            b.BackColor = chkFWCATU.BackColor;
            b.ForeColor = chkFWCATU.ForeColor;
            b.Font = chkFWCATU.Font;
            b.UseVisualStyleBackColor = chkFWCATU.UseVisualStyleBackColor;
        }

        private void forkReskinSnapButtons()
        {
            if (_chkForkSnap == null) return;
            forkDressSnapButton(_chkForkSnap);
            forkDressSnapButton(_chkForkMarks);
        }

        private void forkSyncSnapButtons()
        {
            if (_chkForkSnap == null) return;
            if (InvokeRequired) { BeginInvoke(new Action(forkSyncSnapButtons)); return; }
            if (_chkForkSnap.Checked != ForkSnap.On) _chkForkSnap.Checked = ForkSnap.On;
            if (_chkForkMarks.Checked != ForkSnap.Marks) _chkForkMarks.Checked = ForkSnap.Marks;
        }

        // after the gap pass: MARKS as wide as the CTUN button over it
        private void forkFitMarksButton()
        {
            if (_chkForkMarks == null || chkFWCATU.Parent != panelDisplay2 || _chkForkMarks.Width == chkFWCATU.Width) return;
            _chkForkMarks.Width = chkFWCATU.Width;
            Skin.ForkFit.Add(_chkForkMarks);
            Skin.ForkRefit(_chkForkMarks);
        }
    }
}
