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

internal class MarkovWordGenerator
{
    private int _contextLength;
    private static Dictionary<string, Dictionary<string, int>> _stringData = new Dictionary<string, Dictionary<string, int>>();
    private static Dictionary<string, int> _totalWeights = new Dictionary<string, int>();
    private static Random _rand = null;

    // ---------------------------------------------------------------------------------------------------------------

    public MarkovWordGenerator(int contextLength)
    {
        _contextLength = contextLength;
        _rand = new Random((int)DateTime.Now.Ticks);
    }

    // ---------------------------------------------------------------------------------------------------------------

    public void buildDic(string path, bool append)
    {
        string text = "";

        if (append == false)
            _stringData.Clear();

        using (var reader = new System.IO.StreamReader(path))
        {
            text = reader.ReadToEnd();

            var list = text.Split(new char[] {' ', '\n', '\r', '\t', ':', '«', '»' });

            for (int i = 0; i < list.Length - _contextLength; i++)
            {
                string context = string.Join(" ", list, i, _contextLength);
                string word = list[i + _contextLength];

                if (_stringData.ContainsKey(context))
                {
                    var dict = _stringData[context];

                    if (!dict.ContainsKey(word))
                        dict.Add(word, 0);

                    dict[word]++;
                    _totalWeights[context]++;
                }
                else
                {
                    var dict = new Dictionary<string, int>();
                    dict.Add(word, 1);
                    _stringData.Add(context, dict);
                    _totalWeights.Add(context, 1);
                }
            }
        }

        return;
    }

    // ---------------------------------------------------------------------------------------------------------------

    public string getNextWord(string context)
    {
        if (!_stringData.ContainsKey(context))
            return ".";

        var dict = _stringData[context];
        int total = _totalWeights[context];
        int randValue = _rand.Next(total);
        int cumulative = 0;

        foreach (var kvp in dict)
        {
            cumulative += kvp.Value;

            if (randValue < cumulative)
                return kvp.Key;
        }

        return ".";
    }

    // ---------------------------------------------------------------------------------------------------------------

    public string rebuildContext(string str, string suffix)
    {
        if (string.IsNullOrEmpty(str))
            return suffix ?? string.Empty;

        ReadOnlySpan<char> span = str.AsSpan();
        int spaceIndex = span.IndexOf(' ');

        // If there is only one word (no space found), return just the suffix
        if (spaceIndex < 0)
            return suffix ?? string.Empty;

        // Slice after the space, then concatenate with " " and suffix in one allocation
        return string.Concat(span.Slice(spaceIndex + 1), " ", suffix);
    }
}
