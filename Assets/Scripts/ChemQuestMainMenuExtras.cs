using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using TMPro;

// Matches the ChemQuest manuscript Title Screen & Main Menu wireframe:
// profile badge at top-left, certificate trophy top-right,
// game logo and three stacked buttons centered on the Academy artwork.
// All assets below remain editable native Unity UI elements.
public class ChemQuestMainMenuExtras : MonoBehaviour
{
    private static readonly Color Navy = new Color32(9,31,58,246);
    private static readonly Color MidNavy = new Color32(23,52,84,245);
    private static readonly Color Teal = new Color32(23,130,151,255);
    private static readonly Color Gold = new Color32(248,200,105,255);
    private GameObject settingsPanel;
    private GameObject profilePanel;
    private TMP_Text feedback;
    private static readonly string[] StageTitles =
    {
        "Catalyst Chronicles", "Ion Forge", "Orbital Overlap", "Electron Ocean", "Element Crucible"
    };
    private Transform achievementsPanel;
    private Transform testResultsButton, testResultsPanel, preTestResults, postTestResults;
    private Transform menuRoot;

    private void Start()
    {
        Build();
        HideLegacyButtonsForPlay();
        ChemQuestAudioSettings.Apply();
        // Before any first-time gameplay, require the unassisted baseline test.
        var assessment=GetComponent<ChemQuestAssessmentGate>();
        if(assessment==null)assessment=gameObject.AddComponent<ChemQuestAssessmentGate>();
        assessment.OpenPreIfNeeded();
    }

    public void Build()
    {
        var overlay=GameObject.Find("ChemQuestMenuOverlay");
        if(overlay==null)
        {
            overlay=new GameObject("ChemQuestMenuOverlay",typeof(RectTransform),
                typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));
        }
        var canvas=overlay.GetComponent<Canvas>();
        canvas.renderMode=RenderMode.ScreenSpaceOverlay;
        canvas.overrideSorting=true;
        canvas.sortingOrder=200;
        var scaler=overlay.GetComponent<CanvasScaler>();
        scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution=new Vector2(1280,720);
        scaler.matchWidthOrHeight=1f;
        EnsureEventSystem();

        Transform root=overlay.transform.Find("ChemQuestManuscriptMenu");
        if(root==null)
        {
            root=Panel(overlay.transform,"ChemQuestManuscriptMenu",Vector2.zero,
                new Vector2(1280,720),new Color32(0,0,0,0)).transform;
            // Decorative center plaque leaves the illustrated Academy visible.
            Panel(root,"LogoBackdrop",new Vector2(0,154),new Vector2(670,133),Navy);
            Label(root,"ChemQuestLogo","CHEMQUEST",new Vector2(0,181),
                new Vector2(620,58),47,Gold);
            Label(root,"Tagline","EXPLORE  |  LEARN  |  DISCOVER",new Vector2(0,131),
                new Vector2(620,36),20,Color.white);
            Panel(root,"MenuBackdrop",new Vector2(0,-83),new Vector2(470,276),
                new Color32(11,34,59,234));
            AddButton(root,"StartButton","START  /  ENTER ACADEMY",
                new Vector2(0,4),new Vector2(420,68),Teal);
            AddButton(root,"ContinueButton","CONTINUE",
                new Vector2(0,-81),new Vector2(420,68),MidNavy);
            AddButton(root,"SettingsButton","SETTINGS",
                new Vector2(0,-166),new Vector2(420,68),MidNavy);
            Panel(root,"PlayerBadge",new Vector2(-484,296),
                new Vector2(270,64),Navy);
            Label(root,"PlayerName","PLAYER",new Vector2(-484,304),
                new Vector2(258,32),17,Gold);
            Label(root,"ProgressBadge","CHEMISTRY EXPLORER",
                new Vector2(-484,281),new Vector2(258,22),13,Color.white);
            AddButton(root,"AchievementsButton","ACHIEVEMENTS",
                new Vector2(469,296),new Vector2(296,64),MidNavy);
            Label(root,"FooterText","CHEMQUEST  |  CHEMICAL BONDING ADVENTURE",
                new Vector2(0,-328),new Vector2(860,25),15,Color.white);
        }

        // An invisible button over the existing upper-left PLAYER badge.
        // Keep the current labels and visual design unchanged.
        if(root.Find("ProfileOpenButton")==null)
        {
            var profileHit=Panel(root,"ProfileOpenButton",
                new Vector2(-484,296),new Vector2(270,64),
                new Color32(0,0,0,0));
            profileHit.raycastTarget=true;
            profileHit.gameObject.AddComponent<Button>().targetGraphic=profileHit;
        }

        Transform profileRoot=overlay.transform.Find("ChemQuestProfilePanel");
        if(profileRoot==null)
            profileRoot=CreateProfilePanel(overlay.transform).transform;
        profilePanel=profileRoot.gameObject;

        Transform panel=overlay.transform.Find("ChemQuestSettingsPanel");
        // Upgrade old serialized settings UI once during Editor installation.
        // The previous Slider's centered fill anchors caused oversize bars.
        if(panel!=null && panel.Find("SettingsCard")==null)
        {
            if(Application.isPlaying)Destroy(panel.gameObject);
            else DestroyImmediate(panel.gameObject);
            panel=null;
        }
        if(panel==null)panel=CreateSettingsPanel(overlay.transform).transform;
        settingsPanel=panel.gameObject;
        Transform message=overlay.transform.Find("ChemQuestNavigationFeedback");
        if(message==null)message=Label(overlay.transform,"ChemQuestNavigationFeedback","",
            new Vector2(0,-269),new Vector2(900,32),16,Gold).transform;
        feedback=message.GetComponent<TMP_Text>();

        // Handles buttons generated in Edit Mode where runtime click events cannot persist.
        Bind(root,"StartButton",()=>Open("StageSelection"));
        var continueLabel = root.Find("ContinueButton/Label")?.GetComponent<TMP_Text>();
        if (continueLabel != null) continueLabel.text = "CONTINUE";
        Bind(root, "ContinueButton", ContinueGame);
        Bind(root,"SettingsButton",()=>Settings(true));
        BuildAchievements(overlay.transform);
        Bind(root, "AchievementsButton", ShowAchievements);
        BuildTestResults(root);
        Bind(root,"ProfileOpenButton",()=>Profile(true));
        Bind(profileRoot.Find("ProfileCard"),"ProfileCloseButton",()=>Profile(false));
        Bind(profileRoot.Find("ProfileCard"),"ProfileLogoutButton",LogOut);
        var card=panel.Find("SettingsCard");
        EnsureMuteStatus(card);
        UpdateMuteStatus(card);
        Bind(card,"CloseButton",()=>Settings(false));
        var music=card?.Find("MusicVolume")?.GetComponent<Slider>();
        var sfx=card?.Find("SFXVolume")?.GetComponent<Slider>();
        // Repair handles in already-installed scenes without requiring rebuild.
        if(music!=null && music.handleRect!=null)
        {
            var image=music.handleRect.GetComponent<Image>();
            if(image!=null)image.raycastTarget=true;
        }
        if(sfx!=null && sfx.handleRect!=null)
        {
            var image=sfx.handleRect.GetComponent<Image>();
            if(image!=null)image.raycastTarget=true;
        }
        if(music!=null)
        {
            music.onValueChanged.RemoveAllListeners();
            music.SetValueWithoutNotify(ChemQuestAudioSettings.Music);
            music.onValueChanged.AddListener(ChemQuestAudioSettings.SetMusic);
        }
        if(sfx!=null)
        {
            sfx.onValueChanged.RemoveAllListeners();
            sfx.SetValueWithoutNotify(ChemQuestAudioSettings.Sfx);
            sfx.onValueChanged.AddListener(ChemQuestAudioSettings.SetSfx);
        }
        Bind(card,"MuteButton",()=>{
            ChemQuestAudioSettings.ToggleMute();
            if(music!=null)music.SetValueWithoutNotify(ChemQuestAudioSettings.Music);
            if(sfx!=null)sfx.SetValueWithoutNotify(ChemQuestAudioSettings.Sfx);
            UpdateMuteStatus(card);
        });
        var nameText=root.Find("PlayerName")?.GetComponent<TMP_Text>();
        if(nameText!=null)nameText.text="PLAYER: "+PlayerPrefs.GetString("StudentName","STUDENT").ToUpperInvariant();
        settingsPanel.SetActive(false);
        profilePanel.SetActive(false);
        // Old quick-nav layout is replaced by the manuscript-centered design.
        var legacy=overlay.transform.Find("ChemQuestQuickNavigation");
        if(legacy!=null)legacy.gameObject.SetActive(false);
    }

    private void BuildTestResults(Transform root)
    {
        const string entry = "TestResultsButton";
        const string pre = "PreTestResultsButton", post = "PostTestResultsButton";
        root.Find(pre)?.gameObject.SetActive(false);
        root.Find(post)?.gameObject.SetActive(false);

        if (root.Find(entry) == null)
            AddButton(root, entry, "TEST RESULTS", new Vector2(0, -251), new Vector2(420, 68), MidNavy);
        testResultsButton = root.Find(entry);
        var resultsRect = (RectTransform)testResultsButton;
        resultsRect.anchoredPosition = new Vector2(0, -251);
        resultsRect.sizeDelta = new Vector2(420, 68);
        ((RectTransform)resultsRect.Find("Label")).sizeDelta = resultsRect.sizeDelta;
        menuRoot = root;
        ApplyCenteredMenuStyle(root);

        testResultsPanel = root.parent.Find("TestResultsPanel");
        if (testResultsPanel == null)
        {
            var shade = Panel(root.parent, "TestResultsPanel", Vector2.zero, Vector2.zero, Navy);
            shade.rectTransform.anchorMin = Vector2.zero;
            shade.rectTransform.anchorMax = Vector2.one;
            shade.raycastTarget = true;
            testResultsPanel = shade.transform;
            Label(testResultsPanel, "Heading", "TEST RESULTS", new Vector2(0, 263),
                new Vector2(840, 65), 36, Gold);
            AddButton(testResultsPanel, "BackButton", "BACK", new Vector2(0, -278),
                new Vector2(200, 48), MidNavy);
            Panel(testResultsPanel, "ResultsCard", Vector2.zero, new Vector2(720, 300), MidNavy);
            AddButton(testResultsPanel, pre, "PRE-TEST", new Vector2(0, 58), new Vector2(632, 78), Teal);
            AddButton(testResultsPanel, post, "POST-TEST", new Vector2(0, -58), new Vector2(632, 78), Teal);
        }

        preTestResults = testResultsPanel.Find(pre);
        postTestResults = testResultsPanel.Find(post);
        Bind(testResultsPanel, pre, () => GetComponent<ChemQuestAssessmentGate>()?.OpenResults(false));
        Bind(testResultsPanel, post, () => GetComponent<ChemQuestAssessmentGate>()?.OpenResults(true));
        Bind(testResultsPanel, "BackButton", () => testResultsPanel.gameObject.SetActive(false));
        Bind(root, entry, () =>
        {
            RefreshTestResults();
            testResultsPanel.SetAsLastSibling();
            testResultsPanel.gameObject.SetActive(true);
        });
        testResultsPanel.gameObject.SetActive(false);
        RefreshTestResults();
    }

    internal void RefreshTestResults()
    {
        bool pre = ChemQuestAssessmentGate.PreCompleted;
        bool post = ChemQuestAssessmentGate.PostCompleted;
        bool showEntry = pre || post;
        if (testResultsButton != null) testResultsButton.gameObject.SetActive(showEntry || !Application.isPlaying);
        if (menuRoot != null)
        {
            bool threeShortcuts = showEntry || !Application.isPlaying;
            PositionShortcut(menuRoot, "AchievementsButton", threeShortcuts ? -245 : -123);
            PositionShortcut(menuRoot, "SettingsButton", threeShortcuts ? 245 : 123);
        }
        UpdateResultRow(preTestResults, pre, post ? 58 : 0, "PRE-TEST", ChemQuestAssessmentGate.PreScore);
        UpdateResultRow(postTestResults, post, pre ? -58 : 0, "POST-TEST", ChemQuestAssessmentGate.PostScore);
    }

    private static void ApplyCenteredMenuStyle(Transform root)
    {
        foreach (string name in new[] {"LogoBackdrop", "Tagline", "MenuBackdrop", "FooterText"})
            root.Find(name)?.gameObject.SetActive(false);

        var logo = root.Find("ChemQuestLogoArtwork")?.GetComponent<RawImage>();
        if (logo == null)
        {
            var texture = Resources.Load<Texture2D>("ChemQuestMenuLogo");
            if (texture != null)
            {
                var rect = Rect(root, "ChemQuestLogoArtwork", new Vector2(0, 198),
                    new Vector2(510, 510f * texture.height / texture.width));
                logo = rect.gameObject.AddComponent<RawImage>();
                logo.texture = texture;
                logo.raycastTarget = false;
            }
        }
        if (logo != null) root.Find("ChemQuestLogo")?.gameObject.SetActive(false);

        var buttonSprite = Resources.Load<Sprite>("ChemQuestMenuButton");
        StyleMenuButton(root.Find("StartButton"), new Vector2(0, 4), new Vector2(490, 82), buttonSprite);
        StyleMenuButton(root.Find("ContinueButton"), new Vector2(0, -96), new Vector2(490, 82), buttonSprite);
        StyleMenuButton(root.Find("AchievementsButton"), new Vector2(-245, -222), new Vector2(229, 66), buttonSprite);
        StyleMenuButton(root.Find("TestResultsButton"), new Vector2(0, -222), new Vector2(229, 66), buttonSprite);
        StyleMenuButton(root.Find("SettingsButton"), new Vector2(245, -222), new Vector2(229, 66), buttonSprite);

        AddShortcutIcon(root.Find("AchievementsButton"), "Trophy");
        AddShortcutIcon(root.Find("TestResultsButton"), "Clipboard");
        AddShortcutIcon(root.Find("SettingsButton"), "Gear");

        var badge = root.Find("PlayerBadge")?.GetComponent<Image>();
        if (badge != null && buttonSprite != null)
        {
            badge.sprite = buttonSprite;
            badge.type = Image.Type.Sliced;
            badge.color = Color.white;
        }
        if (badge != null && AddMenuIcon(badge.transform, "Profile", new Vector2(-105, 0), 31))
        {
            foreach (string name in new[] {"PlayerName", "ProgressBadge"})
            {
                if (root.Find(name) is not RectTransform text) continue;
                text.anchoredPosition = new Vector2(-464, text.anchoredPosition.y);
                text.sizeDelta = new Vector2(209, text.sizeDelta.y);
            }
        }
    }

    private static void StyleMenuButton(Transform item, Vector2 position, Vector2 size, Sprite sprite)
    {
        if (item is not RectTransform rect) return;
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        var button = rect.GetComponent<Button>();
        var image = rect.GetComponent<Image>();
        if (image != null)
        {
            image.color = sprite == null ? new Color32(9, 31, 58, 255) : Color.white;
            if (sprite != null)
            {
                image.sprite = sprite;
                image.type = Image.Type.Sliced;
            }
        }
        if (button != null)
        {
            var colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color32(227, 239, 255, 255);
            colors.pressedColor = new Color32(187, 206, 229, 255);
            button.colors = colors;
        }

        var label = rect.Find("Label")?.GetComponent<TMP_Text>();
        if (label == null) return;
        label.rectTransform.anchoredPosition = Vector2.zero;
        label.rectTransform.sizeDelta = size - new Vector2(24, 12);
        label.color = new Color32(255, 246, 224, 255);
        label.fontStyle |= FontStyles.Bold;
        label.fontSizeMax = size.y > 70 ? 29 : 22;
    }

    private static void AddShortcutIcon(Transform button, string icon)
    {
        if (button == null || !AddMenuIcon(button, icon, new Vector2(-89, 0), 29)) return;
        if (button.Find("Label") is not RectTransform label) return;
        label.anchoredPosition = new Vector2(17, 0);
        label.sizeDelta = new Vector2(164, 54);
    }

    private static bool AddMenuIcon(Transform parent, string icon, Vector2 position, float size)
    {
        if (parent.Find("Icon") != null) return true;
        var texture = Resources.Load<Texture2D>("ChemQuestMenu" + icon);
        if (texture == null) return false;
        var rect = Rect(parent, "Icon", position, new Vector2(size, size));
        var image = rect.gameObject.AddComponent<RawImage>();
        image.texture = texture;
        image.raycastTarget = false;
        return true;
    }

    private static void PositionShortcut(Transform root, string name, float x)
    {
        if (root.Find(name) is RectTransform rect)
            rect.anchoredPosition = new Vector2(x, -222);
    }

    private static void UpdateResultRow(Transform row, bool completed, float y, string title, string scoreKey)
    {
        if (row == null) return;
        row.gameObject.SetActive(completed);
        if (!completed) return;
        ((RectTransform)row).anchoredPosition = new Vector2(0, y);
        int score = PlayerPrefs.GetInt(scoreKey);
        row.Find("Label").GetComponent<TMP_Text>().text =
            $"{title}     •     {score}/{ChemQuestAssessmentGate.ItemCount}";
    }

    private void BuildAchievements(Transform overlay)
    {
        achievementsPanel = overlay.Find("AchievementsPanel");
        if (achievementsPanel != null && achievementsPanel.Find("CertificateCardGrid") == null)
        {
            achievementsPanel.gameObject.SetActive(false);
            achievementsPanel.name = "LegacyAchievementsPanel";
            if (Application.isPlaying) Destroy(achievementsPanel.gameObject);
            else DestroyImmediate(achievementsPanel.gameObject);
            achievementsPanel = null;
        }

        if (achievementsPanel == null)
        {
            var shade = Panel(overlay, "AchievementsPanel", Vector2.zero,
                new Vector2(1280, 720), new Color32(6, 17, 34, 230));
            shade.rectTransform.anchorMin = Vector2.zero;
            shade.rectTransform.anchorMax = Vector2.one;
            shade.rectTransform.sizeDelta = Vector2.zero;
            shade.raycastTarget = true;

            achievementsPanel = shade.transform;
            Label(achievementsPanel, "Heading", "ACHIEVEMENTS", new Vector2(0, 258),
                new Vector2(920, 62), 42, Gold);
            var grid = Rect(achievementsPanel, "CertificateCardGrid", Vector2.zero,
                new Vector2(1060, 400));
            for (int index = 0; index <= StageTitles.Length; index++)
            {
                bool mastery = index == StageTitles.Length;
                string cardName = mastery ? "OverallCertificateButton" : "Stage" + (index + 1) + "CertificateButton";
                string category = mastery ? "FINAL AWARD" : "STAGE " + (index + 1);
                string title = mastery ? "Chemical Mastery" : StageTitles[index];
                Vector2 position = new Vector2((index % 3 - 1) * 347, 108 - index / 3 * 192);
                CreateCertificateCard(grid, cardName, category, title, position, mastery);
            }

            AddButton(achievementsPanel, "BackButton", "BACK", new Vector2(0, -245),
                new Vector2(196, 54), MidNavy);
        }

        var cards = achievementsPanel.Find("CertificateCardGrid");
        for (int stage = 1; stage <= StageTitles.Length; stage++)
        {
            int selectedStage = stage;
            Bind(cards, "Stage" + stage + "CertificateButton",
                () => ShowStageCertificate(selectedStage));
        }

        Bind(cards, "OverallCertificateButton", () => Open("ChemQuestCertificate"));
        Bind(achievementsPanel, "BackButton", () => achievementsPanel.gameObject.SetActive(false));
        achievementsPanel.gameObject.SetActive(false);
    }

    private static void CreateCertificateCard(Transform grid, string name, string category,
        string title, Vector2 position, bool mastery)
    {
        Color accent = mastery ? new Color32(89, 224, 219, 255) : Gold;
        var frame = Panel(grid, name, position, new Vector2(325, 172), accent);
        frame.raycastTarget = true;
        var surface = Panel(frame.transform, "CardSurface", Vector2.zero,
            new Vector2(321, 168), mastery ? new Color32(14, 59, 75, 255) : MidNavy);
        var button = frame.gameObject.AddComponent<Button>();
        button.targetGraphic = surface;

        Panel(frame.transform, "Accent", new Vector2(0, 79), new Vector2(321, 6), accent);
        Label(frame.transform, "Category", category, new Vector2(0, 48),
            new Vector2(290, 28), 18, accent);
        Label(frame.transform, "Title", title, new Vector2(0, 9),
            new Vector2(300, 44), 29, Color.white);
        var action = Panel(frame.transform, "ActionStrip", new Vector2(0, -51),
            new Vector2(289, 36), new Color32(10, 33, 57, 255));
        Label(action.transform, "Status", mastery ? "OPEN CERTIFICATE" : "LOCKED", Vector2.zero,
            new Vector2(280, 33), 18, accent);
    }

    private void ShowAchievements()
    {
        var grid = achievementsPanel.Find("CertificateCardGrid");
        for (int stage = 1; stage <= StageTitles.Length; stage++)
        {
            var card = grid.Find("Stage" + stage + "CertificateButton");
            bool earned = ChemQuestStudentProgress.IsStageComplete(stage);
            var button = card.GetComponent<Button>();
            button.interactable = earned;
            var colors = button.colors;
            colors.disabledColor = Color.white;
            button.colors = colors;

            Color accent = earned ? Gold : new Color32(143, 166, 190, 255);
            card.GetComponent<Image>().color = accent;
            card.Find("Accent").GetComponent<Image>().color = accent;
            card.Find("Category").GetComponent<TMP_Text>().color = accent;
            var status = card.Find("ActionStrip/Status").GetComponent<TMP_Text>();
            status.text = earned ? "VIEW CERTIFICATE" : "LOCKED";
            status.color = accent;
        }

        achievementsPanel.SetAsLastSibling();
        achievementsPanel.gameObject.SetActive(true);
    }

    private static string StageHeading(int stage) => "Stage " + stage + "  •  " + StageTitles[stage - 1];

    private void ShowStageCertificate(int stage)
    {
        if (!ChemQuestStudentProgress.IsStageComplete(stage))
            return;

        if (Application.CanStreamedLevelBeLoaded("ChemQuestCertificate"))
            ChemQuestCertificate.OpenStageCertificate(stage, StageHeading(stage));
    }

    private static void EnsureEventSystem()
    {
        var es=FindFirstObjectByType<EventSystem>();
        if(es==null)
        {
            new GameObject("EventSystem",typeof(EventSystem),typeof(InputSystemUIInputModule));
        }
        else if(es.GetComponent<BaseInputModule>()==null)
        {
            es.gameObject.AddComponent<InputSystemUIInputModule>();
        }
    }

    private static RectTransform Rect(Transform parent,string name,Vector2 pos,Vector2 size)
    {
        var go=new GameObject(name,typeof(RectTransform));
        go.transform.SetParent(parent,false);
        var r=go.GetComponent<RectTransform>();
        r.anchorMin=r.anchorMax=new Vector2(.5f,.5f);
        r.anchoredPosition=pos;
        r.sizeDelta=size;
        return r;
    }
    private static Image Panel(Transform parent,string name,Vector2 pos,Vector2 size,Color color)
    {
        var r=Rect(parent,name,pos,size);
        var img=r.gameObject.AddComponent<Image>();
        img.color=color;
        img.raycastTarget=false;
        return img;
    }
    private static TMP_Text Label(Transform parent,string name,string value,
        Vector2 pos,Vector2 size,int font,Color color)
    {
        var r=Rect(parent,name,pos,size);
        var text=r.gameObject.AddComponent<TextMeshProUGUI>();
        text.text=value;
        text.color=color;
        text.fontSize=font;
        text.fontSizeMin=13;
        text.fontSizeMax=font;
        text.enableAutoSizing=true;
        text.alignment=TextAlignmentOptions.Center;
        text.raycastTarget=false;
        return text;
    }
    private static void AddButton(Transform parent,string name,string title,Vector2 pos,
        Vector2 size,Color color)
    {
        var r=Rect(parent,name,pos,size);
        var img=r.gameObject.AddComponent<Image>();img.color=color;
        var button=r.gameObject.AddComponent<Button>();button.targetGraphic=img;
        Label(r,"Label",title,Vector2.zero,size,23,Gold);
    }
    private static Slider VolumeSlider(Transform parent,string name,Vector2 pos,float initial)
    {
        var rect=Rect(parent,name,pos,new Vector2(500,46));
        // Unity Slider controls fill anchors. Use stretch children with zero
        // offsets, otherwise a 500px fill spills beyond the modal panel.
        var track=Panel(rect,"Background",Vector2.zero,
            new Vector2(480,14),new Color32(64,103,130,255));
        var fillArea=Rect(rect,"Fill Area",Vector2.zero,new Vector2(452,14));
        var fill=Panel(fillArea,"Fill",Vector2.zero,Vector2.zero,Teal);
        fill.rectTransform.anchorMin=Vector2.zero;
        fill.rectTransform.anchorMax=Vector2.one;
        fill.rectTransform.offsetMin=Vector2.zero;
        fill.rectTransform.offsetMax=Vector2.zero;
        var handleArea=Rect(rect,"Handle Slide Area",Vector2.zero,new Vector2(452,37));
        var handle=Panel(handleArea,"Handle",Vector2.zero,new Vector2(20,30),Gold);
        // GraphicRaycaster needs a raycastable target on the handle to begin dragging.
        handle.raycastTarget=true;
        var slider=rect.gameObject.AddComponent<Slider>();
        slider.fillRect=fill.rectTransform;
        slider.handleRect=handle.rectTransform;
        slider.targetGraphic=handle;
        slider.direction=Slider.Direction.LeftToRight;
        slider.minValue=0f;
        slider.maxValue=1f;
        slider.SetValueWithoutNotify(Mathf.Clamp01(initial));
        return slider;
    }
    private static GameObject CreateSettingsPanel(Transform parent)
    {
        // Fullscreen raycast-blocking scrim keeps the main menu from
        // visually competing with the settings modal.
        var overlay=Panel(parent,"ChemQuestSettingsPanel",Vector2.zero,
            new Vector2(1280,720),new Color32(3,12,27,207));
        overlay.raycastTarget=true;
        var card=Panel(overlay.transform,"SettingsCard",Vector2.zero,
            new Vector2(690,460),Navy);
        card.raycastTarget=true;
        Panel(card.transform,"GoldAccent",new Vector2(0,212),
            new Vector2(640,5),Gold);
        Label(card.transform,"SettingsHeader","AUDIO SETTINGS",
            new Vector2(0,157),new Vector2(620,56),32,Gold);
        Label(card.transform,"SettingsHint","Customize your ChemQuest experience",
            new Vector2(0,120),new Vector2(600,30),17,Color.white);
        Label(card.transform,"MusicCaption","BACKGROUND MUSIC",
            new Vector2(0,65),new Vector2(530,34),21,Color.white);
        VolumeSlider(card.transform,"MusicVolume",new Vector2(0,22),
            ChemQuestAudioSettings.Music);
        Label(card.transform,"SfxCaption","SOUND EFFECTS",
            new Vector2(0,-39),new Vector2(530,34),21,Color.white);
        VolumeSlider(card.transform,"SFXVolume",new Vector2(0,-82),
            ChemQuestAudioSettings.Sfx);
        AddButton(card.transform,"MuteButton","MUTE / UNMUTE",
            new Vector2(-157,-167),new Vector2(255,51),Teal);
        AddButton(card.transform,"CloseButton","BACK",
            new Vector2(157,-167),new Vector2(255,51),MidNavy);
        return overlay.gameObject;
    }
    private static GameObject CreateProfilePanel(Transform parent)
    {
        var overlay=Panel(parent,"ChemQuestProfilePanel",Vector2.zero,
            new Vector2(1280,720),new Color32(3,12,27,215));
        overlay.raycastTarget=true;
        var rect=overlay.rectTransform;
        rect.anchorMin=Vector2.zero;rect.anchorMax=Vector2.one;
        rect.offsetMin=Vector2.zero;rect.offsetMax=Vector2.zero;
        var card=Panel(overlay.transform,"ProfileCard",Vector2.zero,
            new Vector2(720,500),Navy);
        card.raycastTarget=true;
        Panel(card.transform,"Accent",new Vector2(0,229),
            new Vector2(668,5),Gold);
        Label(card.transform,"Title","STUDENT PROFILE",
            new Vector2(0,175),new Vector2(640,60),33,Gold);
        Label(card.transform,"Caption","Your locally saved CHEMQUEST account",
            new Vector2(0,131),new Vector2(630,36),17,Color.white);
        Panel(card.transform,"DetailsBackground",new Vector2(0,7),
            new Vector2(630,182),MidNavy);
        Label(card.transform,"NameLabel","NAME",
            new Vector2(-236,72),new Vector2(125,35),17,Gold);
        Label(card.transform,"NameValue","",
            new Vector2(54,72),new Vector2(420,44),22,Color.white);
        Label(card.transform,"SchoolLabel","SCHOOL",
            new Vector2(-236,8),new Vector2(125,35),17,Gold);
        Label(card.transform,"SchoolValue","",
            new Vector2(54,8),new Vector2(420,48),21,Color.white);
        Label(card.transform,"SectionLabel","SECTION",
            new Vector2(-236,-56),new Vector2(125,35),17,Gold);
        Label(card.transform,"SectionValue","",
            new Vector2(54,-56),new Vector2(420,44),21,Color.white);
        Label(card.transform,"LogoutInfo",
            "Logging out keeps your saved levels, scores, energy and certificate.",
            new Vector2(0,-135),new Vector2(640,45),16,Color.white);
        AddButton(card.transform,"ProfileCloseButton","BACK",
            new Vector2(-153,-199),new Vector2(270,58),MidNavy);
        AddButton(card.transform,"ProfileLogoutButton","LOG OUT",
            new Vector2(153,-199),new Vector2(270,58),Teal);
        return overlay.gameObject;
    }

    private static void ShowProfileValue(Transform card,string field,string value)
    {
        var label=card?.Find(field)?.GetComponent<TMP_Text>();
        if(label!=null)label.text=string.IsNullOrWhiteSpace(value)?"NOT PROVIDED":value;
    }

    private void Profile(bool visible)
    {
        if(profilePanel==null)return;
        if(visible)
        {
            var card=profilePanel.transform.Find("ProfileCard");
            ShowProfileValue(card,"NameValue",PlayerPrefs.GetString("StudentName",""));
            ShowProfileValue(card,"SchoolValue",PlayerPrefs.GetString("StudentSchool",""));
            ShowProfileValue(card,"SectionValue",PlayerPrefs.GetString("StudentSection",""));
            profilePanel.transform.SetAsLastSibling();
        }
        profilePanel.SetActive(visible);
    }

    private void LogOut()
    {
        // Save the live energy clock before archiving this student's progress.
        if(EnergyManager.Instance!=null)EnergyManager.Instance.RefreshEnergy();
        ChemQuestStudentProgress.LogOutActiveProfile();
        Open("StudentProfile");
    }

    private static void EnsureMuteStatus(Transform card)
    {
        if(card==null || card.Find("MuteStatus")!=null)return;
        Label(card,"MuteStatus","",new Vector2(0,-123),
            new Vector2(590,26),17,Gold);
    }
    private static void UpdateMuteStatus(Transform card)
    {
        if(card==null)return;
        EnsureMuteStatus(card);
        bool muted=ChemQuestAudioSettings.Muted;
        var indicator=card.Find("MuteStatus")?.GetComponent<TMP_Text>();
        if(indicator!=null)
        {
            indicator.text=muted?"SOUND MUTED":"SOUND ON";
            indicator.color=muted?new Color32(255,167,104,255):new Color32(110,227,202,255);
        }
        var label=card.Find("MuteButton/Label")?.GetComponent<TMP_Text>();
        if(label!=null)label.text=muted?"UNMUTE SOUND":"MUTE SOUND";
    }
    private static void Bind(Transform parent,string name,UnityEngine.Events.UnityAction action)
    {
        var button=parent?.Find(name)?.GetComponent<Button>();
        if(button==null)return;
        button.onClick.RemoveAllListeners();
        button.onClick.AddListener(action);
    }
    private void Settings(bool visible)
    {
        if(settingsPanel==null)return;
        settingsPanel.SetActive(visible);
        if(visible)
        {
            settingsPanel.transform.SetAsLastSibling();
            UpdateMuteStatus(settingsPanel.transform.Find("SettingsCard"));
        }
    }
    private void ContinueGame()
    {
        if (!ChemQuestAssessmentGate.PreCompleted)
        {
            GetComponent<ChemQuestAssessmentGate>()?.OpenPreIfNeeded();
            return;
        }

        Open(ChemQuestStudentProgress.GetContinueScene());
    }

    private void Open(string scene)
    {
        Time.timeScale=1f;
        if(!Application.CanStreamedLevelBeLoaded(scene))
        {
            if(feedback!=null)feedback.text=scene+" is not enabled in Build Settings.";
            Debug.LogError("ChemQuest: "+scene+" missing or disabled in Build Settings.");
            return;
        }
        SceneManager.LoadScene(scene);
    }
    private static void HideLegacyButtonsForPlay()
    {
        // Old MainMenu.unity still contains PlayButton and WelcomeText;
        // these are the source of the visible overlap in the screenshot.
        var mainCanvas=GameObject.Find("Canvas");
        if(mainCanvas==null)return;
        foreach(var t in mainCanvas.GetComponentsInChildren<Transform>(true))
        {
            if(t==mainCanvas.transform)continue;
            if(t.name=="PlayButton" || t.name=="WelcomeText")
                t.gameObject.SetActive(false);
        }
    }
}
