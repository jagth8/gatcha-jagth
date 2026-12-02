using System;
using System.Text;

namespace StatuaNagrod
{
    // Wyszukiwanie w oknie edytora: bez rozróżniania wielkości liter i polskich znaków (wpisz „lusk”, znajdziesz „Łuska”).
    // Kilka słów w zapytaniu oznacza, że każde musi się gdzieś znaleźć (w dowolnym z pól).
    public static class SearchText
    {
        public static string Normalize(string text)
        {
            if (string.IsNullOrEmpty(text))
                return string.Empty;

            var builder = new StringBuilder(text.Length);
            foreach (char letter in text.ToLowerInvariant())
            {
                switch (letter)
                {
                    case 'ą': builder.Append('a'); break;
                    case 'ć': builder.Append('c'); break;
                    case 'ę': builder.Append('e'); break;
                    case 'ł': builder.Append('l'); break;
                    case 'ń': builder.Append('n'); break;
                    case 'ó': builder.Append('o'); break;
                    case 'ś': builder.Append('s'); break;
                    case 'ź':
                    case 'ż': builder.Append('z'); break;
                    default: builder.Append(letter); break;
                }
            }
            return builder.ToString();
        }

        // Puste zapytanie pasuje do wszystkiego.
        public static bool Matches(string query, params string[] fields)
        {
            string normalizedQuery = Normalize(query).Trim();
            if (normalizedQuery.Length == 0)
                return true;

            var normalizedFields = new string[fields == null ? 0 : fields.Length];
            for (int i = 0; i < normalizedFields.Length; i++)
                normalizedFields[i] = Normalize(fields[i]);

            string[] words = normalizedQuery.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
            foreach (string word in words)
            {
                bool found = false;
                foreach (string field in normalizedFields)
                {
                    if (field.IndexOf(word, StringComparison.Ordinal) >= 0)
                    {
                        found = true;
                        break;
                    }
                }

                if (!found)
                    return false;
            }
            return true;
        }
    }
}
