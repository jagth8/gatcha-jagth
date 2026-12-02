namespace StatuaNagrod
{
    // Nazwa waluty, którą gracz płaci za losowanie, w trzech formach: „1 żeton”, „2 żetony”, „5 żetonów”.
    // Domyślna waluta to żetony. Własną ustawiasz w statui (asset Waluta). Puste formy uzupełniamy pierwszą wypełnioną.
    public sealed class CurrencyName
    {
        private static readonly CurrencyName DefaultTokens = new CurrencyName("żeton", "żetony", "żetonów");

        public CurrencyName(string one, string few, string many)
        {
            One = Clean(one, "żeton");
            Few = Clean(few, One);
            Many = Clean(many, Few);
        }

        // 1 sztuka (1 żeton).
        public string One { get; }

        // 2-4 sztuki (2 żetony). Ta forma służy też jako nazwa w etykietach (Żetony: 5).
        public string Few { get; }

        // 5 i więcej sztuk (5 żetonów). To samo po „Za mało” (Za mało żetonów).
        public string Many { get; }

        public static CurrencyName Tokens
        {
            get { return DefaultTokens; }
        }

        // „5 żetonów”, „1 kryształ”.
        public string Format(long count)
        {
            return count + " " + PolishText.Plural(count, One, Few, Many);
        }

        // Nazwa z wielkiej litery do etykiet: „Żetony”, „Kryształy”.
        public string Title
        {
            get
            {
                string few = Texts.T(Few);
                return char.ToUpperInvariant(few[0]) + few.Substring(1);
            }
        }

        private static string Clean(string value, string fallback)
        {
            return string.IsNullOrWhiteSpace(value) ? fallback : value.Trim();
        }
    }
}
