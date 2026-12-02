# Statua Nagród – przenoszenie do innego projektu i podpięcie własnej gry

Ten plik leży w folderze dodatku (`Assets/StatuaNagrod/`), więc jedzie razem z paczką.
Stan prac: kod napisany i sprawdzony tylko czytaniem. Nie był jeszcze kompilowany ani uruchamiany w Unity,
więc przy pierwszym wgraniu zajrzyj do okna Console i zgłoś każdy czerwony błąd.

## 1. Co przenosisz

| Co | Gdzie leży | Po co |
|---|---|---|
| Kod i narzędzia | `Assets/StatuaNagrod/` | Wszystko, co działa: logika, okno gracza, okno edytora, testy. Folder `Demo` jest opcjonalny. |
| Twoje dane | `Assets/_Game/Data/StatuaNagrod/` | Nagrody, pule, statuy, materiały, pory. Przenieś, jeśli chcesz mieć te same dane w drugim projekcie. |

Stałe ID (np. `reward_coin`, `statue_testowa`) trafiają do zapisu gracza. Po starcie gry ich nie zmieniaj.

## 2. Czego wymaga drugi projekt

- Unity 6000 lub nowsze (kod nie używa API nowszych niż Unity 6.3 LTS). Starsze Unity daje tylko ostrzeżenie.
- Pakiet **Input System** (Window → Package Manager → Unity Registry → Input System).
- Pakiet **Unity UI** (uGUI, w Unity 6 jest domyślnie).
- Project Settings → Player → Other Settings → **Active Input Handling** ustawione na „Input System Package (New)”.
  Sam stary Input Manager nie wystarczy, bo statua czyta klawiaturę przez Input System.
- Nie potrzebujesz TextMesh Pro: okno gracza używa zwykłego tekstu uGUI.

## 3. Przenoszenie krok po kroku

1. W starym projekcie: **Tools → Statua Nagród → Przenoszenie → Eksportuj paczkę (.unitypackage)**.
   Wybierz „Kod i narzędzia” albo „Kod + dane”. Paczka zapisze się tam, gdzie wskażesz.
2. W nowym projekcie: **Assets → Import Package → Custom Package…** i wybierz plik. Zostaw wszystko zaznaczone.
3. Poczekaj, aż Unity skończy kompilować, i sprawdź okno Console.
4. Uruchom **Tools → Statua Nagród → Przenoszenie → Sprawdź zgodność projektu**. Lista pokaże, czego brakuje
   (brak Input System, brak uGUI, stary Input Manager, starsze Unity), z opisem, co zrobić.
5. Otwórz **Window → General → Test Runner → EditMode → Run All**. Wszystkie testy powinny być zielone.
   To najszybszy sprawdzian, że nic nie zginęło po drodze.
6. Otwórz **Tools → Statua Nagród → Studio (nowe okno)** i zajrzyj do zakładki „Kontrola”, żeby zobaczyć błędy w danych.

Jeśli przenosisz „Kod i narzędzia” bez danych, utwórz własne dane z menu **Tools → Statua Nagród → Utwórz przykładowe dane**
albo ręcznie: prawy klik w Project → Create → Statua Nagród.

## 4. Statua w scenie

1. Dodaj do sceny pusty obiekt z komponentem **PlayerStateHolder** (stan gracza: żetony, materiały, ekwipunek, pora, poziom Ognika).
2. Na obiekcie statuy dodaj **StatueInteractable** i przypisz `StatueDefinition`.
3. Gracz ma mieć tag `Player` (albo przypisz go w polu Player). Klawisz interakcji to domyślnie E.
4. Okno gracza tworzy się samo (razem z EventSystemem, gdyby go nie było), z ustawieniami domyślnymi. Nie musisz budować własnego Canvasu.
   Żeby zmieniać jego ustawienia (tempo odsłaniania, efekty), dodaj komponent **StatueWindow** do obiektu w scenie. Scena demo ma go na obiekcie „systems”.

Scena demo (**Tools → Statua Nagród → Utwórz scenę demo**) pokazuje komplet w działaniu.

## 5. Podpięcie własnego ekwipunku (zdarzenia)

Statua zgłasza trzy zdarzenia w klasie statycznej `StatuaNagrod.Gameplay.StatueEvents`:

| Zdarzenie | Kiedy leci | Do czego służy |
|---|---|---|
| `OnPullStarted(PullStartedInfo)` | Raz na losowanie, od razu po wylosowaniu (żetony pobrane, wyniki znane). | **Tu przepisz nagrody do własnego ekwipunku.** Leci zawsze, także gdy gracz zamknie okno w trakcie. |
| `OnRewardRevealed(RewardRevealedInfo)` | Raz na każdą nagrodę, po kolei, w tempie okna (seria ×10 = 10 razy). | Dźwięk, błysk, wibracja, licznik. Pole `IsHighlight` mówi, że nagroda jest rzadka albo z gwarancji. |
| `OnPullFinished(PullFinishedInfo)` | Raz, gdy cała seria została pokazana. | Ekran podsumowania (`Summary` to zsumowane nagrody, najrzadsze pierwsze). |

Gotowy przykład z komentarzami: `Assets/StatuaNagrod/Demo/RewardEventsExample.cs`. Dodaj go do dowolnego obiektu
w scenie i wylosuj coś, a w Console zobaczysz kolejne zdarzenia.

Minimalny kod:

```csharp
using StatuaNagrod;
using StatuaNagrod.Gameplay;
using UnityEngine;

public class MojeSkrzynie : MonoBehaviour
{
    private void OnEnable()  { StatueEvents.OnPullStarted += Przyznaj; }
    private void OnDisable() { StatueEvents.OnPullStarted -= Przyznaj; }

    private void Przyznaj(PullStartedInfo info)
    {
        foreach (PullOutcome wynik in info.Outcomes)
            MojEkwipunek.Dodaj(wynik.RewardId, wynik.Amount);   // Twoja klasa
    }
}
```

Zasady, które oszczędzą Ci kłopotów:

- **Wybierz jedno źródło prawdy dla ekwipunku.** Albo kopiujesz nagrody do własnego ekwipunku w `OnPullStarted`
  (a ekwipunek dodatku ignorujesz), albo czytasz ekwipunek dodatku. Nie dodawaj tych samych nagród w dwóch miejscach.
- Przyznawaj w `OnPullStarted`, a nie w `OnRewardRevealed`. Odsłanianie to tylko oprawa: gdy gracz zamknie okno albo
  wylosuje kolejną serię, reszta nagród jest odsłaniana „na skróty” (`Skipped = true`), ale przyznanie już się zdarzyło.
- W `OnRewardRevealed` sprawdzaj `Skipped`. Dla pominiętych nagród nie rób długiej animacji ani dźwięku.
- Żetony i materiały zostają w stanie dodatku. Dodajesz je przez `PlayerStateHolder.Current.AddTokens(ilość)`
  i `AddMaterial(idMateriału, ilość)`. Zapis (jeśli włączony) uruchamia się sam.
- Błąd w Twoim handlerze nie zatrzyma statuy: wyjątek jest złapany i pokazany w Console.
- Pamiętaj o odpięciu w `OnDisable`. Klasa jest statyczna i trzyma referencje do końca gry.
- Zdarzenia działają też przy `Time.timeScale = 0` (odsłanianie liczy czas bez skali).

Bez Unity (np. testy, własny serwer) użyj bezpośrednio `RevealDirector` z folderu `Runtime/Logic`. To czysty C#.

## 6. Efekt „nagroda wylatuje ze statuy”

- Działa od razu, bez ustawiania czegokolwiek (efekt domyślny jest budowany w kodzie).
- Własny wygląd: **Tools → Statua Nagród → Utwórz prefab efektu nagrody**. Powstaje
  `Assets/_Game/Data/StatuaNagrod/Prefabs/RewardFlyEffect.prefab`. Zmień w nim sprite'y, rozmiar i cząsteczki,
  potem przypisz go w polu **Fly Effect Prefab** komponentu StatueInteractable (osobno dla każdej statuy).
- Wyłączenie: w komponencie StatueWindow (patrz punkt 4) odznacz „Spawn Effects” (wyniki nadal się odsłaniają) albo „Reveal Enabled”
  (wszystko pokazuje się od razu, zdarzenia nadal lecą).
- Tempo ustawiasz w StatueWindow w sekcji „Oprawa losowania”.

## 7. Zapis gracza

- W PlayerStateHolder zaznacz **Save To File**. Domyślnie jest wyłączone, żeby demo zawsze startowało ze 100 żetonami.
- Plik: `statua_nagrod_zapis.json` w `Application.persistentDataPath`, obok kopia `.bak`.
  Uszkodzony plik jest odsuwany na bok, a gra próbuje wczytać kopię.
- Menu: **Tools → Statua Nagród → Zapis gracza → Otwórz folder zapisu / Usuń zapis gracza**.
- Suma kontrolna wykrywa uszkodzenie i przypadkową zmianę ręką. Nie jest ochroną przed oszustwem.

## 8. Pory roku, Ognik i mnożnik

- **Pory:** utwórz `SeasonCatalog` (prawy klik w Project → Create → Statua Nagród → Katalog pór roku), przypisz w PlayerStateHolder. Pora wybrana w grze:
  `PlayerStateHolder.Current.SetSeason("B")` albo `AdvanceSeason()`. Statua może mieć stałą porę w polu Season Id.
  Bez katalogu pora jest samym ID (A–D).
- **Ognik (zwiększona szansa):** w statui włącz „Zwiększona szansa”, wybierz nagrody i procent na poziom.
  Poziom ustawiasz z gry: `PlayerStateHolder.Current.SetOgnikLevel(n)`. Poziom jest zapisywany.
  Działa tylko na losowanie za żetony. Okno czyta poziom przy otwarciu.
- **Mnożnik ilości (×10):** `PlayerStateHolder.Current.SetQuantityMultiplier(10)`. Działa na losowanie za żetony
  i na dropy z materiałów. Nie jest zapisywany: Twoja gra ustawia go po wczytaniu.
- **Miękka gwarancja:** w ustawieniach gwarancji statuy. Domyślnie wyłączona, tak samo jak twarda.

## 9. Bannery i wymiana punktów

- **Baner** (`BannerDefinition`, prawy klik w Project → Create → Statua Nagród → Banner) to oferta statuy z wyróżnionymi nagrodami,
  jak „pickup” w grach gacha. Wpisz stałe ID, wyróżnione nagrody i udział wyróżnionych (np. 50 %), a potem dodaj baner do listy
  **Banners** w ustawieniach statuy (Studio → Statua).
- **Najprościej w Studio:** zakładka **Start** → **Dodaj nowy baner** (albo zakładka **Bannery** → **Dodaj nowy baner**). Formularz ma nazwę,
  ID (powstaje z nazwy, a gdy takie już jest, dostaje numer), obrazek banera, listę wyróżnionych dropów z puli nagród w projekcie, formularz
  „Nowa nagroda” (nazwa, rzadkość, własna ikona), udział wyróżnionych, punkty za próbę, najniższą rzadkość i gwarancję 50/50. Przycisk **Utwórz baner**
  sam tworzy pliki obok statuy, dopisuje baner do listy **Banners** i go wybiera. Jeśli któraś wyróżniona nagroda nie jest w puli statuy,
  kreator tworzy osobną pulę banera (kopię puli statuy plus te nagrody: ilość 1, waga 1). Pule pór roku wtedy nie obowiązują w tym banerze,
  a wagi nowych nagród ustawisz w zakładce Statua po wybraniu tej puli w polu **Pool** banera.
- **Udział wyróżnionych** dotyczy nagród od wybranej rzadkości wzwyż (domyślnie Rare). Wyróżnione dostają tyle szansy, żeby osiągnąć ten udział,
  nigdy mniej niż w puli. **Gwarancja 50/50:** gdy ostatnia taka nagroda nie była wyróżniona, następna na pewno będzie.
- **Aktywny baner** wybiera Twoja gra: `PlayerStateHolder.Current.SetActiveBanner("id")` (pusty tekst wyłącza baner). Zmiana banera zeruje gwarancję 50/50.
  Okno czyta baner przy otwarciu. Baner może mieć własną pulę (pole Pool); puste pole = zwykła pula statuy dla bieżącej pory.
- **Punkty:** za każdą próbę losowania za żetony gracz dostaje „Punkty za próbę” (liczone osobno dla każdego banera). Losowanie z materiałów
  i wymiana ich nie dają. Punkty same nie wygasają. Ewentualny termin ważności to decyzja Twojej gry.
- **Wymiana:** lista „Oferty wymiany” banera (nagroda, ilość, koszt w punktach). W oknie gracza pojawia się przycisk **Wymiana**.
  Wymiana nie zużywa żetonów i nie rusza gwarancji. Nagroda trafia do stanu gracza, a zdarzenia lecą jak po użyciu materiałów
  (`FromMaterials = true`, `TokensSpent = 0`), więc ekwipunek podpięty w `OnPullStarted` (punkt 5) dostaje ją tak samo.
- **Sprawdzenie szans:** Studio → zakładka **Bannery** liczy, po ilu losowaniach połowa, 90 % i 99 % graczy ma wyróżnioną nagrodę
  (ten sam kod co gra, z gwarancją, miękką gwarancją i 50/50). Kalkulator banerów nie uwzględnia, Symulator tak.

## 10. Własne grafiki

Wszystkie pola są opcjonalne: puste pole zostawia dotychczasowy wygląd, więc stare dane działają bez zmian.

**Najwygodniej w Studio:** zakładka **Grafiki** (Tools → Statua Nagród → Studio (nowe okno)) zbiera wszystkie poniższe pola w jednym miejscu. Przeciągasz sprite z okna Project na pole, obok widzisz miniaturę, a nagłówek grupy pokazuje, ile pól ma już obrazek. Na dole zakładki są zestawy ramek rzadkości (przycisk **Utwórz zestaw ramek**) i przycisk **Użyj w oknie statuy w scenie**, który wpisuje zestaw w pole **Rarity Frames** komponentu `StatueWindow` w otwartej scenie (potem zapisz scenę). Obrazek banera jest też w zakładce **Bannery**, a portret i tło okna oraz ikona waluty także w zakładce **Statua** (karta „Wygląd i waluta statuy”). Pole wyszukiwania w nagłówku filtruje pozycje po nazwie. Sprite musi mieć w Inspektorze Texture Type = Sprite (2D and UI).

| Gdzie | Pole | Co robi |
|---|---|---|
| Nagroda (`RewardDefinition`), materiał (`MaterialDefinition`) | `Icon` | Ikona w wierszu listy, w ekwipunku i w efekcie wylatującej nagrody |
| Baner (`BannerDefinition`) | `Banner Art` | Obrazek w pasku banera w oknie statuy i w nagłówku panelu wymiany |
| Statua (`StatueDefinition`) | `Portrait` | Portret obok tytułu okna (bez niego okno użyje `Icon` puli, jeśli ją ma) |
| Statua (`StatueDefinition`) | `Window Background` | Tło okna tylko tej statuy, zamiast wspólnego `Panel Sprite` |
| Pora (`SeasonDefinition`) | `Icon` | Ikona obok nazwy pory w oknie statuy i w przycisku pory w HUD sceny demo |
| Pula (`RewardPool`) | `Icon` | Ikona puli (zapasowy portret statuy) |
| Zestaw ramek (`RarityFrameSet`, Create → Statua Nagród → Ramki rzadkości) | cztery sprite'y + `Tint With Rarity Color` | Ramka wokół ikony nagrody w wierszach i w efekcie wylatującej nagrody |

- Zestaw ramek przypisz w komponencie okna statuy (`StatueWindow`, pole **Rarity Frames**). Najlepiej użyć sprite'a z przezroczystym środkiem.
- Sprite z ustawionym `Border` (9-slice) rozciąga się jak ramka, bez ramki zachowuje proporcje.
- Wspólny wygląd okna nadal ustawiasz w polach `Panel Sprite`, `Button Sprite` i `Row Sprite` komponentu `StatueWindow`.

## 11. Waluty: osobne salda

Statua może płacić inną walutą niż „żetony”, np. kryształami albo monetami. Waluta to asset `CurrencyDefinition` (Create → Statua Nagród → Waluta) z nazwą w trzech
formach polskiej odmiany (1 kryształ, 2 kryształy, 5 kryształów), ikoną, **stałym ID** i **saldem początkowym nowej gry**. Najprościej w Studio:
strona **Start** → sekcja **Waluty** → **Nowa waluta** (tworzy asset, nie przypisuje go statui), albo zakładka **Statua** → karta **Wygląd i waluta statuy**
(pole **Waluta statuy** albo formularz **Nowa waluta**, który od razu wpisuje walutę w pole **Currency** statuy). Puste pole = zwykłe żetony.

- **Każda waluta ma własne saldo** (`PlayerState.currencyBalances`, klucz to ID waluty). Kryształy i monety nie mieszają się. Statua płaci walutą ze swojego pola,
  a koszt próby i serii (`Token Cost Per Pull`, `Multi Pull Count`) ustawiasz osobno dla każdej statuy.
- **Żetony zostają** jako saldo waluty bez ID (`PlayerState.tokens`), więc stare zapisy działają bez zmian. Waluta bez ID liczy się razem z żetonami:
  Studio ostrzega o pustych i zdublowanych ID. **ID waluty trafia do zapisu, więc po starcie gry go nie zmieniaj.**
- **Dodawanie i odejmowanie z własnego kodu:** `PlayerStateHolder.Current.AddCurrency(waluta, 50)` (ujemna kwota odbiera, saldo nie spada poniżej 0),
  `GetBalance(waluta)` oddaje saldo. `null` oznacza żetony; stary `AddTokens(int)` nadal działa.
- **Saldo początkowe:** nowa gra dostaje tyle, ile wpisano w polu **Starting Amount** waluty. Waluty wpisz na liście **Currencies** komponentu `PlayerStateHolder`
  (statua zarejestruje swoją walutę sama przy otwarciu okna, ale wtedy gracz nie dostanie salda początkowego). Wczytany zapis ma pierwszeństwo.
- Kalkulator i część komunikatów kontroli projektu nadal mówią „żetony”; to tylko opisy w edytorze.

## 11a. Wiele statui i banery osobno dla każdej

Nową statuę tworzysz w Studio przyciskiem **Nowa statua** (nagłówek okna, strona Start albo zakładka Statua): nazwa, ID, portret, waluta, koszt próby i serii oraz start
z pustej puli albo z kopii puli innej statuy. Każda statua ma własną pulę (`Base Pool`), własne bannery i porę roku.

- **Aktywny baner jest osobny dla każdej statuy** (`PlayerState.statueBanners`): `PlayerStateHolder.Current.SetActiveBanner(statua, "id_banera")`. Zmiana banera w jednej
  statui nie rusza drugiej. Zmiana banera zeruje stan „przegrane 50/50” tej statuy.
- Stary zapis z jednym aktywnym banerem (`activeBannerId`) nadal działa: baner dotyczy statui, która go ma na liście.
- Stare `SetActiveBanner(string id)` zostaje dla prostych gier z jedną statuą.

## 11b. Dodanie statuy do własnej gry (Studio → Start → „Dodaj do gry”)

1. **Wstaw do sceny:** dodaje statuę do otwartej sceny oraz obiekt „Systemy statuy” (`PlayerStateHolder` + `RewardLookup`), jeśli go brakuje (nigdy drugiego).
   Gdy zaznaczysz obiekt sceny, `StatueInteractable` trafia na niego. Inaczej powstaje domyślny model: **kapsuła 3D** albo **kwadrat 2D** (przełącznik „Domyślny model”)
   jako dziecko „Model” ze znacznikiem `StatuePlaceholder`. Całość jest jedną operacją Undo (Ctrl+Z).
2. **Utwórz prefab statuy / prefab systemów:** zapisuje `Assets/_Game/Prefabs/StatuaNagrod/Statua_<id>.prefab` i `Systemy_Statuy.prefab`. Istniejącego prefabu nie
   nadpisuje bez pytania. Prefab statuy bez systemów w scenie zgłasza błąd z jasnym tekstem.
3. **Zamień model:** zaznacz statuę w scenie (albo prefab statuy w oknie Project), wskaż własny model lub prefab i kliknij **Zamień model**. Dziecko ze `StatuePlaceholder`
   jest zastępowane (pozycja lokalna 0,0,0). Możesz też zaznaczyć własny obiekt sceny i kliknąć **Wstaw do sceny**, albo przeciągnąć własny model jako dziecko statuy
   i usunąć dziecko „Model”. `StatueInteractable` zawsze zostaje na korzeniu. Statua liczy odległość pozycji, więc collidera nie potrzebuje.
4. **Utwórz połączenie z ekwipunkiem:** zapisuje `Assets/_Game/Scripts/StatuaNagrod/<Nazwa>.cs` (nigdy nie nadpisuje). Skrypt zapisuje się na `StatueEvents.OnPullStarted`,
   przekazuje każdą nagrodę do metody `OnRewardGranted(string rewardId, int amount)` (tam wpisujesz swój ekwipunek, miejsce oznaczone „TU PODEPNIJ SWÓJ EKWIPUNEK”)
   i ma `GetCurrency`/`AddCurrency` dla Twojej gry. W nagłówku wypisuje najważniejsze wywołania (`SetActiveBanner`, `SetSeason`, `AddReward`).
   Nie dodawaj tych samych nagród w dwóch miejscach naraz (patrz sekcja 5).
5. **Gotowość gry:** lista sprawdza scenę (systemy, gracz z tagiem `Player`, statua w scenie, niepusta pula). Gracza dodatek nie zgaduje: oznacz go tagiem `Player`
   albo wpisz w pole **Player** na statui.

## 11c. Ekwipunek, przedmioty specjalne i klucze eventowe

**Kieszenie.** Przycisk **Ekwipunek** w oknie statuy pokazuje cztery kieszenie: *Materiały*, *Waluta* (żetony i każda waluta, także z saldem 0), *Przedmioty kluczowe*
i *Klucze eventowe*. Każdą można posortować po nazwie albo ilości (ponowne kliknięcie odwraca kierunek; sortowanie ignoruje wielkość liter i polskie litery).

**Przedmioty specjalne (np. złoty klucz).** Asset `SpecialItemDefinition` (Create → Statua Nagród → Przedmiot specjalny, albo Studio → Start → *Przedmioty specjalne*):
dowolna nazwa, obrazek, pula skrzynki, lista statui, przy których działa (pusta = wszystkie) i liczba sztuk na użycie.

1. Dodaj przedmiot do listy `Special Items` w `PlayerStateHolder` (albo `RegisterSpecialItem`).
2. Dawaj go graczowi: `PlayerStateHolder.Current.AddSpecialItem("id_przedmiotu", 1)`.
3. Gracz klika **Użyj** w kieszeni „Przedmioty kluczowe”: jedno losowanie z puli przedmiotu, bez żetonów, gwarancji, banera i podbicia szans.
   Błąd (brak sztuk, zła statua, pusta skrzynka) niczego nie zużywa.
4. Zdarzenie `StatueEvents.OnPullStarted` ma wtedy `FromSpecialItem = true` (i `FromMaterials = true`, bo to losowanie bez żetonów).

**Skrzynka z procentami.** W kreatorze zaznacz nagrody i wpisz procenty dla czterech rzadkości (razem 100). Dodatek przelicza je na wagi. Procent większy od 0
dla rzadkości, w której nie zaznaczono żadnej nagrody, jest odrzucany.

**Klucze eventowe z Twojego serwera.** Na serwerze wystawiasz plik JSON (format v1):

```json
{ "version": 1, "serverTimeUtc": "2026-12-02T10:00:00Z",
  "keys": [ { "id": "zima_2026", "name": "Klucz zimy", "bannerId": "baner_zimowy", "expiresUtc": "2026-12-31T23:59:59Z" } ] }
```

- Adres wpisujesz w Studio → Start → *Klucze eventowe* (pole `Event Key Url` w `PlayerStateHolder`). Puste = gra nie używa sieci.
- Tylko `https://` (wyjątek na testy: `http://localhost` i `http://127.0.0.1`). Limit czasu 10 s, odpowiedź do 64 KB, do 200 kluczy. Gracz nic nie wysyła na serwer.
- Odświeżanie: automatycznie przy starcie (`Auto Refresh On Start`), z przycisku „Odśwież klucze” w ekwipunku albo z kodu `RefreshEventKeys()`.
  Wynik: `StatueEvents.OnEventKeysRefreshed(bool ok, int added, string message)`.
- Zły wpis (brak id, nieczytelna albo przeszła data) jest pomijany z ostrzeżeniem w Console. Zepsuty plik nic nie zmienia w stanie gracza.
- `serverTimeUtc` kalibruje zegar: przesunięty zegar telefonu nie wydłuża ani nie skraca kluczy. Poza tym nie ma ochrony przed celową zmianą zegara.
- Baner z wypełnionym polem **Wymaga klucza eventowego (ID)** jest ukryty i nie da się go ustawić, dopóki gracz nie ma aktywnego klucza o tym ID.
  `SetActiveBanner(statua, id)` zwraca `false` dla zablokowanego banera. Klucze nie są zużywane i znikają po wygaśnięciu.

## 12. Scena podglądu statuy

**Tools → Statua Nagród → Utwórz scenę podglądu statuy** tworzy scenę `Assets/StatuaNagrod/Demo/Scenes/StatuaPodglad.unity` bez świata gry i bez chodzenia:
widać tylko okno statuy (po zamknięciu otwiera się samo) oraz panel po lewej. Panel dodaje walutę, materiały i przedmioty do ekwipunku,
przełącza statuę, porę, baner, poziom Ognika i mnożnik ilości. Dane (statuy, pule, nagrody) nie są ruszane. Ten sam przycisk jest w Studio → **Start** → **Podgląd statuy**.
Baner utworzony po zbudowaniu sceny pojawi się w panelu dopiero po ponownym zbudowaniu sceny (to samo menu). Stara scena demo zostaje jako zapas.

## 13. Zapis sesji symulatora

W Studio → zakładka **Symulator**: po uruchomieniu symulacji przycisk **Zapisz sesję…** zapisuje do pliku JSON ustawienia (statua, pora, baner,
poziom, mnożnik, liczba prób, ziarno) i wynik. **Wczytaj sesję…** ustawia liczbę prób i ziarno z pliku, a po kolejnej symulacji pokazuje tabelę
porównania „zapisane / teraz / różnica” oraz ostrzeżenie, gdy ustawienia się różnią. Dzięki temu po zmianie wag w puli widzisz od razu, co się zmieniło.
Plik jest zwykłym tekstem (format `StatuaNagrodSymulacja`, wersja 1), więc można go trzymać w repozytorium. Plik z nowszej wersji dodatku albo
uszkodzony kończy się czytelnym komunikatem. Statua, pora, baner, poziom i mnożnik nie są przełączane automatycznie: ustaw je w Studio według opisu w karcie sesji.

## 14. Lista kontrolna po przeniesieniu

- [ ] Console bez czerwonych błędów po imporcie
- [ ] „Sprawdź zgodność projektu” bez błędów
- [ ] Test Runner → EditMode → Run All: wszystkie zielone
- [ ] Zakładka „Kontrola” w Studio bez błędów w danych
- [ ] Scena z PlayerStateHolder, statuą (StatueInteractable) i graczem z tagiem Player (Studio → Start → „Gotowość gry” pokazuje, czego brakuje)
- [ ] (Jeśli masz kilka walut) każda ma własne ID, a statua płaci właściwą; salda się nie mieszają
- [ ] Wylosowanie nagrody: okno pokazuje wynik, a z statuy wylatuje efekt
- [ ] (Jeśli używasz banerów) `SetActiveBanner("id")`, losowanie, przycisk „Wymiana” w oknie
- [ ] (Jeśli masz własny ekwipunek) nagrody pojawiają się w nim dokładnie raz
- [ ] (Jeśli włączasz zapis) po restarcie gry żetony i ekwipunek się zgadzają
