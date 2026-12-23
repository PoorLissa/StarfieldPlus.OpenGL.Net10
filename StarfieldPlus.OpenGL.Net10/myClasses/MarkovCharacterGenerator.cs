using System;
using System.Collections.Generic;

/*
            var gen = new MarkovCharacterGenerator(5);
            gen.buildDic("D:\\000\\zzz.alice.txt", true);

            {
                string s = "Алиса";
                string myText = s;
                char nextChar;
                int i = 0;

                do
                {
                    nextChar = gen.getNextChar(s);
                    myText += nextChar;
                    s = gen.rebuildContext(s, nextChar);
                }
                while (++i < 1000);

                int asd = 123;
            }

            var gen2 = new MarkovWordGenerator(3);
            gen2.buildDic("D:\\000\\zzz.alice.txt", true);

            {
                string s = "Я обещал Алисе";
                string myText = s;
                string nextWord;
                int i = 0;

                do
                {
                    nextWord = gen2.getNextWord(s);
                    myText += " " + nextWord;
                    s = gen2.rebuildContext(s, nextWord);
                }
                while (++i < 1000);

                int asd = 123;
            }
*/

internal class MarkovCharacterGenerator
{
    private int _contextLength;
    private static Dictionary<string, Dictionary<char, int>> _charData = new Dictionary<string, Dictionary<char, int>>();
    private static Dictionary<string, int> _totalWeights = new Dictionary<string, int>();
    private static Random _rand = null;

    // ---------------------------------------------------------------------------------------------------------------

    public MarkovCharacterGenerator(int contextLength)
    {
        _contextLength = contextLength;
        _rand = new Random((int)DateTime.Now.Ticks);
    }

    // ---------------------------------------------------------------------------------------------------------------

    public void buildDic(string path, bool append)
    {
        string text = "";

        if (append == false)
            _charData.Clear();

        using (var reader = new System.IO.StreamReader(path))
        {
            text = reader.ReadToEnd();

            for (int i = 0; i < text.Length - _contextLength; i++)
            {
                string context = text.Substring(i, _contextLength);
                char ch = text[i + _contextLength];

                if (_charData.ContainsKey(context))
                {
                    var dict = _charData[context];

                    if (!dict.ContainsKey(ch))
                        dict.Add(ch, 0);

                    dict[ch]++;
                    _totalWeights[context]++;
                }
                else
                {
                    var dict = new Dictionary<char, int>();
                    dict.Add(ch, 1);
                    _charData.Add(context, dict);
                    _totalWeights.Add(context, 1);
                }
            }
        }

        return;
    }

    // ---------------------------------------------------------------------------------------------------------------

    public char getNextChar(string context)
    {
        if (!_charData.ContainsKey(context))
            return '.';

        var dict = _charData[context];
        int total = _totalWeights[context];
        int randValue = _rand.Next(total);
        int cumulative = 0;

        foreach (var kvp in dict)
        {
            cumulative += kvp.Value;

            if (randValue < cumulative)
                return kvp.Key;
        }

        return '.';
    }

    // ---------------------------------------------------------------------------------------------------------------

    public string rebuildContext(string str, char ch)
    {
        if (string.IsNullOrEmpty(str))
            return ch.ToString();

        return string.Create(str.Length, (str, ch), static (span, state) =>
        {
            // Copy characters from index 1 to the end into the start of the new string
            state.str.AsSpan(1).CopyTo(span);

            // Set the final character
            span[^1] = state.ch;
        });
    }

}
