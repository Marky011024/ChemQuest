using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

// Shared formative BOW learning check for all three Stage 1 levels.
// The level is only recorded as completed after both questions are answered.
public sealed class Stage1BowLearningCheck : MonoBehaviour
{
    private readonly Color navy = new Color32(24, 45, 77, 255);
    private readonly Color dark = new Color32(10, 30, 56, 255);
    private readonly Color teal = new Color32(15, 139, 149, 255);
    private readonly Color muted = new Color32(69, 94, 136, 255);
    private readonly Color gold = new Color32(255, 191, 74, 255);

    private GameObject overlay;
    private TextMeshProUGUI questionLabel, tipLabel;
    private TextMeshProUGUI[] answerLabels;
    private Action<bool> onFinished;
    private int stageLevel, questionIndex, mistakes;
    private int wrongAnswersThisQuestion;
    private bool activeCheck;
    private Question[] lockedQuestions;
    private TMP_FontAsset fallbackFont;
    private Canvas displayCanvas;

    private struct Question
    {
        public string prompt, optionA, optionB, hint, explanation;
        public int correct;
        public Question(string p, string a, string b, int c, string h, string e)
        {
            prompt=p; optionA=a; optionB=b; correct=c; hint=h; explanation=e;
        }
    }

    private static readonly Question[] level1Questions =
    {
        new Question(
            "In the zinc and hydrochloric acid experiment, what shows that a chemical reaction happened?",
            "Gas bubbles formed", "The container changed position", 0,
            "HINT: Look for evidence that a new substance was produced.",
            "Gas formation is evidence that a chemical reaction occurred."),
        new Question(
            "What gas is produced when zinc reacts with hydrochloric acid?",
            "Oxygen gas", "Hydrogen gas", 1,
            "HINT: A reactive metal and an acid often release this gas.",
            "Zinc and hydrochloric acid produce hydrogen gas and zinc chloride.")
    };
    private static readonly Question[] level2Questions =
    {
        new Question(
            "The temperature rises during an experiment. What type of energy change occurred?",
            "Exothermic: heat released", "Endothermic: heat absorbed", 0,
            "HINT: A temperature increase indicates heat release.",
            "An exothermic reaction releases heat to its surroundings."),
        new Question(
            "What observation indicates a new substance formed when copper sulfate reacts with sodium hydroxide?",
            "Only the liquid was stirred", "A blue precipitate formed", 1,
            "HINT: A precipitate is a new insoluble solid.",
            "The blue copper(II) hydroxide precipitate is evidence of a chemical reaction.")
    };

    private static readonly Question[] level3Questions =
    {
        new Question(
            "What causes limewater to turn milky when carbon dioxide is bubbled through it?",
            "A calcium carbonate precipitate forms",
            "The carbon dioxide disappears without reacting", 0,
            "HINT: A new insoluble solid appears in the liquid.",
            "Carbon dioxide reacts with limewater to form insoluble calcium carbonate."),
        new Question(
            "What do you observe when calcium carbonate forms in the limewater test?",
            "The water becomes clearer", "A cloudy white solid appears", 1,
            "HINT: The newly formed solid makes the liquid look cloudy.",
            "The white precipitate makes limewater appear milky.")
    };

    public void Begin(int level, TMP_FontAsset font, Canvas canvas, Action<bool> finished)
    {
        if(activeCheck)return;
        stageLevel=Mathf.Clamp(level,1,3);
        fallbackFont=font!=null?font:TMP_Settings.defaultFontAsset;
        displayCanvas=canvas;
        onFinished=finished;
        questionIndex=0;
        mistakes=0;
        wrongAnswersThisQuestion=0;
        // Snapshot for this attempt. Later cloud updates cannot alter an active check.
        lockedQuestions=ChemQuestBowSnapshot.TryLoad(1,stageLevel);
        EnsureUI();
        if(overlay==null)
        {
            Debug.LogError("Stage 1 BOW check could not find a Canvas; completion was not saved.");
            return;
        }
        activeCheck=true;
        overlay.SetActive(true);
        overlay.transform.SetAsLastSibling();
        ShowQuestion();
    }

    private void EnsureUI()
    {
        if(overlay!=null)return;
        var canvas=displayCanvas!=null?displayCanvas:GetComponentInParent<Canvas>();
        if(canvas==null) canvas=FindFirstObjectByType<Canvas>();
        if(canvas==null)return;
        overlay=MakeImage("Stage1BowLearningCheck",canvas.transform,
            new Color32(3,12,28,225)).gameObject;
        var full=overlay.GetComponent<RectTransform>();
        full.anchorMin=Vector2.zero;full.anchorMax=Vector2.one;
        full.offsetMin=Vector2.zero;full.offsetMax=Vector2.zero;
        var panel=MakeImage("BowCard",overlay.transform,navy);
        SetRect(panel.rectTransform,Vector2.zero,new Vector2(810,430));
        MakeText("Title",panel.transform,"BOW LEARNING CHECK",31,gold,
            new Vector2(0,153),new Vector2(765,52));
        MakeText("Description",panel.transform,
            "Answer two questions about the chemistry you just explored.",17,Color.white,
            new Vector2(0,105),new Vector2(770,35));
        questionLabel=MakeText("Question",panel.transform,"",22,Color.white,
            new Vector2(0,13),new Vector2(744,102));
        tipLabel=MakeText("LearningHint",panel.transform,"",15,gold,
            new Vector2(0,-73),new Vector2(750,47));
        answerLabels=new TextMeshProUGUI[2];
        MakeAnswer(panel.transform,0,new Vector2(-188,-146),teal);
        MakeAnswer(panel.transform,1,new Vector2(188,-146),muted);
        overlay.SetActive(false);
    }

    private Image MakeImage(string name,Transform parent,Color color)
    {
        var obj=new GameObject(name,typeof(RectTransform),typeof(CanvasRenderer),typeof(Image));
        obj.transform.SetParent(parent,false);
        var image=obj.GetComponent<Image>();
        image.color=color;
        image.raycastTarget=true;
        return image;
    }

    private static void SetRect(RectTransform rect,Vector2 center,Vector2 size)
    {
        rect.anchorMin=rect.anchorMax=new Vector2(.5f,.5f);
        rect.pivot=new Vector2(.5f,.5f);
        rect.anchoredPosition=center;
        rect.sizeDelta=size;
    }

    private TextMeshProUGUI MakeText(string name,Transform parent,string text,int size,
        Color color,Vector2 center,Vector2 dimensions)
    {
        var obj=new GameObject(name,typeof(RectTransform),typeof(CanvasRenderer),typeof(TextMeshProUGUI));
        obj.transform.SetParent(parent,false);
        SetRect(obj.GetComponent<RectTransform>(),center,dimensions);
        var label=obj.GetComponent<TextMeshProUGUI>();
        label.font=fallbackFont;
        label.text=text;
        label.color=color;
        label.fontSize=size;
        label.enableAutoSizing=false;
        label.textWrappingMode=TextWrappingModes.Normal;
        label.alignment=TextAlignmentOptions.Center;
        label.overflowMode=TextOverflowModes.Ellipsis;
        label.raycastTarget=false;
        return label;
    }

    private void MakeAnswer(Transform parent,int index,Vector2 center,Color color)
    {
        var image=MakeImage("BowAnswer"+index,parent,color);
        SetRect(image.rectTransform,center,new Vector2(354,65));
        var btn=image.gameObject.AddComponent<Button>();
        int choice=index;
        btn.onClick.AddListener(()=>Answer(choice));
        answerLabels[index]=MakeText("Label",image.transform,"",17,Color.white,
            Vector2.zero,new Vector2(336,59));
    }

    private Question Current => (lockedQuestions??(stageLevel==1?level1Questions:stageLevel==2?level2Questions:level3Questions))[questionIndex];

    [Serializable] private class SyncedQuestions { public int schema; public string version; public SyncedQuestion[] items; }
    [Serializable] private class SyncedQuestion
    {
        public int order; public string prompt; public string a; public string b;
        public int correct; public string hint; public string explanation;
    }
    private static class ChemQuestBowSnapshot
    {
        public static string KeyFor(int stage,int level) { return "ChemQuestBowS"+stage+"L"+level+"SnapshotV1"; }
        public static Question[] TryLoad(int stage,int level)
        {
            try
            {
                var raw=PlayerPrefs.GetString(KeyFor(stage,level),"");
                if(string.IsNullOrEmpty(raw))return null;
                var data=JsonUtility.FromJson<SyncedQuestions>(raw);
                if(data==null||data.schema!=1||data.items==null||data.items.Length!=2||
                   string.IsNullOrWhiteSpace(data.version))return null;
                var array=new Question[2];
                for(int i=0;i<2;i++)
                {
                    var q=data.items[i];
                    if(q==null||q.order!=i+1||q.correct<0||q.correct>1||
                       string.IsNullOrWhiteSpace(q.prompt)||string.IsNullOrWhiteSpace(q.a)||
                       string.IsNullOrWhiteSpace(q.b)||string.IsNullOrWhiteSpace(q.hint)||
                       string.IsNullOrWhiteSpace(q.explanation))return null;
                    array[i]=new Question(q.prompt,q.a,q.b,q.correct,q.hint,q.explanation);
                }
                Debug.Log("ChemQuest BOW: using approved cached snapshot "+data.version);
                return array;
            }
            catch(Exception e)
            {
                Debug.LogWarning("ChemQuest BOW: invalid cache, using original questions. "+e.Message);
                return null;
            }
        }
    }

    public static bool TryCacheApproved(int stage,int level,string json)
    {
        try
        {
            var data=JsonUtility.FromJson<SyncedQuestions>(json);
            if(data==null||data.schema!=1||data.items==null||data.items.Length!=2||
               string.IsNullOrWhiteSpace(data.version))return false;
            for(int i=0;i<2;i++)
            {
                var q=data.items[i];
                if(q==null||q.order!=i+1||q.correct<0||q.correct>1||
                   string.IsNullOrWhiteSpace(q.prompt)||string.IsNullOrWhiteSpace(q.a)||
                   string.IsNullOrWhiteSpace(q.b)||string.IsNullOrWhiteSpace(q.hint)||
                   string.IsNullOrWhiteSpace(q.explanation)||string.Equals(q.a.Trim(),q.b.Trim(),StringComparison.OrdinalIgnoreCase))
                    return false;
            }
            if(stage<1||stage>5||level<1||level>3)return false;
            PlayerPrefs.SetString(ChemQuestBowSnapshot.KeyFor(stage,level),json);
            PlayerPrefs.Save();
            return true;
        }
        catch(Exception){return false;}
    }

    // Available to future Stage 2–5 BOW screens; does not change their current gameplay.
    public static bool HasApprovedSnapshot(int stage,int level)
    {
        if(stage<1||stage>5||level<1||level>3)return false;
        return ChemQuestBowSnapshot.TryLoad(stage,level)!=null;
    }

    private void ShowQuestion()
    {
        var q=Current;
        questionLabel.text=q.prompt;
        answerLabels[0].text=q.optionA;
        answerLabels[1].text=q.optionB;
        tipLabel.text="";
    }

    private void ShowRetryLevelPopup(bool hasEnergy)
    {
        activeCheck=false;
        onFinished=null;
        overlay.transform.Find("BowCard").gameObject.SetActive(false);

        var panel=MakeImage("BowRetryLevelPopup",overlay.transform,navy);
        SetRect(panel.rectTransform,Vector2.zero,new Vector2(810,390));
        MakeText("Title",panel.transform,hasEnergy ? "LEVEL FAILED" : "OUT OF ENERGY",
            31,gold,new Vector2(0,119),new Vector2(765,52));
        MakeText("Message",panel.transform,
            hasEnergy ? "Two incorrect answers. You lost 1 energy. Retry the level to continue." :
                "You lost 1 energy. Wait for energy to regenerate before retrying.",
            22,Color.white,new Vector2(0,18),new Vector2(710,92));

        var action=MakeImage("RetryAction",panel.transform,teal);
        var size=new Vector2(390,65);
        SetRect(action.rectTransform,new Vector2(0,-111),size);
        MakeText("Label",action.transform,hasEnergy ? "RETRY LEVEL" : "LEVEL SELECTION",
            20,Color.white,Vector2.zero,size);
        action.gameObject.AddComponent<Button>().onClick.AddListener(() =>
        {
            if (hasEnergy && EnergyManager.Instance != null && EnergyManager.Instance.HasEnergy)
                SceneManager.LoadScene(SceneManager.GetActiveScene().name);
            else
                SceneManager.LoadScene("Stage1LevelSelection");
        });
    }

    private void Answer(int choice)
    {
        if(!activeCheck || overlay==null || !overlay.activeSelf)return;
        var q=Current;
        if (EnergyManager.Instance != null && !EnergyManager.Instance.HasEnergy) return;
        bool wrongAnswer = choice!=q.correct;
        using var recordedAnswer = ChemQuestQuizRecord.RecordAnswer(1, stageLevel, questionIndex, !wrongAnswer);
        if (wrongAnswer)
        {
            ChemQuestSoundtrack.Wrong();
            mistakes++;
            if (stageLevel == 1) Level1AttemptManager.RecordFirstClearMistake();
            wrongAnswersThisQuestion++;
            if (wrongAnswersThisQuestion == 1)
            {
                tipLabel.text="";
                ChemQuestHintPopup.Show(q.hint);
                return;
            }

            var energy=EnergyManager.Instance;
            if (energy == null || !energy.LoseEnergy())
            {
                tipLabel.text="Unable to retry while energy is unavailable.";
                return;
            }

            ShowRetryLevelPopup(energy.HasEnergy);
            return;
        }
        ChemQuestSoundtrack.Correct();
        wrongAnswersThisQuestion=0;
        questionIndex++;
        if(questionIndex<2)
        {
            ShowQuestion();
            return;
        }
        activeCheck=false;
        overlay.SetActive(false);
        var finished=onFinished;
        onFinished=null;
        if(finished!=null)finished(mistakes>0);
    }
}
