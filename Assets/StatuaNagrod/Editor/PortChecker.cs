using System;
using System.Collections.Generic;

namespace StatuaNagrod.EditorTools
{
    // Co wiemy o projekcie, do którego przenosisz Statuę Nagród. Zbiera to menu (PortCheckMenu), a PortChecker
    // tylko ocenia, więc ocenę da się testować bez Unity.
    public sealed class PortEnvironment
    {
        public bool HasInputSystem { get; set; }
        public bool HasUgui { get; set; }

        // Active Input Handling z ustawień projektu: 0 = tylko stary Input Manager, 1 = tylko Input System, 2 = oba, -1 = nie wiadomo.
        public int ActiveInputHandler { get; set; } = -1;

        // Pierwsza liczba z wersji edytora (6000 dla „6000.6.8f1”). 0 = nie wiadomo.
        public int UnityMajorVersion { get; set; }
    }

    public sealed class PortFinding
    {
        public PortFinding(IssueSeverity severity, string message)
        {
            Severity = severity;
            Message = message;
        }

        public IssueSeverity Severity { get; }
        public string Message { get; }
    }

    // Sprawdza, czy projekt ma to, czego potrzebuje Statua Nagród (poza samym folderem z kodem).
    // Pusta lista wyników oznacza, że nic nie przeszkadza.
    public static class PortChecker
    {
        // Najstarsza wersja edytora, na której kod był faktycznie uruchamiany.
        public const int TestedUnityMajor = 6000;

        public static List<PortFinding> Check(PortEnvironment environment)
        {
            if (environment == null)
                throw new ArgumentNullException(nameof(environment));

            var findings = new List<PortFinding>();

            if (!environment.HasInputSystem)
            {
                findings.Add(new PortFinding(IssueSeverity.Error,
                    Loc.T("Brakuje pakietu Input System. Dodaj go: Window → Package Manager → Unity Registry → Input System. Okno statuy i klawisz interakcji go używają.")));
            }

            if (!environment.HasUgui)
            {
                findings.Add(new PortFinding(IssueSeverity.Error,
                    Loc.T("Brakuje pakietu Unity UI (uGUI). Dodaj go: Window → Package Manager → Unity Registry → Unity UI. Okno gracza jest zbudowane z uGUI.")));
            }

            if (environment.HasInputSystem && environment.ActiveInputHandler == 0)
            {
                findings.Add(new PortFinding(IssueSeverity.Error,
                    Loc.T("Active Input Handling jest ustawione na stary Input Manager, więc klawisz interakcji (E) i klikanie w oknie nie zadziałają. Zmień: Edit → Project Settings → Player → Other Settings → Active Input Handling → Input System Package (New) albo Both. Unity zrestartuje edytor.")));
            }

            if (environment.UnityMajorVersion > 0 && environment.UnityMajorVersion < TestedUnityMajor)
            {
                findings.Add(new PortFinding(IssueSeverity.Warning,
                    Loc.F("Statua Nagród była sprawdzana tylko na Unity 6 (6000.x), a ten projekt ma wersję {0}.x. W starszej wersji kod może się nie skompilować.", environment.UnityMajorVersion)));
            }

            return findings;
        }

        // „6000.6.8f1” → 6000, „2022.3.10f1” → 2022. Zwraca 0, gdy nie da się odczytać.
        public static int ParseMajorVersion(string unityVersion)
        {
            if (string.IsNullOrWhiteSpace(unityVersion))
                return 0;

            string text = unityVersion.Trim();
            int dot = text.IndexOf('.');
            string first = dot >= 0 ? text.Substring(0, dot) : text;

            int major;
            return int.TryParse(first, out major) && major > 0 ? major : 0;
        }
    }
}
