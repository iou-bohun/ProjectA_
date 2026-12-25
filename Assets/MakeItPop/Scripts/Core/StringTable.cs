using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace MakeItPop
{
    /// <summary>
    /// 다국어 문구 표(strings.csv). 첫 줄에서 언어 이름으로 시작하는 열을 찾아 쓰고,
    /// 번역이 비어 있으면 한국어를 대신 보여 준다.
    /// </summary>
    public class StringTable
    {
        private const string DefaultLanguage = "ko";

        private readonly Dictionary<string, string> texts = new Dictionary<string, string>();

        public string Language { get; }

        public StringTable(string csv, string language)
        {
            Language = language;
            List<List<string>> rows = Parse(csv);
            int defaultColumn = rows[0].FindIndex(h => h.StartsWith(DefaultLanguage));
            int column = rows[0].FindIndex(h => h.StartsWith(language));
            if (column < 0)
            {
                Debug.LogWarning($"문구 표에 '{language}' 열이 없어 한국어를 씁니다.");
                column = defaultColumn;
            }

            for (int i = 1; i < rows.Count; i++)
            {
                List<string> row = rows[i];
                if (row.Count <= defaultColumn || row[0].Length == 0) continue;
                string text = column < row.Count ? row[column] : "";
                texts[row[0]] = text.Length > 0 ? text : row[defaultColumn];
            }
        }

        public bool Has(string key) => key != null && texts.ContainsKey(key);

        public string Get(string key)
        {
            if (string.IsNullOrEmpty(key)) return "";
            if (texts.TryGetValue(key, out string text)) return text;
            Debug.LogWarning($"문구 표에 없는 key입니다: {key}");
            return key;
        }

        /// <summary>쉼표, 큰따옴표, 줄바꿈이 들어간 칸까지 읽는 CSV 해석.</summary>
        private static List<List<string>> Parse(string csv)
        {
            var rows = new List<List<string>>();
            var row = new List<string>();
            var cell = new StringBuilder();
            bool quoted = false;

            csv = csv.TrimStart('﻿');
            for (int i = 0; i < csv.Length; i++)
            {
                char c = csv[i];
                if (quoted)
                {
                    if (c != '"') cell.Append(c);
                    else if (i + 1 < csv.Length && csv[i + 1] == '"') { cell.Append('"'); i++; }
                    else quoted = false;
                }
                else if (c == '"') quoted = true;
                else if (c == ',') { row.Add(cell.ToString()); cell.Clear(); }
                else if (c == '\n')
                {
                    row.Add(cell.ToString()); cell.Clear();
                    rows.Add(row); row = new List<string>();
                }
                else if (c != '\r') cell.Append(c);
            }
            if (cell.Length > 0 || row.Count > 0) { row.Add(cell.ToString()); rows.Add(row); }
            return rows;
        }
    }
}
