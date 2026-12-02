using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace StatuaNagrod.EditorTools
{
    // Formularz „Dodaj nowy baner” (zakładka Bannery): nazwa, obrazek, wyróżnione dropy z listy nagród
    // (albo nowa nagroda z własną ikoną), udział, punkty i gwarancja 50/50. Całą pracę na assetach robi BannerBuilder.
    internal sealed class StudioBannerCreator
    {
        private static readonly Rarity[] AllRarities = { Rarity.Common, Rarity.Uncommon, Rarity.Rare, Rarity.Legendary };

        private readonly StatueDefinition statue;
        private readonly Action<BannerDefinition, string> onCreated;
        private readonly Action onCancel;
        private readonly List<RewardDefinition> featured = new List<RewardDefinition>();

        private string nameText = string.Empty;
        private string idText = string.Empty;
        private bool idTouched;
        private Sprite art;
        private int sharePercent = 50;
        private int pointsPerPull = 1;
        private bool guarantee = true;
        private string startUtc = string.Empty;
        private string endUtc = string.Empty;
        private Rarity minRarity = Rarity.Rare;

        private string newRewardName = string.Empty;
        private Rarity newRewardRarity = Rarity.Rare;
        private Sprite newRewardIcon;

        private TextField idField;
        private VisualElement rewardsHost;
        private VisualElement newRewardHost;
        private VisualElement newRewardMessage;
        private VisualElement messageHost;
        private Label countLabel;
        private Label poolNote;
        private Label settingsSummary;
        private string featuredNames = string.Empty;

        public StudioBannerCreator(StatueDefinition statue, Action<BannerDefinition, string> onCreated, Action onCancel)
        {
            this.statue = statue;
            this.onCreated = onCreated;
            this.onCancel = onCancel;
        }

        public VisualElement Build()
        {
            VisualElement body;
            VisualElement card = StudioUi.Card(Loc.T("Nowy baner"), out body);

            body.Add(StudioUi.Wrapped(
                Loc.T("Baner to promocja statuy: kilka wybranych nagród wypada częściej. Zwykle wystarczą kroki 1 i 2, a ustawienia szans w kroku 3 są z góry rozsądne. Po utworzeniu zmienisz wszystko w ustawieniach banera."),
                "sn-muted"));

            body.Add(StudioUi.Text(Loc.T("Krok 1. Nazwa i obrazek"), "sn-bold", "sn-gap-top"));

            var nameField = new TextField(Loc.T("Nazwa banera"));
            nameField.tooltip = Loc.T("Nazwa pokazywana graczowi, np. Wiosenny pickup.");
            nameField.RegisterValueChangedCallback(evt =>
            {
                nameText = evt.newValue ?? string.Empty;
                if (!idTouched)
                    SetIdFromName();
            });
            body.Add(nameField);

            var idFoldout = new Foldout { text = Loc.T("ID banera (zwykle zostaw bez zmian)"), value = false };
            idField = new TextField(Loc.T("ID banera"));
            idField.tooltip = Loc.T("Stałe ID zapisywane w grze. Powstaje z nazwy (małe litery bez polskich znaków). Jeśli takie ID już istnieje, kreator dopisze numer.");
            idField.RegisterValueChangedCallback(evt =>
            {
                idText = evt.newValue ?? string.Empty;
                idTouched = !string.IsNullOrWhiteSpace(idText);
                if (!idTouched)
                    SetIdFromName();
            });
            idFoldout.Add(idField);
            body.Add(idFoldout);

            body.Add(StudioArtField.BuildLoose(Loc.T("Obrazek banera"),
                Loc.T("Własny obrazek banera w pasku banera i w panelu wymiany. Można go dodać też później. Puste = sam tekst."),
                sprite => art = sprite));

            body.Add(StudioUi.Text(Loc.T("Krok 2. Które nagrody baner promuje?"), "sn-bold", "sn-gap-top"));
            body.Add(StudioUi.Wrapped(
                Loc.T("Zaznacz nagrody, które mają wypadać częściej. Nagród spoza puli statuy nie musisz nigdzie dodawać, kreator zrobi to sam. Brakuje nagrody na liście? Utwórz ją niżej w „Nowa nagroda”."),
                "sn-muted"));
            rewardsHost = StudioUi.Div();
            body.Add(rewardsHost);

            countLabel = StudioUi.Text(string.Empty, "sn-muted");
            body.Add(countLabel);
            poolNote = StudioUi.Wrapped(string.Empty, "sn-muted");
            body.Add(poolNote);

            body.Add(StudioUi.Text(Loc.T("Czas trwania (opcjonalnie)"), "sn-bold", "sn-gap-top"));
            body.Add(StudioUi.Wrapped(
                Loc.T("Baner pokaże się graczom tylko w tym okresie (czas UTC). Bez dat jest dostępny zawsze. Przydaje się do eventów: po dacie końca baner sam znika."),
                "sn-muted"));
            body.Add(StudioCalendarField.Build(Loc.T("Od"), startUtc, value => startUtc = value, "00:00"));
            body.Add(StudioCalendarField.Build(Loc.T("Do"), endUtc, value => endUtc = value, "23:59"));

            var foldout = new Foldout { text = Loc.T("Nowa nagroda (z własną ikoną)"), value = false };
            foldout.AddToClassList("sn-gap-top");
            newRewardHost = StudioUi.Div();
            foldout.Add(newRewardHost);
            body.Add(foldout);

            BuildRewardList();
            BuildNewRewardForm();
            var settingsFoldout = new Foldout { text = Loc.T("Krok 3. Jak mocno promować (można zostawić domyślnie)"), value = false };
            settingsFoldout.AddToClassList("sn-gap-top");
            body.Add(settingsFoldout);
            BuildSettings(settingsFoldout);

            body.Add(StudioUi.Text(Loc.T("Podsumowanie"), "sn-bold", "sn-gap-top"));
            settingsSummary = StudioUi.Wrapped(string.Empty, "sn-muted");
            body.Add(settingsSummary);

            messageHost = StudioUi.Div("sn-gap-top");
            body.Add(messageHost);

            VisualElement buttons = StudioUi.Row("sn-gap-top");
            buttons.Add(StudioUi.Btn(Loc.T("Utwórz baner"), Create,
                Loc.T("Tworzy baner i jego pulę (jeśli trzeba), dopisuje baner do statuy i go wybiera."), true));
            buttons.Add(StudioUi.Btn(Loc.T("Anuluj"), () =>
            {
                if (onCancel != null)
                    onCancel();
            }));
            body.Add(buttons);

            UpdateSummary();
            return card;
        }

        // ---------------------------------------------------------------- lista nagród

        private void BuildRewardList()
        {
            rewardsHost.Clear();
            List<RewardDefinition> all = StudioAssets.AllRewards();
            if (all.Count == 0)
            {
                rewardsHost.Add(StudioUi.Wrapped(
                    Loc.T("W projekcie nie ma jeszcze żadnych nagród. Utwórz pierwszą w formularzu „Nowa nagroda” poniżej."), "sn-muted", "sn-gap-top"));
                return;
            }

            var inStatuePool = new HashSet<RewardDefinition>();
            if (statue != null && statue.BasePool != null)
            {
                foreach (PoolEntry entry in statue.BasePool.Entries)
                {
                    if (entry != null && entry.reward != null)
                        inStatuePool.Add(entry.reward);
                }
            }

            var list = new ScrollView(ScrollViewMode.Vertical);
            list.AddToClassList("sn-pick-list");

            foreach (RewardDefinition reward in all)
            {
                RewardDefinition captured = reward;
                VisualElement row = StudioUi.Row("sn-pick-row");

                var toggle = new Toggle();
                toggle.SetValueWithoutNotify(featured.Contains(reward));
                toggle.RegisterValueChangedCallback(evt =>
                {
                    if (evt.newValue)
                    {
                        if (!featured.Contains(captured))
                            featured.Add(captured);
                    }
                    else
                    {
                        featured.Remove(captured);
                    }
                    UpdateSummary();
                });
                row.Add(toggle);

                var icon = new Image { scaleMode = ScaleMode.ScaleToFit };
                icon.AddToClassList("sn-art-preview");
                icon.sprite = reward.Icon;
                row.Add(icon);

                Label chip;
                row.Add(StudioUi.Chip(reward.Rarity, out chip));
                row.Add(StudioUi.Text(reward.DisplayName, "sn-grow"));
                if (!inStatuePool.Contains(reward))
                    row.Add(StudioUi.Text(Loc.T("poza pulą statuy"), "sn-muted", "sn-mini"));

                list.Add(row);
            }

            rewardsHost.Add(list);
        }

        private void UpdateSummary()
        {
            if (countLabel != null)
                countLabel.text = Loc.F("Wyróżnione: {0}", featured.Count);

            UpdateSettingsSummary();

            if (poolNote == null)
                return;

            if (featured.Count == 0)
            {
                poolNote.text = string.Empty;
                return;
            }

            List<RewardDefinition> missing = BannerBuilder.MissingFromPool(statue != null ? statue.BasePool : null, featured);
            poolNote.text = missing.Count == 0
                ? Loc.T("Wszystkie wyróżnione są już w puli statuy, więc baner użyje jej bez zmian.")
                : Loc.F("{0} wyróżnionych nie ma w puli statuy. Kreator utworzy osobną pulę banera: kopię puli statuy plus te nagrody (ilość 1, waga 1).", missing.Count);
        }

        // Opis ustawień zwykłym językiem, odświeżany przy każdej zmianie.
        private void UpdateSettingsSummary()
        {
            if (settingsSummary == null)
                return;

            var names = new List<string>();
            foreach (RewardDefinition reward in featured)
                names.Add(reward.DisplayName);
            string list = names.Count == 0 ? Loc.T("(jeszcze nic nie zaznaczono)") : string.Join(", ", names);

            string text = Loc.F("Wyróżnione nagrody: {0}.", list);
            text += " " + (sharePercent <= 0
                ? Loc.T("Udział 0%: baner nie zmienia szans.")
                : Loc.F("Gdy wypada nagroda co najmniej „{0}”, w {1}% przypadków będzie to jedna z wyróżnionych.",
                    EditorText.RarityCapitalized(minRarity), sharePercent));
            if (sharePercent > 0 && guarantee)
                text += " " + Loc.T("Gwarancja 50/50: jeśli poprzednia taka nagroda nie była wyróżniona, następna będzie.");
            text += " " + (pointsPerPull > 0
                ? Loc.F("Za każde losowanie gracz dostaje {0} pkt banera, które wymieni na nagrodę.", pointsPerPull)
                : Loc.T("Baner nie daje punktów."));
            settingsSummary.text = text;
        }

        // ---------------------------------------------------------------- nowa nagroda

        private void BuildNewRewardForm()
        {
            newRewardHost.Clear();
            newRewardName = string.Empty;
            newRewardRarity = Rarity.Rare;
            newRewardIcon = null;

            newRewardHost.Add(StudioUi.Wrapped(
                Loc.T("Tworzy nowy plik nagrody (z ID z nazwy) i od razu ją zaznacza jako wyróżnioną. Do puli banera trafi automatycznie."), "sn-muted"));

            var nameField = new TextField(Loc.T("Nazwa nagrody"));
            nameField.RegisterValueChangedCallback(evt => newRewardName = evt.newValue ?? string.Empty);
            newRewardHost.Add(nameField);

            var rarityChoices = new List<string>();
            foreach (Rarity rarity in AllRarities)
                rarityChoices.Add(EditorText.RarityCapitalized(rarity));
            var rarityField = new DropdownField(Loc.T("Rzadkość"), rarityChoices, (int)newRewardRarity);
            rarityField.RegisterValueChangedCallback(evt =>
            {
                int index = rarityField.index;
                if (index >= 0 && index < AllRarities.Length)
                    newRewardRarity = AllRarities[index];
            });
            newRewardHost.Add(rarityField);

            newRewardHost.Add(StudioArtField.BuildLoose(Loc.T("Ikona nagrody"),
                Loc.T("Własny obrazek nagrody. Puste = nagroda bez ikony (można ją dodać później w zakładce Grafiki)."),
                sprite => newRewardIcon = sprite));

            newRewardMessage = StudioUi.Div("sn-gap-top");
            newRewardHost.Add(newRewardMessage);

            VisualElement row = StudioUi.Row("sn-gap-top");
            row.Add(StudioUi.Btn(Loc.T("Dodaj nagrodę"), CreateReward, null, false, true));
            newRewardHost.Add(row);
        }

        private void CreateReward()
        {
            newRewardMessage.Clear();
            string name = (newRewardName ?? string.Empty).Trim();
            if (name.Length == 0)
            {
                newRewardMessage.Add(StudioUi.Callout(CalloutKind.Warning, Loc.T("Wpisz nazwę nagrody.")));
                return;
            }

            string slug = BannerBuilder.Slug(name);
            string id = BannerBuilder.UniqueId("reward_" + slug, StudioAssets.ExistingRewardIds());

            var reward = ScriptableObject.CreateInstance<RewardDefinition>();
            BannerBuilder.FillReward(reward, id, name, newRewardIcon, newRewardRarity);
            string path = StudioAssets.CreateAsset(reward, StudioAssets.RewardFolderFor(statue), "Nagroda_" + slug);
            AssetDatabase.SaveAssets();

            featured.Add(reward);
            BuildRewardList();
            BuildNewRewardForm();
            UpdateSummary();
            newRewardMessage.Add(StudioUi.Callout(CalloutKind.Ok,
                Loc.F("Utworzono nagrodę „{0}” (ID: {1}) i zaznaczono ją jako wyróżnioną. Plik: {2}", name, id, path)));
        }

        // ---------------------------------------------------------------- ustawienia

        private void BuildSettings(VisualElement body)
        {
            var share = new SliderInt(Loc.T("Szansa na wyróżnioną (%)"), 0, 100) { showInputField = true, value = sharePercent };
            share.tooltip = Loc.T("Gdy wypada nagroda rzadka lub lepsza (wg pola poniżej), tyle procent z nich ma być wyróżnionymi. 0 = baner nie zmienia szans.");
            share.AddToClassList("sn-gap-top");
            share.RegisterValueChangedCallback(evt =>
            {
                sharePercent = evt.newValue;
                UpdateSettingsSummary();
            });
            body.Add(share);

            var points = new IntegerField(Loc.T("Punkty banera za losowanie")) { value = pointsPerPull };
            points.tooltip = Loc.T("Ile punktów banera gracz dostaje za każdą próbę losowania. 0 = baner bez punktów i bez wymiany.");
            points.RegisterValueChangedCallback(evt =>
            {
                pointsPerPull = Mathf.Max(0, evt.newValue);
                if (pointsPerPull != evt.newValue)
                    points.SetValueWithoutNotify(pointsPerPull);
                UpdateSettingsSummary();
            });
            body.Add(points);

            var rarityChoices = new List<string>();
            foreach (Rarity rarity in AllRarities)
                rarityChoices.Add(EditorText.RarityCapitalized(rarity));
            var minField = new DropdownField(Loc.T("Promuj od rzadkości"), rarityChoices, (int)minRarity);
            minField.tooltip = Loc.T("Od tej rzadkości wzwyż nagroda liczy się do szansy na wyróżnioną.");
            minField.RegisterValueChangedCallback(evt =>
            {
                int index = minField.index;
                if (index >= 0 && index < AllRarities.Length)
                    minRarity = AllRarities[index];
                UpdateSettingsSummary();
            });
            body.Add(minField);

            var guaranteeToggle = new Toggle(Loc.T("Gwarancja 50/50")) { value = guarantee };
            guaranteeToggle.tooltip = Loc.T("Jeśli ostatnia nagroda tej rzadkości nie była wyróżniona, następna na pewno będzie.");
            guaranteeToggle.RegisterValueChangedCallback(evt =>
            {
                guarantee = evt.newValue;
                UpdateSettingsSummary();
            });
            body.Add(guaranteeToggle);
        }

        // ---------------------------------------------------------------- tworzenie

        private void SetIdFromName()
        {
            string slug = string.IsNullOrWhiteSpace(nameText) ? string.Empty : BannerBuilder.Slug(nameText);
            idText = slug;
            if (idField != null)
                idField.SetValueWithoutNotify(slug);
        }

        private void Create()
        {
            messageHost.Clear();

            string name = (nameText ?? string.Empty).Trim();
            if (name.Length == 0)
            {
                messageHost.Add(StudioUi.Callout(CalloutKind.Warning, Loc.T("Wpisz nazwę banera.")));
                return;
            }

            if (featured.Count == 0)
            {
                messageHost.Add(StudioUi.Callout(CalloutKind.Warning,
                    Loc.T("Zaznacz co najmniej jedną wyróżnioną nagrodę albo utwórz nową w formularzu „Nowa nagroda”.")));
                return;
            }

            string nameSlug = BannerBuilder.Slug(name);
            string wanted = idTouched && !string.IsNullOrWhiteSpace(idText) ? BannerBuilder.Slug(idText) : nameSlug;
            string id = BannerBuilder.UniqueId(wanted, StudioAssets.ExistingBannerIds());
            string folder = StudioAssets.FolderOf(statue);

            List<RewardDefinition> missing = BannerBuilder.MissingFromPool(statue.BasePool, featured);
            RewardPool bannerPool = null;
            if (missing.Count > 0)
            {
                bannerPool = ScriptableObject.CreateInstance<RewardPool>();
                BannerBuilder.FillBannerPool(bannerPool, Loc.F("Pula banera: {0}", name), statue.BasePool, missing);
                StudioAssets.CreateAsset(bannerPool, folder, "Pula_Baner_" + nameSlug);
            }

            var banner = ScriptableObject.CreateInstance<BannerDefinition>();
            BannerBuilder.FillBanner(banner, new BannerSettings
            {
                Id = id,
                DisplayName = name,
                Art = art,
                Pool = bannerPool,
                Featured = new List<RewardDefinition>(featured),
                SharePercent = sharePercent,
                MinRarity = minRarity,
                GuaranteeFeatured = guarantee,
                PointsPerPull = pointsPerPull,
                StartUtc = startUtc,
                EndUtc = endUtc
            });
            StudioAssets.CreateAsset(banner, folder, "Baner_" + nameSlug);
            BannerBuilder.AttachToStatue(statue, banner);
            AssetDatabase.SaveAssets();

            string poolText = bannerPool != null
                ? Loc.F("Powstała osobna pula banera ({0} dodanych nagród).", missing.Count)
                : Loc.T("Baner używa puli statuy.");
            string message = Loc.F("Utworzono baner „{0}” (ID: {1}). {2}", name, id, poolText);

            if (onCreated != null)
                onCreated(banner, message);
        }
    }
}
