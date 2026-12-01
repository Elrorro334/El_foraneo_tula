using System.Collections.Generic;
using System.Text;
using UnityEngine;

/// <summary>
/// 5x7 pixel font (with 2 rows for accents) shared by PixelText and the building signs.
/// Glyph rows are bit strings, top to bottom; letters are rendered uppercase.
/// </summary>
public static class PixelFont
{
    public const int GlyphRows = 7;
    public const int AccentRows = 2;
    public const int CellHeight = GlyphRows + AccentRows;

    private static readonly Dictionary<char, string> Glyphs = new Dictionary<char, string>
    {
        { 'A', "01110 10001 10001 11111 10001 10001 10001" },
        { 'B', "11110 10001 10001 11110 10001 10001 11110" },
        { 'C', "01110 10001 10000 10000 10000 10001 01110" },
        { 'D', "11110 10001 10001 10001 10001 10001 11110" },
        { 'E', "11111 10000 10000 11110 10000 10000 11111" },
        { 'F', "11111 10000 10000 11110 10000 10000 10000" },
        { 'G', "01110 10001 10000 10111 10001 10001 01111" },
        { 'H', "10001 10001 10001 11111 10001 10001 10001" },
        { 'I', "111 010 010 010 010 010 111" },
        { 'J', "00111 00010 00010 00010 00010 10010 01100" },
        { 'K', "10001 10010 10100 11000 10100 10010 10001" },
        { 'L', "10000 10000 10000 10000 10000 10000 11111" },
        { 'M', "10001 11011 10101 10101 10001 10001 10001" },
        { 'N', "10001 11001 10101 10011 10001 10001 10001" },
        { 'O', "01110 10001 10001 10001 10001 10001 01110" },
        { 'P', "11110 10001 10001 11110 10000 10000 10000" },
        { 'Q', "01110 10001 10001 10001 10101 10010 01101" },
        { 'R', "11110 10001 10001 11110 10100 10010 10001" },
        { 'S', "01111 10000 10000 01110 00001 00001 11110" },
        { 'T', "11111 00100 00100 00100 00100 00100 00100" },
        { 'U', "10001 10001 10001 10001 10001 10001 01110" },
        { 'V', "10001 10001 10001 10001 10001 01010 00100" },
        { 'W', "10001 10001 10001 10101 10101 10101 01010" },
        { 'X', "10001 10001 01010 00100 01010 10001 10001" },
        { 'Y', "10001 10001 01010 00100 00100 00100 00100" },
        { 'Z', "11111 00001 00010 00100 01000 10000 11111" },
        { '0', "01110 10001 10011 10101 11001 10001 01110" },
        { '1', "010 110 010 010 010 010 111" },
        { '2', "01110 10001 00001 00010 00100 01000 11111" },
        { '3', "11110 00001 00001 01110 00001 00001 11110" },
        { '4', "00010 00110 01010 10010 11111 00010 00010" },
        { '5', "11111 10000 11110 00001 00001 10001 01110" },
        { '6', "00110 01000 10000 11110 10001 10001 01110" },
        { '7', "11111 00001 00010 00100 01000 01000 01000" },
        { '8', "01110 10001 10001 01110 10001 10001 01110" },
        { '9', "01110 10001 10001 01111 00001 00010 01100" },
        { '.', "0 0 0 0 0 0 1" },
        { ',', "00 00 00 00 01 01 10" },
        { ':', "0 0 1 0 0 1 0" },
        { ';', "00 00 01 00 01 01 10" },
        { '!', "1 1 1 1 1 0 1" },
        { '¡', "1 0 1 1 1 1 1" },
        { '?', "01110 10001 00001 00010 00100 00000 00100" },
        { '¿', "00100 00000 00100 01000 10000 10001 01110" },
        { '-', "000 000 000 111 000 000 000" },
        { '_', "00000 00000 00000 00000 00000 00000 11111" },
        { '/', "00001 00010 00010 00100 01000 01000 10000" },
        { '(', "01 10 10 10 10 10 01" },
        { ')', "10 01 01 01 01 01 10" },
        { '[', "11 10 10 10 10 10 11" },
        { ']', "11 01 01 01 01 01 11" },
        { '\'', "1 1 0 0 0 0 0" },
        { '\"', "101 101 000 000 000 000 000" },
        { '•', "00 00 00 11 11 00 00" },
        { '+', "000 000 010 111 010 000 000" },
        { '=', "000 000 111 000 111 000 000" },
        { '*', "000 101 010 101 000 000 000" },
        { '$', "00100 01111 10100 01110 00101 11110 00100" },
        { '%', "11001 11010 00010 00100 01000 01011 10011" },
        { '#', "01010 11111 01010 01010 11111 01010 00000" },
        { '&', "01100 10010 10100 01000 10101 10010 01101" },
        { '<', "000 001 010 100 010 001 000" },
        { '>', "000 100 010 001 010 100 000" },
        { '×', "000 000 101 010 101 000 000" },
        { ' ', "00 00 00 00 00 00 00" },
    };

    private static readonly Dictionary<char, KeyValuePair<char, string>> Accented = new Dictionary<char, KeyValuePair<char, string>>
    {
        { 'Á', new KeyValuePair<char, string>('A', "acute") },
        { 'É', new KeyValuePair<char, string>('E', "acute") },
        { 'Í', new KeyValuePair<char, string>('I', "acute") },
        { 'Ó', new KeyValuePair<char, string>('O', "acute") },
        { 'Ú', new KeyValuePair<char, string>('U', "acute") },
        { 'Ñ', new KeyValuePair<char, string>('N', "tilde") },
        { 'Ü', new KeyValuePair<char, string>('U', "dieresis") },
    };

    private static readonly Dictionary<string, string[]> Marks = new Dictionary<string, string[]>
    {
        { "acute", new[] { "01", "10" } },
        { "tilde", new[] { "01101", "10110" } },
        { "dieresis", new[] { "000", "101" } },
    };

    private static readonly Dictionary<char, string[]> Cache = new Dictionary<char, string[]>();

    /// <summary>Returns CellHeight row strings for the character ('1' = ink).</summary>
    public static string[] GetRows(char c)
    {
        c = char.ToUpperInvariant(c);
        if (Cache.TryGetValue(c, out string[] cached)) return cached;

        string[] rows;
        if (Accented.TryGetValue(c, out KeyValuePair<char, string> acc))
        {
            string[] baseRows = Glyphs[acc.Key].Split(' ');
            int w = baseRows[0].Length;
            string[] mark = Marks[acc.Value];
            int off = Mathf.Max(0, (w - mark[0].Length + 1) / 2);
            rows = new string[CellHeight];
            for (int i = 0; i < AccentRows; i++)
            {
                rows[i] = (new string('0', off) + mark[i] + new string('0', w)).Substring(0, w);
            }
            for (int i = 0; i < GlyphRows; i++)
            {
                rows[AccentRows + i] = (acc.Key == 'I' && i == 0) ? "010" : baseRows[i];
            }
        }
        else
        {
            if (!Glyphs.TryGetValue(c, out string def)) def = Glyphs['?'];
            string[] baseRows = def.Split(' ');
            int w = baseRows[0].Length;
            rows = new string[CellHeight];
            for (int i = 0; i < AccentRows; i++) rows[i] = new string('0', w);
            for (int i = 0; i < GlyphRows; i++) rows[AccentRows + i] = baseRows[i];
        }

        Cache[c] = rows;
        return rows;
    }

    public static int GlyphWidth(char c) => GetRows(c)[0].Length;

    public static int MeasureWidth(string s)
    {
        if (string.IsNullOrEmpty(s)) return 0;
        int w = 0;
        foreach (char c in s) w += GlyphWidth(c) + 1;
        return w - 1;
    }

    /// <summary>Splits text into lines, word-wrapping at maxWidth art pixels (0 = no wrap).</summary>
    public static List<string> Layout(string text, int maxWidth)
    {
        var lines = new List<string>();
        if (text == null) return lines;
        foreach (string para in text.Replace("\r", "").Split('\n'))
        {
            if (maxWidth <= 0)
            {
                lines.Add(para);
                continue;
            }
            var cur = new StringBuilder();
            foreach (string word in para.Split(' '))
            {
                string cand = cur.Length == 0 ? word : cur + " " + word;
                if (cur.Length == 0 || MeasureWidth(cand) <= maxWidth)
                {
                    cur.Clear().Append(cand);
                }
                else
                {
                    lines.Add(cur.ToString());
                    cur.Clear().Append(word);
                }
            }
            lines.Add(cur.ToString());
        }
        return lines;
    }
}
