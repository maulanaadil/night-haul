using NightHaul.Core;
using UnityEngine;
using UnityEngine.UI;

namespace NightHaul.Game
{
    /// <summary>The first screen: play alone, play with friends, pick a colour, change settings.</summary>
    public sealed class MainMenu : MonoBehaviour
    {
        const float Left = 90f;

        static readonly Vector2 TopLeft = new Vector2(0f, 1f);
        static readonly Vector2 Middle = new Vector2(0.5f, 0.5f);

        GameSession session;
        ColorPicker picker;
        RectTransform home, multiplayer, character, settings, pickerPlace;
        Image firstSlot;
        CanvasGroup group;

        public Button SinglePlayerButton { get; private set; }
        public Button MultiplayerButton { get; private set; }
        public Button CharacterButton { get; private set; }
        public Button SettingsButton { get; private set; }
        public Button CreateRoomButton { get; private set; }
        public Button JoinRoomButton { get; private set; }
        public Button BackButton { get; private set; }
        public bool IsOpen => gameObject.activeSelf;

        public static MainMenu Build(RectTransform parent, GameSession session, TouchControls touch, ColorPicker picker)
        {
            var root = UiFactory.Stretch(parent, "MainMenu");
            var menu = root.gameObject.AddComponent<MainMenu>();
            menu.session = session;
            menu.picker = picker;
            menu.group = root.gameObject.AddComponent<CanvasGroup>();

            // Dark on the left for the words, clear on the right for the house.
            UiFactory.Image(UiFactory.Rect(root, "Shade", Vector2.zero, new Vector2(0.72f, 1f), Middle, Vector2.zero, Vector2.zero),
                new Color(UiTheme.Night.r, UiTheme.Night.g, UiTheme.Night.b, 0.94f), UiTheme.Fade);
            UiFactory.Image(UiFactory.Stretch(root, "Vignette"), new Color(0f, 0f, 0f, 0.7f), UiTheme.Vignette);
            var safe = UiFactory.SafeArea(root, "SafeArea");
            menu.BuildHome(safe);
            menu.BuildMultiplayer(safe);
            menu.BuildCharacter(safe);
            menu.BuildSettings(safe, touch);
            menu.BackButton = UiFactory.IconButton(safe, "Back", Icon.Back, TopLeft, new Vector2(Left + 52f, -100f), 104f, () => menu.Show(menu.home));
            root.gameObject.SetActive(false);
            return menu;
        }

        void BuildHome(RectTransform safe)
        {
            home = UiFactory.Stretch(safe, "Home");
            var logo = UiFactory.Pinned(home, "Logo", TopLeft, new Vector2(Left - 34f, -34f), new Vector2(940f, 352.5f)).gameObject.AddComponent<RawImage>();
            logo.texture = session.Logo;
            logo.raycastTarget = false;
            UiFactory.Label(home, "Tagline", "Fill the van. Don't let her touch you.", 34, TextAnchor.UpperLeft, UiTheme.Faded,
                TopLeft, TopLeft, TopLeft, new Vector2(Left + 4f, -376f), new Vector2(900f, 50f));

            const float top = -452f, step = 140f;
            var size = new Vector2(760f, 126f);
            SinglePlayerButton = UiFactory.MenuButton(home, "SinglePlayer", "Single player", "Rob the house alone", UiTheme.Blood, new Vector2(Left, top), size, session.BeginRound);
            MultiplayerButton = UiFactory.MenuButton(home, "Multiplayer", "Multiplayer", $"Up to {session.Round.Config.MaxPlayers} players", UiTheme.Glass, new Vector2(Left, top - step), size, () => Show(multiplayer));
            CharacterButton = UiFactory.MenuButton(home, "Character", "Character", "Pick your colour", UiTheme.Glass, new Vector2(Left, top - step * 2f), size, () => Show(character));
            SettingsButton = UiFactory.MenuButton(home, "Settings", "Settings", "Look, sound and controls", UiTheme.Glass, new Vector2(Left, top - step * 3f), size, () => Show(settings));
        }

        RectTransform Page(RectTransform safe, string title, string note)
        {
            var page = UiFactory.Stretch(safe, title);
            UiFactory.Heading(page, "Title", title, 92, TextAnchor.MiddleLeft, UiTheme.Bone, TopLeft, TopLeft, new Vector2(0f, 0.5f), new Vector2(Left + 140f, -92f), new Vector2(1000f, 110f));
            UiFactory.Label(page, "Note", note, 34, TextAnchor.UpperLeft, UiTheme.Faded, TopLeft, TopLeft, TopLeft, new Vector2(Left, -190f), new Vector2(960f, 50f));
            return page;
        }

        void BuildMultiplayer(RectTransform safe)
        {
            int seats = session.Round.Config.MaxPlayers;
            multiplayer = Page(safe, "Multiplayer", $"Up to {seats} players. Share a code and rob the house together.");
            for (int i = 0; i < seats; i++)
            {
                var slot = UiFactory.Pinned(multiplayer, "Slot " + (i + 1), TopLeft, new Vector2(Left + i * 244f, -270f), new Vector2(226f, 280f));
                UiFactory.Glass(slot, UiTheme.Glass);
                var portrait = UiFactory.Icon(slot, Icon.Person, i == 0 ? UiTheme.Bone : UiTheme.Edge, Middle, new Vector2(0f, 34f), 150f);
                firstSlot = i == 0 ? portrait : firstSlot;
                UiFactory.Label(slot, "Name", i == 0 ? "You" : "Empty", 32, TextAnchor.MiddleCenter, i == 0 ? UiTheme.Bone : UiTheme.Faded,
                    Vector2.zero, new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 20f), new Vector2(0f, 48f));
            }
            CreateRoomButton = UiFactory.Button(multiplayer, "CreateRoom", "Create room", 50, UiTheme.Blood, TopLeft, new Vector2(Left + 235f, -646f), new Vector2(470f, 124f), () => { });
            JoinRoomButton = UiFactory.Button(multiplayer, "JoinRoom", "Join with code", 50, UiTheme.Glass, TopLeft, new Vector2(Left + 723f, -646f), new Vector2(470f, 124f), () => { });
            UiFactory.Disable(CreateRoomButton);
            UiFactory.Disable(JoinRoomButton);
            UiFactory.Icon(multiplayer, Icon.Lock, UiTheme.Gold, TopLeft, new Vector2(Left + 26f, -762f), 52f);
            UiFactory.Label(multiplayer, "Unavailable", "Online rooms aren't ready yet. You can play alone for now.", 34, TextAnchor.MiddleLeft, UiTheme.Gold,
                TopLeft, TopLeft, new Vector2(0f, 0.5f), new Vector2(Left + 70f, -762f), new Vector2(900f, 60f));
        }

        void BuildCharacter(RectTransform safe)
        {
            character = Page(safe, "Character", "Pick a colour. You keep it for every round.");
            pickerPlace = UiFactory.Pinned(character, "Picker", TopLeft, new Vector2(Left, -250f), new Vector2(ColorPicker.Width, ColorPicker.Height));
        }

        void BuildSettings(RectTransform safe, TouchControls touch)
        {
            settings = Page(safe, "Settings", "Saved on this phone.");
            SettingsPanel.Build(settings, touch, TopLeft, new Vector2(Left + 430f, -280f), 860f);
        }

        public void Open()
        {
            gameObject.SetActive(true);
            group.alpha = 0f;
            Show(home);
        }

        public void Close() => gameObject.SetActive(false);

        void Show(RectTransform page)
        {
            foreach (var each in new[] { home, multiplayer, character, settings })
            {
                each.gameObject.SetActive(each == page);
            }
            BackButton.gameObject.SetActive(page != home);
            if (page == character)
            {
                picker.PlaceIn(pickerPlace);
            }
            firstSlot.color = PlayerColors.Palette[session.Colors.Of(session.LocalPlayer.PlayerId)].ToUnity();
        }

        void Update()
        {
            group.alpha = Mathf.MoveTowards(group.alpha, 1f, Time.unscaledDeltaTime * 1.6f);
        }
    }
}
