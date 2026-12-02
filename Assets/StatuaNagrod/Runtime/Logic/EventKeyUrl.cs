using System;

namespace StatuaNagrod
{
    // Sprawdza adres serwera kluczy eventowych: tylko https (wyjątek: http na localhost i 127.0.0.1 do testów).
    public static class EventKeyUrl
    {
        public static bool IsValid(string url, out string error)
        {
            error = string.Empty;
            if (string.IsNullOrWhiteSpace(url))
            {
                error = "Adres serwera jest pusty.";
                return false;
            }

            Uri uri;
            if (!Uri.TryCreate(url.Trim(), UriKind.Absolute, out uri))
            {
                error = "To nie jest poprawny adres internetowy.";
                return false;
            }

            if (uri.Scheme == Uri.UriSchemeHttps)
                return true;

            if (uri.Scheme == Uri.UriSchemeHttp && (uri.Host == "localhost" || uri.Host == "127.0.0.1"))
                return true;

            error = "Adres musi zaczynać się od https:// (http działa tylko dla localhost i 127.0.0.1).";
            return false;
        }
    }
}
