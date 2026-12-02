using System.Collections.Generic;

namespace StatuaNagrod
{
    // Języki okna gracza (statua, materiały, wymiana, ekwipunek, komunikaty zapisu).
    public enum TextLanguage
    {
        Polish = 0,
        English = 1,
        Japanese = 2
    }

    // Wbudowana tabela tłumaczeń okna gracza. Kluczem jest polski tekst (tak jak w kodzie), wartością [EN, JA].
    // Wybór języka: RuntimeTexts.Current = TextLanguage.English;  (okno przebudowuje napisy przy następnym otwarciu).
    // Własne dopiski do tabeli: RuntimeTexts.Add("Polski tekst", "English", "日本語");
    // Czysty C#, bez Unity.
    public static class RuntimeTexts
    {
        private static readonly Dictionary<string, string[]> Extra = new Dictionary<string, string[]>();

        public static TextLanguage Current { get; set; }

        // Zwraca tłumaczenie na język Current albo null (dla polskiego i gdy tekstu nie ma w tabeli).
        public static string Translate(string polish)
        {
            if (Current == TextLanguage.Polish || string.IsNullOrEmpty(polish))
                return null;

            string[] row;
            if (!Extra.TryGetValue(polish, out row) && !RuntimeTextTable.Entries.TryGetValue(polish, out row))
                return null;

            int index = Current == TextLanguage.English ? 0 : 1;
            if (row == null || row.Length <= index || string.IsNullOrEmpty(row[index]))
                return null;
            return row[index];
        }

        // Dopisuje albo nadpisuje tłumaczenie (np. nazw własnych walut, jeśli chcesz je mieć w oknie gracza).
        public static void Add(string polish, string english, string japanese)
        {
            if (!string.IsNullOrEmpty(polish))
                Extra[polish] = new[] { english, japanese };
        }

        // Kod języka do zapisu w ustawieniach gry: "pl", "en", "ja".
        public static string Code(TextLanguage language)
        {
            switch (language)
            {
                case TextLanguage.English: return "en";
                case TextLanguage.Japanese: return "ja";
                default: return "pl";
            }
        }

        public static TextLanguage FromCode(string code)
        {
            if (string.IsNullOrEmpty(code))
                return TextLanguage.Polish;
            code = code.Trim().ToLowerInvariant();
            if (code.StartsWith("en")) return TextLanguage.English;
            if (code.StartsWith("ja") || code.StartsWith("jp")) return TextLanguage.Japanese;
            return TextLanguage.Polish;
        }
    }
}
