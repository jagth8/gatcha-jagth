using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Networking;

namespace StatuaNagrod.Gameplay
{
    // Pobiera plik JSON z kluczami eventowymi z serwera twórcy (jedno żądanie GET). Używaj jako korutyny.
    // Bezpieczeństwo: tylko https (http na localhost do testów), limit czasu i rozmiaru, nagłówek Accept: application/json.
    // Gracz niczego nie wysyła: nie ma ciasteczek, loginu ani danych z gry w zapytaniu.
    public static class EventKeyClient
    {
        // done(ok, tekst odpowiedzi albo komunikat błędu).
        public static IEnumerator Fetch(string url, int timeoutSeconds, Action<bool, string> done)
        {
            string error;
            if (!EventKeyUrl.IsValid(url, out error))
            {
                done(false, error);
                yield break;
            }

            using (UnityWebRequest request = UnityWebRequest.Get(url.Trim()))
            {
                request.timeout = Mathf.Clamp(timeoutSeconds, 1, 60);
                request.SetRequestHeader("Accept", "application/json");
                request.redirectLimit = 3;

                UnityWebRequestAsyncOperation operation = request.SendWebRequest();
                while (!operation.isDone)
                {
                    if ((long)request.downloadedBytes > EventKeyFeedParser.MaxBytes)
                    {
                        request.Abort();
                        done(false, "Odpowiedź serwera jest za duża (limit 64 KB).");
                        yield break;
                    }
                    yield return null;
                }

                if (request.result != UnityWebRequest.Result.Success)
                {
                    done(false, "Nie udało się połączyć z serwerem: " + request.error);
                    yield break;
                }

                if (request.downloadHandler == null || request.downloadHandler.data == null
                    || request.downloadHandler.data.Length > EventKeyFeedParser.MaxBytes)
                {
                    done(false, "Odpowiedź serwera jest pusta albo za duża (limit 64 KB).");
                    yield break;
                }

                done(true, request.downloadHandler.text);
            }
        }
    }
}
