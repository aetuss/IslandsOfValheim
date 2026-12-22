using System.Collections.Generic;

namespace IslandsOfValheim
{
    // The skins' text read (Models.SkinMesh): "p Part" starts a part, each "v" line is a corner. Read in one go over the
    // text, with no string made of a line or a number (2.4.3): the five bosses' skins are some 40 MB of text, and cutting them
    // into lines and words took over a second of every start, and left as much again to be collected.
    sealed class SkinText
    {
        internal const int Most = 16; // (the numbers of a corner: its place, four bones with their weights, uv, normal)
        internal readonly List<string> Parts = new List<string>();
        internal readonly List<int> Starts = new List<int>(); // (each part's first corner)
        internal float[] Numbers = new float[Most * 4096];    // (Most a corner; what a line hasn't is 0)
        internal byte[] Given = new byte[4096];               // (how many its line had)
        internal int Corners;

        internal static SkinText Read(string s)
        {
            SkinText t = new SkinText();
            int at = 0, length = s.Length;
            while (at < length)
            {
                int end = s.IndexOf('\n', at);
                if (end < 0) end = length;
                int i = Skip(s, at, end);
                if (i + 1 < end && Blank(s[i + 1]))
                {
                    if (s[i] == 'p')
                    {
                        int from = Skip(s, i + 1, end), to = from;
                        while (to < end && !Blank(s[to])) to++;
                        if (to > from) { t.Parts.Add(s.Substring(from, to - from)); t.Starts.Add(t.Corners); }
                    }
                    else if (s[i] == 'v' && t.Parts.Count > 0) t.Corner(s, i + 1, end);
                }
                at = end + 1;
            }
            return t;
        }

        void Corner(string s, int i, int end)
        {
            if (Corners == Given.Length)
            {
                System.Array.Resize(ref Given, Given.Length * 2);
                System.Array.Resize(ref Numbers, Numbers.Length * 2);
            }
            int row = Corners * Most, n = 0;
            for (int k = 0; k < Most; k++) Numbers[row + k] = 0f;
            while (n < Most)
            {
                i = Skip(s, i, end);
                if (i >= end) break;
                Numbers[row + n++] = Number(s, ref i, end);
            }
            if (n < 11) return; // (not a corner)
            Given[Corners++] = (byte)n;
        }

        static readonly double[] tens = { 1d, 1e1, 1e2, 1e3, 1e4, 1e5, 1e6, 1e7, 1e8, 1e9, 1e10, 1e11, 1e12, 1e13, 1e14, 1e15 };

        // One number, i left after it. (A plain one, "-0.1234", is put together here; any other is left to the framework.)
        static float Number(string s, ref int i, int end)
        {
            int from = i;
            bool minus = s[i] == '-';
            if (minus) i++;
            long whole = 0;
            int digits = 0, after = 0;
            bool point = false, plain = true;
            for (; i < end && !Blank(s[i]); i++)
            {
                char c = s[i];
                if (c >= '0' && c <= '9') { whole = whole * 10 + (c - '0'); digits++; if (point) after++; if (digits > 15) { plain = false; whole = 0; } }
                else if (c == '.' && !point) point = true;
                else plain = false;
            }
            if (plain && digits > 0) { double d = whole / tens[after]; return (float)(minus ? -d : d); }
            float f;
            return float.TryParse(s.Substring(from, i - from), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out f) ? f : 0f;
        }

        static bool Blank(char c) { return c == ' ' || c == '\r' || c == '\t'; }
        static int Skip(string s, int i, int end) { while (i < end && Blank(s[i])) i++; return i; }
    }
}