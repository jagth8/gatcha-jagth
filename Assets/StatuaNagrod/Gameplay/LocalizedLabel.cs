using UnityEngine;
using UnityEngine.UI;

namespace StatuaNagrod.Gameplay
{
    // Pamięta polski tekst, z którego powstał napis w oknie gracza, i potrafi go ponownie przetłumaczyć po zmianie języka.
    // Napis zmieniony w międzyczasie przez kod okna (np. wynik losowania) zostaje nietknięty.
    public sealed class LocalizedLabel : MonoBehaviour
    {
        private Text target;
        private string key;
        private string applied;

        public void Init(Text text, string polishKey)
        {
            target = text;
            key = polishKey;
            applied = text.text;
        }

        public void Apply()
        {
            if (target == null || string.IsNullOrEmpty(key))
                return;
            if (target.text != applied)
                return;

            applied = Texts.T(key);
            target.text = applied;
        }
    }
}
