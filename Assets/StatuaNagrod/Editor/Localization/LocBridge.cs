using UnityEditor;

namespace StatuaNagrod.EditorTools
{
    // Podpina tabelę Loc pod Texts (komunikaty budowane w Runtime), żeby okna narzędzia pokazywały je w wybranym języku.
    // W zbudowanej grze nie ma Edytora, więc tam teksty zostają po polsku, dopóki gra nie ustawi własnego Texts.Translator.
    internal static class LocBridge
    {
        [InitializeOnLoadMethod]
        private static void Connect()
        {
            Texts.Translator = Loc.T;
        }
    }
}
