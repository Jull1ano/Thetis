/*  ForkSnapVoice.cs - Jull1ano fork of Thetis

SNAP in USB / LSB: the carrier of a voice from its pitch.

An SSB station sends no carrier, and the edge of its voice tells it to a few hundred Hz only. But every voiced sound
is a row of harmonics at once, twice, three times ... the pitch from the carrier: slide a comb of teeth along the
spectrum, and only on the carrier do the teeth fit whatever the pitch is, from one syllable to the next. Over some
seconds of speech that gives the carrier to about 10 Hz, wherever the tune step's grid lies.

- ForkVoicePitch: the comb, on a piece of the band from one FFT.
- ForkSnapVoices: the last seconds of the band as such pieces (ForkSnapFine fetches them), and the voices the mouse was
  on, each with what its pieces said. Worked out on ForkSnapFine's thread, for the voice under the mouse only.

Measured on recordings of 40 m and 20 m (384 kHz, FFTs of 0.17 and 0.68 s, 32 stations known to 10 Hz): sure nine
tenths of the time; what is not sure is left to the station finder's carrier on the grid. All readings together: 94 to
97 % within 30 Hz (some of the rest are other stations of the same contact, off by more). Known weak spot, seen on made-up
voices only: a low voice (under 150 Hz) sent without its lowest harmonics can be put one pitch, some 100 Hz, into the
voice. Not counting the harmonics that are missing cures that and makes the recordings much worse.

This program is free software; you can redistribute it and/or modify it under the terms of the GNU
General Public License as published by the Free Software Foundation; either version 2 of the License,
or (at your option) any later version.
*/

using System;
using System.Collections.Generic;

namespace Thetis
{
    // a complex FFT in place, n a power of two
    public sealed class ForkFft
    {
        public readonly int N;
        private readonly double[] _c, _s;
        private readonly int[] _rev;

        public ForkFft(int n)
        {
            N = n;
            _c = new double[n / 2];
            _s = new double[n / 2];
            for (int i = 0; i < n / 2; i++)
            {
                _c[i] = Math.Cos(2.0 * Math.PI * i / n);
                _s[i] = -Math.Sin(2.0 * Math.PI * i / n);
            }
            _rev = new int[n];
            int bits = 0;
            while ((1 << bits) < n) bits++;
            for (int i = 0; i < n; i++)
            {
                int r = 0;
                for (int b = 0; b < bits; b++)
                    if (((i >> b) & 1) != 0) r |= 1 << (bits - 1 - b);
                _rev[i] = r;
            }
        }

        public void Forward(double[] re, double[] im)
        {
            for (int i = 0; i < N; i++)
            {
                int r = _rev[i];
                if (i >= r) continue;
                double t = re[i]; re[i] = re[r]; re[r] = t;
                t = im[i]; im[i] = im[r]; im[r] = t;
            }
            for (int len = 2; len <= N; len <<= 1)
            {
                int half = len / 2, step = N / len;
                for (int i = 0; i < N; i += len)
                {
                    for (int k = 0, q = 0; k < half; k++, q += step)
                    {
                        int a = i + k, b = a + half;
                        double vr = re[b] * _c[q] - im[b] * _s[q], vi = re[b] * _s[q] + im[b] * _c[q];
                        re[b] = re[a] - vr;
                        im[b] = im[a] - vi;
                        re[a] += vr;
                        im[a] += vi;
                    }
                }
            }
        }

        public void Backward(double[] re, double[] im) { Forward(im, re); }    // not scaled
    }

    // The comb. The places tried are ReachHz each side of an assumed carrier, PlaceHz apart; Add() adds to acc[place] how
    // much better than on average the best pitch fits there, for each short frame of the piece.
    public sealed class ForkVoicePitch
    {
        public const double ReachHz = 1500.0, PlaceHz = 10.0;
        public const int Places = 301;
        public const double MostBinHz = 16.0;       // an FFT coarser than this does not tell the harmonics apart

        private const double AudioLoHz = -2000.0, AudioHiHz = 4000.0;   // the band taken, as audio from the assumed carrier
        private const double GridHz = 5.0, GridLoHz = -1700.0;          // the spectrum of a frame: grid point i is GridLoHz + i * GridHz
        private const int GridN = 1000;
        private const double FrameSec = 0.1, MostFrameSec = 0.14, HopSec = 0.04;
        private const double WindowPart = 0.19;     // of an FFT's length each side of its middle: there its own window lets the sound through
        private const double LowPitchHz = 85.0, HighPitchHz = 250.0, PitchStep = 1.015, TopHz = 1800.0;
        private const int Harmonics = 14;
        private const double LeastFit = 18.0;       // of a frame's best place: under it the frame says nothing

        private static readonly int[][] _teeth = teeth();    // for each pitch: a tooth, the gap before it, the next tooth ... (grid points)

        private ForkFft _back, _frame;
        private double[] _tr = new double[0], _ti = new double[0], _fr = new double[0], _fi = new double[0], _win = new double[0];
        private double[] _db = new double[0];
        private readonly float[] _x = new float[GridN], _r = new float[GridN];
        private readonly double[] _cum = new double[GridN + 1], _fit = new double[Places];

        private static int[][] teeth()
        {
            List<int[]> all = new List<int[]>();
            for (double f0 = LowPitchHz; f0 <= HighPitchHz; f0 *= PitchStep)
            {
                List<int> t = new List<int>();
                for (int h = 1; h <= Harmonics && h * f0 < TopHz; h++)
                {
                    t.Add((int)Math.Round(h * f0 / GridHz));
                    t.Add((int)Math.Round((h - 0.5) * f0 / GridHz));
                }
                all.Add(t.ToArray());
            }
            return all.ToArray();
        }

        // re, im: bins of one FFT, bin i at startHz + i * binHz; refHz: the assumed carrier. The number of frames that said something
        public int Add(float[] re, float[] im, int n, double startHz, double binHz, double refHz, bool usb, double[] acc)
        {
            if (binHz <= 0.0 || binHz > MostBinHz) return 0;
            int dir = usb ? 1 : -1, used = 0;
            int size = 1;
            while (size * binHz < AudioHiHz - AudioLoHz) size <<= 1;
            int band = (int)((AudioHiHz - AudioLoHz) / binHz);
            // point k of the band is bin b0 + dir * k, offHz + k * binHz of audio
            int b0 = (int)Math.Round((refHz + dir * AudioLoHz - startHz) / binHz);
            double offHz = dir * (startHz + b0 * binHz - refHz);
            if (_db.Length < size) _db = new double[size];
            if (1.0 / binHz <= MostFrameSec)        // the FFT is as short as a frame: its own bins
            {
                for (int k = 0; k < band; k++)
                {
                    int b = b0 + dir * k;
                    _db[k] = b >= 0 && b < n ? db((double)re[b] * re[b] + (double)im[b] * im[b]) : None;
                }
                return frame(band, offHz, binHz, acc) ? 1 : 0;
            }

            // a long FFT blurs the harmonics of a moving pitch: back to the sound of this band over the FFT's length, and
            // from its middle part short frames
            if (_back == null || _back.N != size)
            {
                _back = new ForkFft(size);
                _tr = new double[size];
                _ti = new double[size];
            }
            for (int k = 0; k < size; k++)
            {
                int b = b0 + dir * k;
                bool has = k < band && b >= 0 && b < n;
                _tr[k] = has ? re[b] : 0.0;
                _ti[k] = has ? dir * im[b] : 0.0;
            }
            _back.Backward(_tr, _ti);
            double rate = size * binHz;
            int len = 1;
            while (len < rate * FrameSec) len <<= 1;
            if (len / rate > MostFrameSec) len >>= 1;
            if (_frame == null || _frame.N != len)
            {
                _frame = new ForkFft(len);
                _fr = new double[len];
                _fi = new double[len];
                _win = new double[len];
                for (int i = 0; i < len; i++) _win[i] = 0.5 - 0.5 * Math.Cos(2.0 * Math.PI * (i + 0.5) / len);
            }
            double hop = HopSec * rate, frameBin = rate / len;
            int half = (int)(WindowPart * size), frameBand = Math.Min(len, (int)((AudioHiHz - AudioLoHz) / frameBin));
            for (double c = size / 2 - half + 0.5 * hop; c < size / 2 + half; c += hop)
            {
                int a = (int)c - len / 2;
                if (a < 0 || a + len > size) continue;
                for (int i = 0; i < len; i++)
                {
                    _fr[i] = _tr[a + i] * _win[i];
                    _fi[i] = _ti[a + i] * _win[i];
                }
                _frame.Forward(_fr, _fi);
                for (int k = 0; k < frameBand; k++) _db[k] = db(_fr[k] * _fr[k] + _fi[k] * _fi[k]);
                if (frame(frameBand, offHz, frameBin, acc)) used++;
            }
            return used;
        }

        private const double None = -400.0;
        private static double db(double power) { return power > 1e-38 ? 10.0 * Math.Log10(power) : None; }

        // one frame's spectrum (_db: n points, offHz + k * binHz of audio)
        private bool frame(int n, double offHz, double binHz, double[] acc)
        {
            _cum[0] = 0.0;
            for (int i = 0; i < GridN; i++)
            {
                double b = (GridLoHz + i * GridHz - offHz) / binHz;
                int k = (int)Math.Floor(b);
                double u = b - k;
                _x[i] = (float)(k >= 0 && k + 1 < n && _db[k] > None && _db[k + 1] > None ? _db[k] + (_db[k + 1] - _db[k]) * u : None);
                _cum[i + 1] = _cum[i] + _x[i];
            }
            const int around = 30;      // each point over the mean of the 150 Hz each side of it
            for (int i = 0; i < GridN; i++)
            {
                int a = Math.Max(0, i - around), b = Math.Min(GridN, i + around + 1);
                _r[i] = _x[i] <= None ? 0f : (float)Math.Max(-6.0, Math.Min(12.0, _x[i] - (_cum[b] - _cum[a]) / (b - a)));
            }
            double best = 0.0, mean = 0.0;
            for (int p = 0; p < Places; p++)
            {
                int at = (int)Math.Round((-ReachHz + p * PlaceHz - GridLoHz) / GridHz);
                double fit = double.MinValue;
                foreach (int[] t in _teeth)
                {
                    double s = 0.0;
                    int c = 0;
                    for (int i = 0; i < t.Length; i += 2)
                    {
                        int tooth = at + t[i];
                        if (tooth >= GridN) break;
                        s += _r[tooth] - _r[at + t[i + 1]];
                        c++;
                    }
                    if (c == 0) continue;
                    s /= Math.Sqrt(c);
                    if (s > fit) fit = s;
                }
                _fit[p] = fit;
                mean += fit / Places;
                if (p == 0 || fit > best) best = fit;
            }
            if (best <= LeastFit) return false;
            for (int p = 0; p < Places; p++) acc[p] += Math.Max(0.0, _fit[p] - mean);
            return true;
        }

        // Of the places that can be (weight over 0) the one with the most in acc: how far it lies from the assumed carrier (Hz
        // of audio), and how much more it has than any other more than 50 Hz from it (1: no more; 0: no place)
        public static double Peak(double[] acc, Func<double, double> weight, out double ratio)
        {
            int top = -1;
            double most = 0.0, other = 0.0;
            for (int p = 0; p < Places; p++)
            {
                double v = acc[p] * weight(-ReachHz + p * PlaceHz);
                if (v > most) { most = v; top = p; }
            }
            ratio = 0.0;
            if (top < 0) return 0.0;
            for (int p = 0; p < Places; p++)
                if (Math.Abs(p - top) > 5) other = Math.Max(other, acc[p] * weight(-ReachHz + p * PlaceHz));
            ratio = other > 0.0 ? most / other : 0.0;
            double d = 0.0;
            if (top > 0 && top < Places - 1)
            {
                double den = acc[top - 1] - 2.0 * acc[top] + acc[top + 1];
                if (den < 0.0) d = 0.5 * (acc[top - 1] - acc[top + 1]) / den;
            }
            return -ReachHz + (top + d) * PlaceHz;
        }
    }

    // One receiver's voices. Keep() and Work() are for one thread only (ForkSnapFine's); Ask() and Carrier() for any.
    public sealed class ForkSnapVoices
    {
        private const double KeepSec = 4.0;         // the band's last seconds, for a voice the mouse comes to
        private const double LongSec = 6.5, ShortSec = 3.0;     // of a voice: what its carrier is taken from
        private const double SureLong = 1.2, SureShort = 1.3;  // the peak over the next best place
        // Where the carrier can be: within half a grid step of the finder's carrier, or, with less weight, up to NearHz
        // from it where the voice begins as far from it as voices do
        private const double CellHz = 260.0, NearHz = 700.0, FarWeight = 0.85, LeastGapHz = 20.0, MostGapHz = 350.0;
        private const double RoundWeight = 1.1, RoundHz = 20.5;     // most stations are on a whole or a half kHz
        private const double SameHz = 15.0;         // a new reading this near the last one does not move it
        private const double OtherHz = 30.0, OtherSec = 3.0;        // one further off counts once it has stayed this long
        private const double HoldSec = 30.0;        // a carrier stays known this long after it was last sure
        private const double AskSec = 0.6;

        private sealed class Piece
        {
            public double T, StartHz, BinHz;
            public int N;
            public float[] Re = new float[0], Im = new float[0];
        }

        private sealed class Part
        {
            public double T;
            public double[] Acc;
        }

        private sealed class Voice
        {
            public bool Usb;
            public double RefHz;                    // the finder's carrier when the mouse came to it
            public double AskedT;
            public double FinderHz, EdgeHz;         // the finder's carrier, and where the voice begins, when last asked
            public bool Known;
            public double CarrierHz, SureT;
            // the working thread's
            public volatile bool Done;
            public double DoneT = -1.0;
            public double NewHz, NewT = -1.0, NewLastT;     // another carrier than the known one: which, since when, last seen
            public readonly List<Part> Parts = new List<Part>();
        }

        private readonly object _sync = new object();
        private readonly List<Voice> _voices = new List<Voice>();
        private readonly List<Piece> _pieces = new List<Piece>(), _spare = new List<Piece>();
        private readonly ForkVoicePitch _pitch = new ForkVoicePitch();

        public void Reset()     // the working thread, or a test before it runs
        {
            lock (_sync) _voices.Clear();
            _spare.AddRange(_pieces);
            _pieces.Clear();
        }

        // The buffers for the next piece of n bins; Keep() then takes it
        private Piece _next;
        public void Room(int n, out float[] re, out float[] im)
        {
            if (_next == null)
            {
                _next = _spare.Count > 0 ? _spare[_spare.Count - 1] : new Piece();
                if (_spare.Count > 0) _spare.RemoveAt(_spare.Count - 1);
            }
            if (_next.Re.Length < n)
            {
                _next.Re = new float[n];
                _next.Im = new float[n];
            }
            re = _next.Re;
            im = _next.Im;
        }

        // The piece just filled: n bins, bin i at startHz + i * binHz
        public void Keep(int n, double startHz, double binHz, double t)
        {
            Piece p = _next;
            _next = null;
            if (p == null) return;
            p.N = n;
            p.StartHz = startHz;
            p.BinHz = binHz;
            p.T = t;
            _pieces.Add(p);
            while (_pieces.Count > 0 && (t - _pieces[0].T > KeepSec || _pieces[0].T > t))
            {
                if (_spare.Count < 2) _spare.Add(_pieces[0]);
                _pieces.RemoveAt(0);
            }
        }

        private Voice find(double finderHz, bool usb, double t)
        {
            Voice best = null;
            double least = NearHz;
            foreach (Voice v in _voices)
            {
                if (v.Usb != usb) continue;
                double d = Math.Abs((v.Known && t - v.SureT <= HoldSec ? v.CarrierHz : v.RefHz) - finderHz);
                if (d > NearHz) d = Math.Min(d, Math.Abs(v.FinderHz - finderHz));
                if (d <= least)
                {
                    least = d;
                    best = v;
                }
            }
            return best;
        }

        // The mouse is on the station the finder has at finderHz, its voice beginning at edgeHz: work its carrier out
        public void Ask(double finderHz, double edgeHz, bool usb, double t)
        {
            lock (_sync)
            {
                Voice v = find(finderHz, usb, t);
                if (v == null)
                {
                    v = new Voice { Usb = usb, RefHz = finderHz };
                    _voices.Add(v);
                }
                v.FinderHz = finderHz;
                v.EdgeHz = edgeHz;
                v.AskedT = t;
            }
        }

        // The carrier of the station the finder has at finderHz, if its voice has told it
        public bool Carrier(double finderHz, bool usb, double t, out double hz)
        {
            hz = finderHz;
            lock (_sync)
            {
                Voice v = find(finderHz, usb, t);
                if (v == null || !v.Known || t - v.SureT > HoldSec) return false;
                hz = v.CarrierHz;
                return true;
            }
        }

        // Has the voice of that station been looked at since the mouse came to it?
        public bool Looked(double finderHz, bool usb, double t)
        {
            lock (_sync)
            {
                Voice v = find(finderHz, usb, t);
                return v != null && v.Done;
            }
        }

        // The voices asked for: what the pieces that came since say
        public void Work(double t)
        {
            List<Voice> todo = new List<Voice>();
            lock (_sync)
            {
                _voices.RemoveAll((v) => v.AskedT > t || (t - v.AskedT > HoldSec && t - v.SureT > HoldSec));
                foreach (Voice v in _voices)
                    if (t - v.AskedT <= AskSec) todo.Add(v);
            }
            foreach (Voice v in todo)
            {
                bool any = false;
                foreach (Piece p in _pieces)
                {
                    if (p.T <= v.DoneT) continue;
                    double[] acc = new double[ForkVoicePitch.Places];
                    if (_pitch.Add(p.Re, p.Im, p.N, p.StartHz, p.BinHz, v.RefHz, v.Usb, acc) > 0) v.Parts.Add(new Part { T = p.T, Acc = acc });
                    v.DoneT = p.T;
                    any = true;
                }
                if (!any) { v.Done = true; continue; }
                v.Parts.RemoveAll((p) => t - p.T > LongSec);
                double hz;
                if (!sure(v, ShortSec, SureShort, t, out hz) && !sure(v, LongSec, SureLong, t, out hz)) { v.Done = true; continue; }
                if (v.Known && t - v.SureT <= HoldSec && Math.Abs(hz - v.CarrierHz) > OtherHz)
                {
                    if (v.NewT < 0.0 || Math.Abs(hz - v.NewHz) > OtherHz || t - v.NewLastT > 0.5 * OtherSec)
                    {
                        v.NewHz = hz;
                        v.NewT = t;
                    }
                    v.NewLastT = t;
                    if (t - v.NewT < OtherSec) { v.Done = true; continue; }
                }
                v.NewT = -1.0;
                lock (_sync)
                {
                    if (!v.Known || t - v.SureT > HoldSec || Math.Abs(hz - v.CarrierHz) > SameHz) v.CarrierHz = hz;
                    v.Known = true;
                    v.SureT = t;
                }
                v.Done = true;
            }
        }

        private static bool sure(Voice v, double sec, double least, double t, out double hz)
        {
            hz = 0.0;
            double[] sum = new double[ForkVoicePitch.Places];
            int c = 0;
            double first = t;
            foreach (Part p in v.Parts)
            {
                if (t - p.T > sec) continue;
                for (int i = 0; i < sum.Length; i++) sum[i] += p.Acc[i];
                if (c++ == 0) first = p.T;
            }
            if (c < 4 || t - first < 1.2) return false;     // a syllable or two could fit another place as well
            double dir = v.Usb ? 1.0 : -1.0, finder = dir * (v.FinderHz - v.RefHz), edge = dir * (v.EdgeHz - v.RefHz);
            double ratio, off = ForkVoicePitch.Peak(sum, (o) =>
            {
                double far = Math.Abs(o - finder), at = v.RefHz + dir * o;
                double weight = far <= CellHz ? 1.0 : far <= NearHz && edge - o >= LeastGapHz && edge - o <= MostGapHz ? FarWeight : 0.0;
                return Math.Abs(at - Math.Round(at / 500.0) * 500.0) <= RoundHz ? weight * RoundWeight : weight;
            }, out ratio);
            hz = v.RefHz + dir * off;
            return ratio >= least;
        }
    }
}
