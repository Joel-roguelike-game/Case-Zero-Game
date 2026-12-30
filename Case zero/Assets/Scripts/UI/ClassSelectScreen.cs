using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using static UIBuilder;

/*
 * ClassSelectScreen
 *
 * Elección de personaje, según el boceto de Joel: 12 huecos en 3 filas. Los que aún no tienen
 * personaje salen como desconocidos y no se pueden pulsar. GameMenu la abre y la cierra.
 * TEMPORAL: la investigación sale siempre a cero porque todavía no existe.
 */
public static class ClassSelectScreen
{
    private const int Columns = 4;
    private const int Rows = 3;
    private const float Gap = 14f;
    private const float Bottom = -362f;
    private const float ButtonGap = 20f;
    private const float Padding = 18f;
    private const int MaxResearch = 40;

    private static readonly Vector2 Center = new Vector2(0.5f, 0.5f);
    private static readonly Vector2 TopLeft = new Vector2(0f, 1f);
    private static readonly Vector2 CardSize = new Vector2(
        ((MenuLayout.HalfWidth * 2f) - (Gap * (Columns - 1))) / Columns,
        (MenuLayout.Top - Bottom - (Gap * (Rows - 1))) / Rows);
    private static readonly Rect PhotoArea = new Rect(Padding, 62f, 160f, 132f);
    private static readonly Color PhotoColor = new Color(0.05f, 0.05f, 0.07f);
    private static readonly Color UnknownColor = new Color(0.09f, 0.09f, 0.12f);
    private static readonly Color DimColor = new Color(0.48f, 0.48f, 0.54f);

    /*
     * screen ya tiene el fondo y el título. Devuelve el hueco de la medalla de cada personaje, en el
     * orden de classes: dependen del archivo de guardado, que aún no se ha elegido.
     */
    public static List<Image> Build(RectTransform screen, List<SOPlayerClass> classes, Color buttonColor, Action<SOPlayerClass> onView, UnityAction onBack, UnityAction onSaves, UnityAction onQuit)
    {
        List<Image> medals = new();

        for (int i = 0; i < Columns * Rows; i++)
        {
            RectTransform card = CreateRect(i < classes.Count ? classes[i].name : "Unknown" + i, screen);
            float x = -MenuLayout.HalfWidth + (CardSize.x / 2f) + ((CardSize.x + Gap) * (i % Columns));
            float y = MenuLayout.Top - (CardSize.y / 2f) - ((CardSize.y + Gap) * (i / Columns));
            Place(card, Center, new Vector2(x, y), CardSize);

            if (i < classes.Count)
                medals.Add(FillCard(card, classes[i], buttonColor, onView));
            else
                FillUnknown(card);
        }

        AddBottomButton(screen, "Back", Texts.Get("menu.back"), -1, buttonColor, onBack);
        AddBottomButton(screen, "Saves", Texts.Get("classes.changeSave"), 0, buttonColor, onSaves);
        AddBottomButton(screen, "Quit", Texts.Get("classes.quit"), 1, buttonColor, onQuit);
        AddKey(screen.Find("Back"), new Vector2(1f, 0.5f), new Vector2(-16f, 0f), Texts.Get("key.escape"));
        return medals;
    }

    private static Image FillCard(RectTransform card, SOPlayerClass c, Color buttonColor, Action<SOPlayerClass> onView)
    {
        AddButton(card, "", 20f, buttonColor, () => onView(c));
        TextMeshProUGUI title = AddLabel(card, "Name", new Rect(Padding, 12f, 130f, 42f), 38f, TextAlignmentOptions.Left);
        FitInOneLine(title, 38f);
        title.text = c.DisplayName;

        TextMeshProUGUI research = AddLabel(card, "Research", new Rect(Padding + 136f, 18f, 150f, 32f), 18f, TextAlignmentOptions.Left);
        FitInOneLine(research, 18f);
        research.text = Texts.Get("classes.research", 0, MaxResearch);

        Image medal = Medals.AddIcon(card, Vector2.one, new Vector2(-14f, -12f), new Vector2(60f, 44f));

        // Mientras no tenga foto, su inicial
        RectTransform photo = AddPhoto(card);

        if (c.portrait != null)
        {
            RectTransform picture = CreateRect("Picture", photo);
            Stretch(picture);
            picture.offsetMin = Vector2.one * PixelSize;
            picture.offsetMax = -Vector2.one * PixelSize;
            Image image = AddImage(picture, Color.white);
            image.sprite = c.portrait;
            image.preserveAspect = true;
        }
        else
            AddPhotoText(photo, c.DisplayName.Substring(0, 1), MenuLayout.LineColor);

        float left = PhotoArea.xMax + 14f;
        TextMeshProUGUI style = AddLabel(card, "Style", new Rect(left, PhotoArea.y, CardSize.x - left - Padding, PhotoArea.height), 29f, TextAlignmentOptions.Center);
        style.color = MenuLayout.AccentColor;
        style.enableAutoSizing = true;
        style.fontSizeMin = 18f;
        style.fontSizeMax = 29f;
        style.text = c.Style;
        return medal;
    }

    private static void FillUnknown(RectTransform card)
    {
        SetRounded(AddImage(card, UnknownColor));
        AddBorder(card);
        AddPhotoText(AddPhoto(card), "?", MenuLayout.LineColor);

        TextMeshProUGUI title = AddLabel(card, "Name", new Rect(Padding, 12f, CardSize.x - (Padding * 2f), 42f), 32f, TextAlignmentOptions.Left);
        title.color = DimColor;
        title.text = Texts.Get("classes.unknown");
    }

    private static RectTransform AddPhoto(RectTransform card)
    {
        RectTransform photo = CreateRect("Photo", card);
        Place(photo, TopLeft, new Vector2(PhotoArea.x, -PhotoArea.y), PhotoArea.size);
        SetRounded(AddImage(photo, PhotoColor));
        AddBorder(photo);
        return photo;
    }

    private static void AddPhotoText(RectTransform photo, string text, Color color)
    {
        RectTransform rect = CreateRect("Letter", photo);
        Stretch(rect);
        TextMeshProUGUI letter = AddText(rect, 84f, TextAlignmentOptions.Center);
        letter.color = color;
        letter.text = text;
    }

    // area, desde la esquina de arriba a la izquierda de la tarjeta
    private static TextMeshProUGUI AddLabel(RectTransform card, string labelName, Rect area, float fontSize, TextAlignmentOptions alignment)
    {
        RectTransform rect = CreateRect(labelName, card);
        Place(rect, TopLeft, new Vector2(area.x, -area.y), area.size);
        return AddText(rect, fontSize, alignment);
    }

    // side: -1, a la izquierda; 0, en el centro; 1, a la derecha
    private static void AddBottomButton(RectTransform screen, string buttonName, string text, int side, Color buttonColor, UnityAction onClick)
    {
        const float width = ((MenuLayout.HalfWidth * 2f) - (ButtonGap * 2f)) / 3f;
        Button button = MenuLayout.AddBottomButton(screen, buttonName, text, true, buttonColor, onClick);
        Place((RectTransform)button.transform, Center, new Vector2((width + ButtonGap) * side, MenuLayout.BottomButtonY), new Vector2(width, MenuLayout.ButtonSize.y));
    }
}
