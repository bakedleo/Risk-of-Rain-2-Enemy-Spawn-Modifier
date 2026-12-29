using System;
using BepInEx.Configuration;
using HarmonyLib;
using RoR2;
using RoR2.UI;
using TMPro;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;

namespace EnemySpawnModifier
{
    // Lobby panel for the selected difficulty's rate, shown only to the host. It is deliberately not a
    // game rule: the rulebook is sent to clients with no length, so an extra rule breaks unmodded players.
    public class LobbyControl : MonoBehaviour
    {
        private const float HeaderHeight = 48f;
        private const float BodyHeight = 64f;
        private static readonly Color HeaderColor = new Color32(196, 120, 40, 255);
        private static readonly Color BodyColor = new Color(0f, 0f, 0f, 0.6f);
        private static readonly Color ButtonColor = new Color32(70, 60, 50, 255);

        private GameObject panel;
        private TMP_Text label;
        private DifficultyIndex shownDifficulty = DifficultyIndex.Invalid;
        private float shownRate = -1f;

        [HarmonyPatch(typeof(RuleBookViewer), nameof(RuleBookViewer.Start))]
        internal static class ViewerPatch
        {
            // Only the Difficulty section exists at this point, so the panel lands right below it.
            private static void Postfix(RuleBookViewer __instance)
            {
                LobbyControl control = __instance.gameObject.AddComponent<LobbyControl>();
                try
                {
                    control.Build(__instance);
                }
                catch (Exception e)
                {
                    SpawnRates.LogError("The lobby setting could not be shown. Use the config file instead. " + e);
                    Destroy(control.panel);
                    Destroy(control);
                }
            }
        }

        private void Update()
        {
            PreGameController lobby = PreGameController.instance;
            bool show = lobby && NetworkServer.active
                && !(GameModeCatalog.GetGameModePrefabComponent(lobby.gameModeIndex) is InfiniteTowerRun);
            if (panel.activeSelf != show)
            {
                panel.SetActive(show);
            }

            if (!show)
            {
                return;
            }

            DifficultyIndex difficulty = lobby.readOnlyRuleBook.FindDifficulty();
            float rate = SpawnRates.EntryFor(difficulty).Value;
            if (difficulty != shownDifficulty || rate != shownRate)
            {
                shownDifficulty = difficulty;
                shownRate = rate;
                label.text = DifficultyName(difficulty) + ": " + rate.ToString("0.##") + "x";
            }
        }

        private void Step(int direction)
        {
            if (PreGameController.instance)
            {
                ConfigEntry<float> entry =
                    SpawnRates.EntryFor(PreGameController.instance.readOnlyRuleBook.FindDifficulty());
                entry.Value = SpawnRates.NextRate(entry.Value, direction);
            }
        }

        private static string DifficultyName(DifficultyIndex difficulty)
        {
            if (SpawnRates.IsEclipse(difficulty))
            {
                return "Eclipse";
            }

            DifficultyDef def = DifficultyCatalog.GetDifficultyDef(difficulty);
            return def == null ? "Other" : Language.GetString(def.nameToken);
        }

        private void Build(RuleBookViewer viewer)
        {
            RuleCategoryController style = viewer.categoryPrefab.GetComponent<RuleCategoryController>();
            Image headerStyle = style && style.headerColorImages != null && style.headerColorImages.Length > 0
                ? style.headerColorImages[0]
                : null;

            RectTransform root = NewRect("EnemySpawnModifier", viewer.categoryContainer);
            panel = root.gameObject;
            RectTransform template = viewer.categoryPrefab.GetComponent<RectTransform>();
            root.anchorMin = template.anchorMin;
            root.anchorMax = template.anchorMax;
            root.pivot = template.pivot;
            root.sizeDelta = new Vector2(template.sizeDelta.x, HeaderHeight + BodyHeight);
            LayoutElement layout = panel.AddComponent<LayoutElement>();
            layout.minHeight = HeaderHeight + BodyHeight;
            layout.preferredHeight = HeaderHeight + BodyHeight;
            layout.flexibleWidth = 1f;

            RectTransform header = NewRect("Header", root);
            Place(header, new Vector2(0f, 1f), Vector2.one, new Vector2(0f, -HeaderHeight), Vector2.zero);
            Image headerImage = header.gameObject.AddComponent<Image>();
            CopyStyle(headerStyle, headerImage);
            headerImage.color = HeaderColor;
            NewLabel("Title", header).text = "Monster Count";

            RectTransform body = NewRect("Body", root);
            Place(body, Vector2.zero, Vector2.one, Vector2.zero, new Vector2(0f, -HeaderHeight));
            body.gameObject.AddComponent<Image>().color = BodyColor;

            RectTransform value = NewRect("Value", body);
            Place(value, new Vector2(0.2f, 0f), new Vector2(0.8f, 1f), Vector2.zero, Vector2.zero);
            label = NewLabel("Label", value);

            NewButton("Less", body, "-", new Vector2(0.03f, 0.15f), new Vector2(0.18f, 0.85f), headerStyle, -1);
            NewButton("More", body, "+", new Vector2(0.82f, 0.15f), new Vector2(0.97f, 0.85f), headerStyle, 1);
        }

        private void NewButton(string name, RectTransform parent, string text, Vector2 min, Vector2 max,
            Image style, int direction)
        {
            RectTransform rect = NewRect(name, parent);
            Place(rect, min, max, Vector2.zero, Vector2.zero);

            // The button looks for its image as soon as it is added, so the image has to come first.
            Image image = rect.gameObject.AddComponent<Image>();
            CopyStyle(style, image);
            image.color = ButtonColor;
            HGButton button = rect.gameObject.AddComponent<HGButton>();
            ColorBlock colors = button.colors;
            colors.colorMultiplier = 2f;
            colors.normalColor = new Color(0.5f, 0.5f, 0.5f);
            colors.highlightedColor = Color.white;
            colors.selectedColor = Color.white;
            colors.pressedColor = new Color(0.35f, 0.35f, 0.35f);
            button.colors = colors;
            button.onClick.AddListener(() => Step(direction));
            NewLabel("Label", rect).text = text;
        }

        private static TMP_Text NewLabel(string name, RectTransform parent)
        {
            RectTransform rect = NewRect(name, parent);
            Place(rect, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            TMP_Text text = rect.gameObject.AddComponent<HGTextMeshProUGUI>();
            text.alignment = TextAlignmentOptions.Center;
            text.fontSize = 24f;
            text.enableWordWrapping = false;
            text.color = Color.white;
            text.raycastTarget = false;
            return text;
        }

        private static RectTransform NewRect(string name, Transform parent)
        {
            GameObject made = new GameObject(name, typeof(RectTransform));
            made.layer = parent.gameObject.layer;
            RectTransform rect = made.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            return rect;
        }

        private static void Place(RectTransform rect, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin,
            Vector2 offsetMax)
        {
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.offsetMin = offsetMin;
            rect.offsetMax = offsetMax;
        }

        private static void CopyStyle(Image from, Image to)
        {
            if (from)
            {
                to.sprite = from.sprite;
                to.type = from.type;
                to.material = from.material;
            }
        }
    }
}
