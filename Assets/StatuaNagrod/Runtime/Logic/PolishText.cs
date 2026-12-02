namespace StatuaNagrod
{
    // Odmiana rzeczowników przy liczbach w napisach okna gracza.
    public static class PolishText
    {
        // Wybiera formę: 1 próba, 2-4 próby, 5 i więcej prób (ale 12-14, 112-114... to „prób”).
        public static string Plural(long count, string one, string few, string many)
        {
            long abs = count < 0 ? -count : count;

            // Angielski ma dwie formy (1 i reszta), japoński jedną. Formy podajemy po polsku, a tłumaczy je tabela.
            if (RuntimeTexts.Current == TextLanguage.English)
                return Texts.T(abs == 1 ? one : many);
            if (RuntimeTexts.Current == TextLanguage.Japanese)
                return Texts.T(many);

            if (abs == 1)
                return one;

            long lastDigit = abs % 10;
            long lastTwoDigits = abs % 100;
            if (lastDigit >= 2 && lastDigit <= 4 && !(lastTwoDigits >= 12 && lastTwoDigits <= 14))
                return few;

            return many;
        }

        // „1 żeton”, „2 żetony”, „5 żetonów”.
        public static string Tokens(long count)
        {
            return count + " " + Plural(count, "żeton", "żetony", "żetonów");
        }

        // „1 materiał”, „2 materiały”, „5 materiałów”.
        public static string Materials(long count)
        {
            return count + " " + Plural(count, "materiał", "materiały", "materiałów");
        }
    }
}
