using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using TMPro;

// In-game, offline completion certificate. Certificate results come from the
// actual fifteen completed-level keys; no demo/pretend achievements.
public class ChemQuestCertificate : MonoBehaviour
{
    private const float AwardCenterX = -334f;
    private const float FinalTableCenterX = 170f;
    private const float FinalTableCenterY = -15f;
    private const float FinalTableWidth = 660f;
    private const float FinalTableRowHeight = 27f;
    private const float FinalTableHeaderHeight = 34f;
    private const float FinalTableHeight = 15 * FinalTableRowHeight + FinalTableHeaderHeight;
    private const string IssuedAtKey="ChemQuestCertificateIssuedUtc";
    private const string CodeKey="ChemQuestCertificateId";
    private Transform page;
    private GameObject controls;
    private TMP_Text status;
    private static readonly Color32 Navy=new Color32(11,26,48,255);
    private static readonly Color32 Gold=new Color32(228,183,85,255);
    private static readonly Color32 Blue=new Color32(46,133,178,255);

    private static (int Stage, string Title) pendingStage;
    private int certificateStage;
    private string stageTitle;
    private Texture2D fallbackSealTexture;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetPendingStage() => pendingStage = default;

    internal static void OpenStageCertificate(int stage, string title)
    {
        pendingStage = (stage, title);
        SceneManager.LoadScene("ChemQuestCertificate");
    }

    public static bool AllLevelsComplete()
    {
        for(int stage=1;stage<=5;stage++)
            if(!ChemQuestStudentProgress.IsStageComplete(stage))return false;
        return true;
    }
    public static void RecordIfEligible()
    {
        // A new certificate is issued only after BOTH assessments and gameplay.
        if(!AllLevelsComplete() || !ChemQuestAssessmentGate.PreCompleted ||
           !ChemQuestAssessmentGate.PostCompleted || PlayerPrefs.HasKey(IssuedAtKey))return;
        var now=DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss 'UTC'");
        var name=PlayerPrefs.GetString("StudentName","").Trim();
        var school=PlayerPrefs.GetString("StudentSchool","").Trim();
        var section=PlayerPrefs.GetString("StudentSection","").Trim();
        if(string.IsNullOrEmpty(name)||string.IsNullOrEmpty(school)||string.IsNullOrEmpty(section))
        {
            Debug.LogWarning("ChemQuest certificate: student profile is incomplete.");
            return;
        }
        string payload=name+"|"+school+"|"+section+"|"+now+"|CHEMQUEST";
        byte[] hashed;
        using(var sha=SHA256.Create())hashed=sha.ComputeHash(Encoding.UTF8.GetBytes(payload));
        var id=BitConverter.ToString(hashed,0,10).Replace("-","");
        PlayerPrefs.SetString(IssuedAtKey,now);
        PlayerPrefs.SetString(CodeKey,"CQ-"+id);
        PlayerPrefs.Save();
    }
    internal static int SavedScore(int stage,int level)=>Mathf.Clamp(
        PlayerPrefs.GetInt("Stage"+stage+"Level"+level+"Score",0),0,100);
    private void Start()
    {
        (certificateStage, stageTitle) = pendingStage;
        pendingStage = default;
        Time.timeScale=1f;
        if(transform.Find("CertificateCanvas")==null)BuildEditableUI();
        EnsureInputSystem();
        EnsureLockedUI();
        ApplyGameCertificateDesign();
        EnsurePerformanceTable();
        Bind();
        Refresh();
        if (certificateStage != 0) return;
        // Once all 15 levels are complete, the final BOW/games are finished.
        // Present the separate unassisted post-test before awarding/exporting.
        GetAssessmentGate().OpenPostIfEligible();
    }
    public void BuildEditableUI()
    {
        if(transform.Find("CertificateCanvas")!=null)return;
        var root=new GameObject("CertificateCanvas",typeof(RectTransform),typeof(Canvas),
            typeof(CanvasScaler),typeof(GraphicRaycaster));
        root.transform.SetParent(transform,false);
        var canvas=root.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;
        var scaler=root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution=new Vector2(1280,720);
        scaler.matchWidthOrHeight=1f;
        var bg=Image(root.transform,"Background",Vector2.zero,new Vector2(1280,720),Navy);
        bg.rectTransform.anchorMin=Vector2.zero;bg.rectTransform.anchorMax=Vector2.one;
        bg.rectTransform.offsetMin=bg.rectTransform.offsetMax=Vector2.zero;
        var cert=Image(root.transform,"CertificatePage",new Vector2(0,41),
            new Vector2(1100,605),new Color32(245,246,237,255));
        cert.raycastTarget=false;
        page=cert.transform;
        var border=Image(page,"GoldBorder",Vector2.zero,new Vector2(1068,571),Gold);
        border.raycastTarget=false;
        var inner=Image(page,"IvoryPaper",Vector2.zero,new Vector2(1057,560),
            new Color32(250,249,240,255));inner.raycastTarget=false;
        var ink=new Color32(24,48,77,255);
        Txt(page,"Brand","CHEMQUEST",30,new Vector2(0,231),new Vector2(900,48),ink);
        Txt(page,"DocumentTitle","CERTIFICATE OF CHEMICAL MASTERY",34,
            new Vector2(0,183),new Vector2(995,60),ink);
        Txt(page,"RecipientLabel","Presented to",18,new Vector2(0,131),
            new Vector2(900,38),ink);
        Txt(page,"RecipientName","STUDENT NAME",37,new Vector2(0,88),new Vector2(970,58),ink);
        Txt(page,"Identity","School  •  Class / Section",17,new Vector2(0,42),
            new Vector2(980,38),ink);
        Txt(page,"Achievement","For successfully completing all 15 levels across five chemistry stages.",
            19,new Vector2(0,1),new Vector2(1020,44),ink);
        Txt(page,"Score","OVERALL GAME SCORE  0%",24,new Vector2(0,-45),
            new Vector2(920,45),ink);
        Txt(page,"Stages","STAGE 1  |  STAGE 2  |  STAGE 3  |  STAGE 4  |  STAGE 5",
            17,new Vector2(0,-96),new Vector2(1000,75),ink);
        Txt(page,"Transcript","Level results appear here",15,new Vector2(0,-174),
            new Vector2(980,104),ink);
        Txt(page,"CertificateMetadata","Issue date  •  Certificate ID",14,
            new Vector2(0,-244),new Vector2(985,40),ink);
        controls=new GameObject("Controls",typeof(RectTransform));
        controls.transform.SetParent(root.transform,false);
        Btn(controls.transform,"ExportPNG","SAVE PNG",new Vector2(-365,-331),
            new Vector2(188,42),Blue);
        Btn(controls.transform,"ExportPDF","SAVE PDF",new Vector2(-137,-331),
            new Vector2(188,42),Blue);
        Btn(controls.transform,"BackButton","STAGE SELECTION",new Vector2(140,-331),
            new Vector2(244,42),new Color32(68,91,118,255));
        status=Txt(controls.transform,"Status","",14,new Vector2(0,-290),
            new Vector2(1050,31),Color.white);
    }

    // Landscape adaptation of the approved navy/cyan/gold game certificate.
    // Everything is a native editable Unity UI object, not flattened artwork.
    public void ApplyGameCertificateDesign()
    {
        var certificate=Find("CertificatePage");
        if(certificate==null)return;
        if(Find("GameDesignHeader")==null)
        {
            var dark=new Color32(10,43,70,255);
            var deep=new Color32(5,25,45,255);
            var teal=new Color32(18,114,136,255);
            var gold=new Color32(236,188,76,255);
            var cream=new Color32(255,250,236,255);
            var cyan=new Color32(92,221,238,255);

            var header=Image(certificate,"GameDesignHeader",new Vector2(0,218),
                new Vector2(1040,123),dark);header.raycastTarget=false;
            var accent=Image(certificate,"GameDesignHeaderAccent",new Vector2(0,151),
                new Vector2(1000,4),gold);accent.raycastTarget=false;
            var topMark=Image(certificate,"ChemistryEmblem",new Vector2(-452,218),
                new Vector2(68,68),teal);topMark.raycastTarget=false;
            Txt(topMark.transform,"ChemistryEmblemText","H2O",23,Vector2.zero,
                new Vector2(67,65),cream);
            var rightMark=Image(certificate,"AtomEmblem",new Vector2(451,218),
                new Vector2(68,68),teal);rightMark.raycastTarget=false;
            Txt(rightMark.transform,"AtomEmblemText","Na+",21,Vector2.zero,
                new Vector2(67,65),cream);

            var identity=Image(certificate,"StudentIdentityPanel",new Vector2(-225,45),
                new Vector2(584,150),new Color32(233,244,240,255));
            identity.raycastTarget=false;
            var stripe=Image(certificate,"StudentIdentityAccent",new Vector2(-511,45),
                new Vector2(7,135),teal);stripe.raycastTarget=false;
            var badge=Image(certificate,"AccuracyBadgePanel",new Vector2(374,45),
                new Vector2(245,150),deep);badge.raycastTarget=false;
            var badgeStripe=Image(certificate,"AccuracyBadgeAccent",new Vector2(374,117),
                new Vector2(231,6),gold);badgeStripe.raycastTarget=false;
            Txt(certificate,"BadgeLabel","CHEMISTRY MASTERY",16,
                new Vector2(373,-18),new Vector2(235,32),teal);
            var bar=Image(certificate,"PerformanceHeader",new Vector2(0,-63),
                new Vector2(1020,40),dark);bar.raycastTarget=false;
            var barStripe=Image(certificate,"PerformanceHeaderAccent",
                new Vector2(-496,-63),new Vector2(8,37),cyan);barStripe.raycastTarget=false;

            for(int i=0;i<5;i++)
            {
                var line=Image(certificate,"TranscriptRow"+(i+1),
                    new Vector2(0,-111-i*26),new Vector2(1000,24),
                    i%2==0?new Color32(232,243,241,255):new Color32(244,247,238,255));
                line.raycastTarget=false;
            }
            var foot=Image(certificate,"CongratulationsBanner",new Vector2(0,-255),
                new Vector2(1028,61),deep);foot.raycastTarget=false;
            Txt(foot.transform,"CongratsLabel","CONGRATULATIONS!",21,
                new Vector2(-190,8),new Vector2(620,34),gold);
            Txt(foot.transform,"CongratsDetail","FIVE STAGES  •  FIFTEEN LEVELS  •  CHEMICAL MASTERY",
                13,new Vector2(-190,-17),new Vector2(620,25),cream);
            Txt(foot.transform,"AchievementTrophy","CQ",32,
                new Vector2(399,0),new Vector2(85,54),gold);
        }
        // Update previously serialized TMP objects even if the scene was built before this change.
        var formula=Find("ChemistryEmblemText")?.GetComponent<TMP_Text>();
        if(formula!=null)formula.text="H2O";
        var ionic=Find("AtomEmblemText")?.GetComponent<TMP_Text>();
        if(ionic!=null)ionic.text="Na+";
        // Correct glyphs already saved in existing scene objects too.
        var trophy=Find("AchievementTrophy")?.GetComponent<TMP_Text>();
        if(trophy!=null)trophy.text="CQ";
        var congrats=Find("CongratsLabel")?.GetComponent<TMP_Text>();
        if(congrats!=null)congrats.text="CONGRATULATIONS!";
        // Existing dynamic text remains connected to its original fields.
        PositionText("Brand",new Vector2(0,250),new Vector2(600,42),26,new Color32(92,221,238,255));
        PositionText("DocumentTitle",new Vector2(0,202),new Vector2(900,63),30,new Color32(249,205,106,255));
        PositionText("Achievement",new Vector2(0,136),new Vector2(990,34),16,new Color32(21,55,76,255));
        PositionText("RecipientLabel",new Vector2(-228,106),new Vector2(550,31),17,new Color32(17,105,126,255));
        PositionText("RecipientName",new Vector2(-225,61),new Vector2(547,54),31,new Color32(9,36,62,255));
        PositionText("Identity",new Vector2(-225,17),new Vector2(550,62),16,new Color32(33,69,87,255));
        PositionText("Score",new Vector2(373,48),new Vector2(226,100),22,new Color32(247,213,118,255));
        PositionText("Stages",new Vector2(0,-29),new Vector2(960,33),16,Color.white);
        PositionText("Transcript",new Vector2(0,-167),new Vector2(984,134),17,new Color32(17,50,73,255));
        PositionText("CertificateMetadata",new Vector2(0,-270),new Vector2(1000,18),12,new Color32(25,68,83,255));
        foreach(var key in new[]{"Brand","DocumentTitle","Achievement","RecipientLabel",
            "RecipientName","Identity","Score","Stages","Transcript","CertificateMetadata"})
        {
            var t=Find(key);
            if(t!=null)t.SetAsLastSibling();
        }

        var identityPanel=Find("StudentIdentityPanel")?.GetComponent<RectTransform>();
        if(identityPanel!=null){identityPanel.anchoredPosition=new Vector2(-225,62);identityPanel.sizeDelta=new Vector2(584,123);}
        var identityStripe=Find("StudentIdentityAccent")?.GetComponent<RectTransform>();
        if(identityStripe!=null){identityStripe.anchoredPosition=new Vector2(-511,62);identityStripe.sizeDelta=new Vector2(7,113);}
        var accuracyPanel=Find("AccuracyBadgePanel")?.GetComponent<RectTransform>();
        if(accuracyPanel!=null){accuracyPanel.anchoredPosition=new Vector2(374,62);accuracyPanel.sizeDelta=new Vector2(245,123);}
        var accuracyStripe=Find("AccuracyBadgeAccent")?.GetComponent<RectTransform>();
        if(accuracyStripe!=null)accuracyStripe.anchoredPosition=new Vector2(374,119);
        var labelBadge=Find("BadgeLabel")?.GetComponent<RectTransform>();
        if(labelBadge!=null)labelBadge.anchoredPosition=new Vector2(374,10);
        var performanceHeaderRect=Find("PerformanceHeader")?.GetComponent<RectTransform>();
        if(performanceHeaderRect!=null){performanceHeaderRect.anchoredPosition=new Vector2(0,-29);performanceHeaderRect.sizeDelta=new Vector2(1020,36);}
        var barAccent=Find("PerformanceHeaderAccent")?.GetComponent<RectTransform>();
        if(barAccent!=null){barAccent.anchoredPosition=new Vector2(-496,-29);barAccent.sizeDelta=new Vector2(8,35);}
        PositionText("RecipientLabel",new Vector2(-228,107),new Vector2(550,25),17,new Color32(17,105,126,255));
        PositionText("RecipientName",new Vector2(-225,72),new Vector2(550,42),29,new Color32(9,36,62,255));
        PositionText("Identity",new Vector2(-225,36),new Vector2(550,27),16,new Color32(33,69,87,255));
        PositionText("Score",new Vector2(374,69),new Vector2(230,78),23,new Color32(247,213,118,255));
        // Remove legacy row strips that sat on top of the new table.
        for(int i=1;i<=5;i++)
        {
            var strip=Find("TranscriptRow"+i);
            if(strip!=null)strip.gameObject.SetActive(false);
        }
        var footer=Find("CongratulationsBanner")?.GetComponent<RectTransform>();
        if(footer!=null){footer.anchoredPosition=new Vector2(0,-233);footer.sizeDelta=new Vector2(1024,39);}
        var footerHeading=Find("CongratsLabel")?.GetComponent<RectTransform>();
        if(footerHeading!=null){footerHeading.anchoredPosition=new Vector2(-195,6);footerHeading.sizeDelta=new Vector2(610,23);}
        var footerCaption=Find("CongratsDetail")?.GetComponent<RectTransform>();
        if(footerCaption!=null){footerCaption.anchoredPosition=new Vector2(-195,-12);footerCaption.sizeDelta=new Vector2(610,14);}
        var trophyMark=Find("AchievementTrophy")?.GetComponent<RectTransform>();
        if(trophyMark!=null){trophyMark.anchoredPosition=new Vector2(401,0);trophyMark.sizeDelta=new Vector2(90,32);}
        var footerText=Find("CongratsLabel")?.GetComponent<TMP_Text>();
        if(footerText!=null){footerText.fontSize=19;footerText.enableAutoSizing=false;}
        var footerNote=Find("CongratsDetail")?.GetComponent<TMP_Text>();
        if(footerNote!=null){footerNote.fontSize=11;footerNote.enableAutoSizing=false;}
        // A locked certificate is not a fake award. Hide the victory footer at runtime.
    }

    // The mastery certificate uses module rows. Stage certificates retain their level details.
    public void EnsurePerformanceTable()
    {
        var cert=Find("CertificatePage");
        if(cert==null)return;
        var old=Find("Transcript");
        if(old!=null)old.gameObject.SetActive(false);
        // Re-create only the display table when applying the design in Edit Mode.
        // This never touches gameplay data, scores, or retry keys.
        var previous=Find("CertificatePerformanceTable");
        if (previous != null)
        {
            if (Application.isPlaying)
            {
                previous.gameObject.SetActive(false);
                previous.name = "UnusedOverallPerformanceTable";
                Destroy(previous.gameObject);
            }
            else
            {
                DestroyImmediate(previous.gameObject);
            }
        }

        var navy=new Color32(8,40,66,255);
        var ink=new Color32(20,52,71,255);
        var aqua=new Color32(18,113,136,255);
        var cream=new Color32(255,250,237,255);
        var table=new GameObject("CertificatePerformanceTable",typeof(RectTransform));
        table.transform.SetParent(cert,false);
        var rt=table.GetComponent<RectTransform>();
        rt.anchoredPosition=new Vector2(0,-128);
        rt.sizeDelta=new Vector2(1010,161);
        if (certificateStage == 0)
        {
            rt.anchoredPosition = new Vector2(FinalTableCenterX, FinalTableCenterY);
            rt.sizeDelta = new Vector2(FinalTableWidth, FinalTableHeight);
            BuildFinalLevelTranscript(table.transform, navy, ink, cream);
            return;
        }
        string[] headings={"LEVEL","LEVEL SCORE","PUZZLE WRONG","Q1 WRONG","Q2 WRONG","LEVEL RETRIES","RESULT"};
        string[] fields={"Level","Score","Puzzle","Q1","Q2","Retries","Result"};
        const float width = 930f;
        var panel = Image(table.transform, "TablePanel0", Vector2.zero,
            new Vector2(width, 161), cream);
        panel.raycastTarget = false;
        var header = Image(panel.transform, "Header", new Vector2(0, 68),
            new Vector2(width - 5, 24), navy);
        header.raycastTarget = false;
        float[] columns = {-390f, -260f, -124f, 0f, 113f, 241f, 377f};
        for (int i = 0; i < headings.Length; i++)
            Txt(header.transform, "Heading" + i, headings[i], 17,
                new Vector2(columns[i], 0), new Vector2(125, 23), Color.white);

        for (int level = 1; level <= 3; level++)
        {
            float y = 34 - (level - 1) * 39;
            if (level == 2)
                Image(panel.transform, "RowStripe" + level, new Vector2(0, y),
                    new Vector2(width - 4, 36), new Color32(248, 239, 215, 255)).raycastTarget = false;
            string id = "S" + certificateStage + "L" + level;
            Txt(panel.transform, id + "Level", "Level " + level, 17,
                new Vector2(columns[0], y), new Vector2(125, 36), ink);
            for (int i = 1; i < headings.Length; i++)
                Txt(panel.transform, id + fields[i], "--", 17,
                    new Vector2(columns[i], y), new Vector2(125, 36), i == 1 ? aqua : ink);
        }
        table.transform.SetAsLastSibling();
    }
    private void BuildFinalLevelTranscript(Transform table, Color navy, Color ink, Color paper)
    {
        const float tableWidth = FinalTableWidth;
        var title = Txt(table, "LevelTranscriptTitle", "Level Transcript", 37,
            new Vector2(0, FinalTableHeight / 2 + 31), new Vector2(tableWidth, 45), ink);
        title.fontStyle = FontStyles.Bold;
        Image(table, "TranscriptRule", new Vector2(0, FinalTableHeight / 2 + 7),
            new Vector2(400, 2), Gold).raycastTarget = false;
        const float rowHeight = FinalTableRowHeight;
        var panel = Image(table, "TablePanel0", Vector2.zero, new Vector2(tableWidth, FinalTableHeight), paper);
        panel.raycastTarget = false;
        var header = Image(panel.transform, "Header", new Vector2(0, (FinalTableHeight - FinalTableHeaderHeight) / 2),
            new Vector2(tableWidth, FinalTableHeaderHeight), navy);
        header.raycastTarget = false;

        string[] labels = { "Level", "Score", "Puzzle\nMistakes", "Q1\nMistakes",
            "Q2\nMistakes", "Level\nRetries", "Quiz Energy\nLost", "Puzzle Energy\nLost", "Hint" };
        string[] headers = { "LevelHeader", "FinalScoreHeader", "PuzzleMistakesHeader", "Q1MistakesHeader",
            "Q2MistakesHeader", "LevelRetriesHeader", "QuizEnergyLostHeader", "PuzzleEnergyLostHeader", "HintHeader" };
        float[] widths = { 65, 62, 80, 62, 62, 70, 105, 105, 49 };
        var centers = new float[widths.Length];
        float left = -tableWidth / 2f;
        for (int column = 0; column < labels.Length; column++)
        {
            centers[column] = left + widths[column] / 2;
            left += widths[column];
            Txt(header.transform, headers[column], labels[column], 16,
                new Vector2(centers[column], 0), new Vector2(widths[column] - 6, FinalTableHeaderHeight), Color.white);
        }

        for (int stage = 1; stage <= 5; stage++)
        for (int level = 1; level <= 3; level++)
        {
            int rowIndex = (stage - 1) * 3 + (level - 1);
            float y = FinalTableHeight / 2 - FinalTableHeaderHeight - (rowIndex + 0.5f) * rowHeight;
            string rowId = $"Stage{stage}Level{level}";
            var row = new GameObject(rowId, typeof(RectTransform));
            row.transform.SetParent(panel.transform, false);
            var rect = (RectTransform)row.transform;
            rect.anchoredPosition = new Vector2(0, y);
            rect.sizeDelta = new Vector2(tableWidth, rowHeight);
            if (rowIndex % 2 == 1)
                Image(row.transform, "RowStripe", Vector2.zero, rect.sizeDelta,
                    new Color32(248, 239, 215, 255)).raycastTarget = false;

            if (level == 1 && stage > 1)
                Image(row.transform, "StageSeparator", new Vector2(0, rowHeight / 2),
                    new Vector2(tableWidth, 2), Gold).raycastTarget = false;

            for (int column = 0; column < labels.Length; column++)
            {
                string value = column == 0 ? $"S{stage}–L{level}" : "--";
                Txt(row.transform, "Column" + column, value, 17,
                    new Vector2(centers[column], 0), new Vector2(widths[column] - 6, rowHeight), ink);
            }
        }
        table.SetAsLastSibling();
    }

    private void PopulateFinalLevelTranscript()
    {
        var panel = Find("CertificatePerformanceTable")?.Find("TablePanel0");
        if (panel == null) return;

        int overallPoints = 0, scoredLevels = 0;
        for (int stage = 1; stage <= 5; stage++)
        for (int level = 1; level <= 3; level++)
        {
            string prefix = $"Stage{stage}Level{level}";
            var row = panel.Find(prefix);
            if (row == null) continue;
            bool tracked = PlayerPrefs.GetInt(prefix + "UnifiedScore") == 1;
            bool hasScore = PlayerPrefs.HasKey(prefix + "Score");
            int score = SavedScore(stage, level);
            if (hasScore)
            {
                overallPoints += score;
                scoredLevels++;
            }
            int quizEnergy = 0;
            bool hint = ChemQuestQuizRecord.HasTrackedMistake(prefix);
            for (int question = 0; question < ChemQuestQuizRecord.QuestionsPerLevel; question++)
            {
                ChemQuestQuizRecord.Read(stage, level, question, out _, out _, out bool usedHint, out int energyLost);
                hint |= usedHint;
                quizEnergy += energyLost;
            }

            SetTableText(row, "Column1", hasScore ? score + "%" : "--");
            SetTableText(row, "Column2", RecordedCount(prefix + "PuzzleMistakes", tracked));
            SetTableText(row, "Column3", RecordedCount(prefix + "QuizQuestion1Mistakes", tracked));
            SetTableText(row, "Column4", RecordedCount(prefix + "QuizQuestion2Mistakes", tracked));
            SetTableText(row, "Column5", RecordedCount(prefix + "LevelRetries", tracked));
            SetTableText(row, "Column6", quizEnergy.ToString());
            SetTableText(row, "Column7", ChemQuestQuizRecord.ReadPuzzleEnergy(stage, level).ToString());
            SetTableText(row, "Column8", hint ? "Yes" : tracked ? "No" : "--");
        }
        if (scoredLevels == 15)
        {
            var (grade, remark) = GradeForLevelScore(overallPoints / 15f);
            Set("Score", grade);
            Set("MasteryGradeRemark", remark);
        }
        else
        {
            Set("Score", "--");
            Set("MasteryGradeRemark", "Grade unavailable");
        }
    }

    private static (string Grade, string Remark) GradeForLevelScore(float score)
    {
        if (score >= 97f) return ("A+", "Outstanding");
        if (score >= 90f) return ("A", "Excellent");
        if (score >= 85f) return ("B", "Very Good");
        if (score >= 80f) return ("C", "Good");
        return ("D", "Needs More Practice");
    }

    private static string RecordedCount(string key, bool tracked) =>
        tracked ? PlayerPrefs.GetInt(key).ToString() : "--";

    private void SetPerformanceTableVisible(bool visible)
    {
        var t=Find("CertificatePerformanceTable");
        if(t!=null)t.gameObject.SetActive(visible);
        var old=Find("Transcript");
        if(old!=null)old.gameObject.SetActive(false);
    }
    internal static bool TryGetRetries(int stage, int level, out int retries)
    {
        string prefix = "Stage" + stage + "Level" + level;
        retries = PlayerPrefs.GetInt(prefix + "RetryCount");
        return PlayerPrefs.HasKey(prefix + "RetryTrackingStarted") ||
            PlayerPrefs.HasKey(prefix + "RetryCount");
    }

    private void PopulateStageQuizTable()
    {
        var table = Find("CertificatePerformanceTable");
        if (table == null) return;

        int stagePoints = 0, scoredLevels = 0;
        for (int level = 1; level <= 3; level++)
        {
            string id = $"S{certificateStage}L{level}";
            string prefix = $"Stage{certificateStage}Level{level}";
            bool completed = PlayerPrefs.GetInt(prefix + "Completed") == 1;
            bool hasScore = completed && PlayerPrefs.HasKey(prefix + "Score");
            bool tracked = PlayerPrefs.GetInt(prefix + "UnifiedScore") == 1;
            int score = SavedScore(certificateStage, level);
            if (hasScore)
            {
                stagePoints += score;
                scoredLevels++;
            }

            SetTableText(table, id + "Score", hasScore ? score + "%" : "--");
            SetTableText(table, id + "Puzzle", tracked ? PlayerPrefs.GetInt(prefix + "PuzzleMistakes").ToString() : "--");
            SetTableText(table, id + "Q1", tracked ? PlayerPrefs.GetInt(prefix + "QuizQuestion1Mistakes").ToString() : "--");
            SetTableText(table, id + "Q2", tracked ? PlayerPrefs.GetInt(prefix + "QuizQuestion2Mistakes").ToString() : "--");
            SetTableText(table, id + "Retries", tracked ? PlayerPrefs.GetInt(prefix + "LevelRetries").ToString() : "--");
            SetTableText(table, id + "Result", completed ? "Level complete" : "--");
        }
        Set("Score", scoredLevels == 3 ? (stagePoints / 3f).ToString("0.0") + "%\nLEVEL SCORE" :
            "STAGE\nCOMPLETE");
    }
    private static void SetTableText(Transform table, string name, string value)
    {
        foreach (var text in table.GetComponentsInChildren<TMP_Text>(true))
        {
            if (text.gameObject.name != name) continue;
            text.text = value;
            return;
        }
    }
    private void PositionText(string name,Vector2 pos,Vector2 size,int font,Color color)
    {
        var t=Find(name)?.GetComponent<TMP_Text>();
        if(t==null)return;
        var rt=t.rectTransform;rt.anchoredPosition=pos;rt.sizeDelta=size;
        t.color=color;t.fontSize=font;t.fontSizeMax=font;
    }

    // The certificate scene can lack an EventSystem; buttons then show but cannot click.
    public static void EnsureInputSystem()
    {
        var existing=UnityEngine.Object.FindFirstObjectByType<EventSystem>();
        if(existing==null)
        {
            new GameObject("EventSystem",typeof(EventSystem),typeof(InputSystemUIInputModule));
            Debug.Log("ChemQuest certificate: created missing EventSystem.");
        }
        else if(existing.GetComponent<BaseInputModule>()==null)
            existing.gameObject.AddComponent<InputSystemUIInputModule>();
    }
    public void EnsureLockedUI()
    {
        var certificate=Find("CertificatePage");
        if(certificate==null || Find("LockedProgressText")!=null)return;
        var ink=new Color32(29,62,91,255);
        var lockBox=Image(certificate,"LockedBadge",new Vector2(0,-59),
            new Vector2(195,44),new Color32(238,225,189,255));
        lockBox.raycastTarget=false;
        Txt(lockBox.transform,"LockedBadgeText","LOCKED",21,Vector2.zero,
            new Vector2(185,36),ink);
        Txt(certificate,"LockedProgressText","0 / 15 LEVELS COMPLETE",23,
            new Vector2(0,-113),new Vector2(800,44),ink);
        var track=Image(certificate,"LockedProgressTrack",new Vector2(0,-161),
            new Vector2(620,20),new Color32(220,228,232,255));
        track.raycastTarget=false;
        var fill=Image(track.transform,"LockedProgressFill",Vector2.zero,
            new Vector2(0,20),new Color32(20,146,156,255));
        var rect=fill.rectTransform;
        rect.anchorMin=new Vector2(0,.5f);
        rect.anchorMax=new Vector2(0,.5f);
        rect.pivot=new Vector2(0,.5f);
        rect.anchoredPosition=Vector2.zero;
        fill.raycastTarget=false;
        Txt(certificate,"LockedGuidance","Finish your remaining chemistry puzzles to earn this certificate.",
            18,new Vector2(0,-204),new Vector2(950,49),ink);
        foreach(var name in new[]{"LockedBadge","LockedProgressText","LockedProgressTrack","LockedGuidance"})
        {
            var t=Find(name);
            if(t!=null)t.gameObject.SetActive(false);
        }
    }
    private void SetLockedVisuals(bool locked,int completed)
    {
        foreach(var name in new[]{"LockedBadge","LockedProgressText","LockedProgressTrack","LockedGuidance"})
        {
            var t=Find(name);
            if(t!=null)t.gameObject.SetActive(locked);
        }
        var banner=Find("CongratulationsBanner");
        if(banner!=null)banner.gameObject.SetActive(!locked);
        foreach(var name in new[]{"PerformanceHeader","PerformanceHeaderAccent","TranscriptRow1",
            "TranscriptRow2","TranscriptRow3","TranscriptRow4","TranscriptRow5",
            "AccuracyBadgePanel","AccuracyBadgeAccent","BadgeLabel"})
        {
            var visual=Find(name);
            if(visual!=null)visual.gameObject.SetActive(!locked);
        }
        if(locked)
        {
            PositionText("RecipientLabel",new Vector2(0,102),new Vector2(800,30),18,
                new Color32(17,105,126,255));
            PositionText("RecipientName",new Vector2(0,57),new Vector2(970,48),28,
                new Color32(9,36,62,255));
            PositionText("Identity",new Vector2(0,17),new Vector2(900,34),15,
                new Color32(33,69,87,255));
            PositionText("Achievement",new Vector2(0,136),new Vector2(990,34),16,
                new Color32(21,55,76,255));
            var progress=Find("LockedProgressText")?.GetComponent<RectTransform>();
            if(progress!=null)progress.anchoredPosition=new Vector2(0,-112);
            var guidance=Find("LockedGuidance")?.GetComponent<RectTransform>();
            if(guidance!=null)guidance.anchoredPosition=new Vector2(0,-213);
        }
        else
        {
            PositionText("RecipientLabel",new Vector2(-228,106),new Vector2(550,31),17,
                new Color32(17,105,126,255));
            PositionText("RecipientName",new Vector2(-225,61),new Vector2(547,54),31,
                new Color32(9,36,62,255));
            PositionText("Identity",new Vector2(-225,17),new Vector2(550,62),16,
                new Color32(33,69,87,255));
        }
        if(!locked)return;
        Set("LockedProgressText",completed+" / 15 LEVELS COMPLETE");
        Set("LockedGuidance",completed==15?
            "Complete the PRE-TEST and POST-TEST to unlock your certificate.":
            completed==14?
            "Only 1 level remaining! Finish it to unlock your certificate.":
            "Complete the remaining "+(15-completed)+" levels to earn your certificate.");
        var rect=Find("LockedProgressFill")?.GetComponent<RectTransform>();
        if(rect!=null)rect.sizeDelta=new Vector2(620f*completed/15f,20);
    }
    private static int CompletedCount()
    {
        int count=0;
        for(int stage=1;stage<=5;stage++)
            for(int level=1;level<=3;level++)
                if(PlayerPrefs.GetInt("Stage"+stage+"Level"+level+"Completed",0)==1)count++;
        return count;
    }
    public void ReturnToStageSelection()
    {
        Time.timeScale=1f;
        if(!Application.CanStreamedLevelBeLoaded("StageSelection"))
        {
            Debug.LogError("ChemQuest certificate: StageSelection is missing or disabled in Build Settings.");
            if(status!=null)status.text="Stage Selection scene is missing from Build Settings.";
            return;
        }
        SceneManager.LoadScene("StageSelection");
    }
    private static Image Image(Transform parent,string name,Vector2 pos,Vector2 size,Color color)
    {
        var go=new GameObject(name,typeof(RectTransform),typeof(Image));
        go.transform.SetParent(parent,false);
        var rt=go.GetComponent<RectTransform>();rt.anchoredPosition=pos;rt.sizeDelta=size;
        var img=go.GetComponent<Image>();img.color=color;return img;
    }
    private static TMP_Text Txt(Transform parent,string name,string label,int font,
        Vector2 pos,Vector2 size,Color color)
    {
        var go=new GameObject(name,typeof(RectTransform),typeof(TextMeshProUGUI));
        go.transform.SetParent(parent,false);
        var rt=go.GetComponent<RectTransform>();rt.anchoredPosition=pos;rt.sizeDelta=size;
        var txt=go.GetComponent<TextMeshProUGUI>();txt.text=label;txt.fontSize=font;
        txt.alignment=TextAlignmentOptions.Center;txt.color=color;txt.raycastTarget=false;
        txt.enableAutoSizing=true;txt.fontSizeMin=12;txt.fontSizeMax=font;
        return txt;
    }
    private static void Btn(Transform parent,string name,string label,Vector2 pos,
        Vector2 size,Color color)
    {
        var image=Image(parent,name,pos,size,color);
        var button=image.gameObject.AddComponent<Button>();button.targetGraphic=image;
        Txt(image.transform,"Label",label,18,Vector2.zero,size,Color.white);
    }
    private Transform Find(string name)
    {
        foreach(var t in GetComponentsInChildren<Transform>(true))
            if(t.name==name)return t;
        return null;
    }
    private void Bind()
    {
        page=Find("CertificatePage");
        controls=Find("Controls")?.gameObject;
        status=Find("Status")?.GetComponent<TMP_Text>();
        BindButton("ExportPNG",()=>StartCoroutine(Export(false)));
        BindButton("ExportPDF",()=>StartCoroutine(Export(true)));
        if (certificateStage == 0)
            BindButton("BackButton",ReturnToStageSelection);
        else
        {
            var label = Find("BackButton")?.GetComponentInChildren<TMP_Text>(true);
            if (label != null) label.text = "MAIN MENU";
            BindButton("BackButton", () => SceneManager.LoadScene("MainMenu"));
        }
    }
    private void BindButton(string name,UnityEngine.Events.UnityAction action)
    {
        var b=Find(name)?.GetComponent<Button>();
        if(b==null)return;
        b.onClick.RemoveAllListeners();b.onClick.AddListener(action);
    }
    private void Set(string name,string value)
    {
        var text=Find(name)?.GetComponent<TMP_Text>();
        if(text!=null)text.text=value;
    }
#if UNITY_EDITOR
    public void PreviewFinalCertificate()
    {
        page = Find("CertificatePage");
        if (page == null) return;

        SetLockedVisuals(false, 0);
        ApplyIvoryCertificateDesign();
        SetPerformanceTableVisible(true);
        Set("DocumentTitle", "Certificate of\nChemical Mastery");
        Set("Achievement", "For successfully completing all 15 levels across five chemistry stages.");
        Set("Stages", "PRE-TEST  --/15   |   POST-TEST  --/15");
        Set("Score", "--");
        Set("CertificateMetadata", "ISSUED: --    |    ID: --");
    }
#endif

    private void ApplyIvoryCertificateDesign(bool locked = false)
    {
        var ink = new Color32(12, 28, 57, 255);
        var paper = new Color32(255, 250, 237, 255);
        var amber = new Color32(151, 84, 9, 255);
        foreach (string name in new[] { "GameDesignHeader", "GameDesignHeaderAccent",
            "ChemistryEmblem", "AtomEmblem", "StudentIdentityPanel", "StudentIdentityAccent",
            "AccuracyBadgePanel", "AccuracyBadgeAccent", "BadgeLabel", "PerformanceHeader",
            "PerformanceHeaderAccent", "CongratulationsBanner", "Stages" })
        {
            Find(name)?.gameObject.SetActive(false);
        }

        bool mastery = certificateStage == 0;
        Find("Stages")?.gameObject.SetActive(mastery && !locked);
        Find("IvoryPaper").GetComponent<Image>().color = paper;
        Find("GoldBorder").GetComponent<Image>().color = amber;
        for (int row = 1; row <= 5; row++)
            Find("TranscriptRow" + row)?.gameObject.SetActive(false);

        var previous = page.Find("IvoryCertificateDecoration");
        if (previous != null)
        {
            if (Application.isPlaying)
            {
                previous.gameObject.SetActive(false);
                previous.name = "UnusedCertificateDecoration";
                Destroy(previous.gameObject);
            }
            else
                DestroyImmediate(previous.gameObject);
        }

        var decoration = Image(page, "IvoryCertificateDecoration", Vector2.zero, Vector2.zero, Color.clear);
        decoration.raycastTarget = false;
        var border = Image(decoration.transform, "InnerGoldBorder", Vector2.zero,
            new Vector2(1038, 541), paper);
        border.raycastTarget = false;
        var outline = border.gameObject.AddComponent<Outline>();
        outline.effectColor = amber;
        outline.effectDistance = new Vector2(1, 1);
        // Keep the background decoration behind the live TextMeshPro fields.
        decoration.transform.SetSiblingIndex(Find("IvoryPaper").GetSiblingIndex() + 1);

        bool splitLayout = mastery && !locked;
        float headerX = splitLayout ? AwardCenterX : 0;
        PositionText("Brand", new Vector2(headerX, splitLayout ? 236 : 233),
            new Vector2(splitLayout ? 310 : 800, 36), 26, ink);
        PositionText("DocumentTitle", new Vector2(headerX, splitLayout ? 174 : 183),
            new Vector2(splitLayout ? 310 : 1000, splitLayout ? 80 : 64), splitLayout ? 33 : 40, ink);
        PositionText("Achievement", new Vector2(headerX, splitLayout ? 108 : 128),
            new Vector2(splitLayout ? 302 : 950, 42), splitLayout ? 17 : 25, amber);
        if (locked)
        {
            var progressFill = Find("LockedProgressFill")?.GetComponent<Image>();
            if (progressFill != null) progressFill.color = amber;
            return;
        }

        float recipientX = mastery ? AwardCenterX : -218;
        float recipientWidth = mastery ? 308 : 490;
        PositionText("RecipientLabel", new Vector2(recipientX, mastery ? 63 : 71),
            new Vector2(recipientWidth, 26), 20, ink);
        PositionText("RecipientName", new Vector2(recipientX, mastery ? 29 : 25),
            new Vector2(recipientWidth, mastery ? 44 : 58), mastery ? 35 : 43, ink);
        PositionText("Identity", new Vector2(recipientX, mastery ? -20 : -24),
            new Vector2(recipientWidth, 34), mastery ? 17 : 20, ink);
        foreach (string name in new[] { "RecipientLabel", "RecipientName", "Identity" })
            Find(name).GetComponent<TMP_Text>().alignment = mastery ? TextAlignmentOptions.Center : TextAlignmentOptions.MidlineLeft;

        Image(decoration.transform, "RecipientRule", new Vector2(recipientX, mastery ? 4 : -5),
            new Vector2(recipientWidth, 2), Gold).raycastTarget = false;
        float sealX = mastery ? AwardCenterX : 340f;
        float sealY = mastery ? -111f : 36f;
        var sealObject = new GameObject("GoldScoreSeal", typeof(RectTransform), typeof(RawImage));
        sealObject.transform.SetParent(decoration.transform, false);
        var seal = sealObject.GetComponent<RawImage>();
        seal.rectTransform.anchoredPosition = new Vector2(sealX, sealY);
        seal.rectTransform.sizeDelta = Vector2.one * (mastery ? 132f : 182f);
        seal.texture = GetCertificateSeal();
        seal.raycastTarget = false;
        if (mastery)
        {
            PositionText("Score", new Vector2(sealX, sealY + 12), new Vector2(96, 43), 36, ink);
            Txt(decoration.transform, "MasteryGradeRemark", "", 16,
                new Vector2(sealX, sealY - 20), new Vector2(98, 34), ink);
        }
        else
        {
            PositionText("Score", new Vector2(340, sealY - 12), new Vector2(151, 86), 22, ink);
            Txt(decoration.transform, "ScoreSealMark", "CQ", 24,
                new Vector2(340, sealY + 43), new Vector2(112, 34), amber);
        }
        if (mastery)
        {
            Image(decoration.transform, "AwardTranscriptDivider", new Vector2(-171, 7),
                new Vector2(2, 505), Gold).raycastTarget = false;
            var assessmentStrip = Image(decoration.transform, "AssessmentStrip",
                new Vector2(AwardCenterX, -211), new Vector2(302, 46), new Color32(8, 40, 66, 255));
            assessmentStrip.raycastTarget = false;
            PositionText("Stages", new Vector2(AwardCenterX, -211), new Vector2(290, 42), 17, Color.white);
            var table = Find("CertificatePerformanceTable");
            if (table != null)
            {
                table.GetComponent<RectTransform>().anchoredPosition = new Vector2(FinalTableCenterX, FinalTableCenterY);
                foreach (var image in table.GetComponentsInChildren<Image>(true))
                {
                    if (image.name.StartsWith("TablePanel", StringComparison.Ordinal))
                        image.color = paper;
                    else if (image.name.StartsWith("RowStripe", StringComparison.Ordinal))
                        image.color = new Color32(248, 239, 215, 255);
                }
            }
        }
        PositionText("CertificateMetadata", new Vector2(0, mastery ? -266 : -244),
            new Vector2(950, 18), 12, ink);
    }

    private Texture2D GetCertificateSeal()
    {
#if UNITY_EDITOR
        if (!Application.isPlaying)
        {
            var asset = UnityEditor.AssetDatabase.LoadAssetAtPath<Texture2D>(
                "Assets/Resources/ChemQuestCertificateSeal.png");
            if (asset != null) return asset;
        }
#endif
        var texture = Resources.Load<Texture2D>("ChemQuestCertificateSeal");
        if (texture != null) return texture;
        if (fallbackSealTexture != null) return fallbackSealTexture;

        const int size = 192;
        var pixels = new Color32[size * size];
        var center = Vector2.one * (size - 1) * 0.5f;
        var amber = new Color32(151, 84, 9, 255);
        var fill = new Color32(253, 222, 142, 255);
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            var offset = new Vector2(x, y) - center;
            float radius = offset.magnitude;
            float edge = 90f + 3f * Mathf.Cos(20f * Mathf.Atan2(offset.y, offset.x));
            Color32 color = radius < 77f ? fill : radius < 83f && radius > 79f ? amber : Gold;
            color.a = (byte)Mathf.Clamp(Mathf.RoundToInt((edge - radius) * 255f), 0, 255);
            pixels[y * size + x] = color;
        }

        fallbackSealTexture = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            name = "Generated Certificate Seal",
            hideFlags = HideFlags.DontSave,
            wrapMode = TextureWrapMode.Clamp
        };
        fallbackSealTexture.SetPixels32(pixels);
        fallbackSealTexture.Apply(false, true);
        return fallbackSealTexture;
    }

    private void OnDestroy()
    {
        if (fallbackSealTexture == null) return;
        if (Application.isPlaying) Destroy(fallbackSealTexture);
        else DestroyImmediate(fallbackSealTexture);
    }

    private ChemQuestAssessmentGate GetAssessmentGate()
    {
        var assessment = GetComponent<ChemQuestAssessmentGate>();
        return assessment != null ? assessment : gameObject.AddComponent<ChemQuestAssessmentGate>();
    }

    private void ShowAssessmentAction()
    {
        bool hasProfile = ChemQuestAssessmentGate.HasProfile();
        bool needsPre = !ChemQuestAssessmentGate.PreCompleted;
        string label = !hasProfile ? "COMPLETE PROFILE" : needsPre ? "TAKE PRE-TEST" : "TAKE POST-TEST";
        string message = !hasProfile ? "Enter your name, school, and section to continue." :
            needsPre ? "Your pre-test is missing. Complete it to continue to the post-test." :
                "Your post-test is ready. Submit it to unlock the certificate.";
        Set("Achievement", "You completed all 15 chemistry puzzle levels.");
        Set("LockedGuidance", message);
        PositionText("LockedGuidance", new Vector2(0, -199), new Vector2(950, 32),
            18, new Color32(29, 62, 91, 255));
        Btn(page, "CertificateAssessmentAction", label, new Vector2(0, -245),
            new Vector2(320, 46), Blue);
        BindButton("CertificateAssessmentAction", () =>
        {
            if (!ChemQuestAssessmentGate.HasProfile())
                SceneManager.LoadScene("StudentProfile");
            else if (!ChemQuestAssessmentGate.PreCompleted)
                GetAssessmentGate().OpenPreIfNeeded();
            else
                GetAssessmentGate().OpenPostIfEligible();
        });
    }

    private void Refresh()
    {
        if (certificateStage != 0)
        {
            SetLockedVisuals(false, 3);
            for (int row = 1; row <= 5; row++)
                Find("TranscriptRow" + row)?.gameObject.SetActive(false);
            ApplyIvoryCertificateDesign();
            Set("DocumentTitle", "Certificate of Stage Completion");
            Set("RecipientLabel", "Presented to");
            Set("RecipientName", PlayerPrefs.GetString("StudentName", "STUDENT"));
            Set("Identity", PlayerPrefs.GetString("StudentSchool") + "  •  " +
                PlayerPrefs.GetString("StudentSection"));
            Set("Achievement", stageTitle);
            Set("Stages", "3-LEVEL QUIZ TRANSCRIPT");
            Set("CertificateMetadata", "-- = DATA NOT RECORDED");
            SetPerformanceTableVisible(true);
            PopulateStageQuizTable();
            return;
        }

        RecordIfEligible();
        bool hasAssessments=ChemQuestAssessmentGate.PreCompleted && ChemQuestAssessmentGate.PostCompleted;
        bool awardReady=AllLevelsComplete() && hasAssessments && PlayerPrefs.HasKey(IssuedAtKey);
        SetLockedVisuals(!awardReady,CompletedCount());
        if(!awardReady)
        {
            ApplyIvoryCertificateDesign(locked: true);
            Set("DocumentTitle","Certificate of Chemical Mastery");
            Set("RecipientLabel","PROGRESS TOWARDS CHEMICAL MASTERY");
            Set("Identity","Your progress is saved across all five stages.");
            Set("RecipientName",AllLevelsComplete()?
                "COMPLETE YOUR ASSESSMENTS":"COMPLETE ALL 15 LEVELS");
            Set("Achievement","Complete all fifteen chemistry puzzle levels to earn your award.");
            Set("Score","");
            Set("Stages","");
            Set("Transcript","");
            SetPerformanceTableVisible(false);
            Set("CertificateMetadata","");
            if(status!=null)status.text="Certificate not yet available.";
            var p=Find("ExportPNG")?.GetComponent<Button>();if(p!=null)p.interactable=false;
            p=Find("ExportPDF")?.GetComponent<Button>();if(p!=null)p.interactable=false;
            if (AllLevelsComplete() && (!hasAssessments || !ChemQuestAssessmentGate.HasProfile()))
                ShowAssessmentAction();
            return;
        }
        ApplyIvoryCertificateDesign();
        Set("DocumentTitle","Certificate of\nChemical Mastery");
        Set("RecipientLabel","Presented to");
        Set("Achievement","For successfully completing all 15 levels across five chemistry stages.");
        Set("RecipientName",PlayerPrefs.GetString("StudentName","STUDENT"));
        Set("Identity",PlayerPrefs.GetString("StudentSchool","")+
            "  •  "+PlayerPrefs.GetString("StudentSection",""));
        int pre=PlayerPrefs.GetInt(ChemQuestAssessmentGate.PreScore,0);
        int post=PlayerPrefs.GetInt(ChemQuestAssessmentGate.PostScore,0);
        Set("Stages", $"PRE-TEST {pre}/15   |   POST-TEST {post}/15");
        SetPerformanceTableVisible(true);
        PopulateFinalLevelTranscript();
        Set("CertificateMetadata","ISSUED: "+PlayerPrefs.GetString(IssuedAtKey)+
            "    |    ID: "+PlayerPrefs.GetString(CodeKey)+
            "    |    -- = DATA NOT RECORDED");
    }
    private IEnumerator Export(bool pdf)
    {
        bool exportAllowed = certificateStage != 0
            ? ChemQuestStudentProgress.IsStageComplete(certificateStage)
            : AllLevelsComplete() && ChemQuestAssessmentGate.PreCompleted &&
                ChemQuestAssessmentGate.PostCompleted && PlayerPrefs.HasKey(IssuedAtKey);
        if (!exportAllowed) yield break;
        // Capture the certificate itself, not the Game View background or buttons.
        yield return new WaitForEndOfFrame();
        var screenshot=ScreenCapture.CaptureScreenshotAsTexture();
        if(screenshot==null)yield break;
        Texture2D cropped=null;
        try
        {
            var rect=page.GetComponent<RectTransform>();
            var corners=new Vector3[4];
            rect.GetWorldCorners(corners);
            float sx=(float)screenshot.width/Screen.width;
            float sy=(float)screenshot.height/Screen.height;
            int x=Mathf.Clamp(Mathf.FloorToInt(corners[0].x*sx),0,screenshot.width-1);
            int y=Mathf.Clamp(Mathf.FloorToInt(corners[0].y*sy),0,screenshot.height-1);
            int right=Mathf.Clamp(Mathf.CeilToInt(corners[2].x*sx),x+1,screenshot.width);
            int top=Mathf.Clamp(Mathf.CeilToInt(corners[2].y*sy),y+1,screenshot.height);
            cropped=new Texture2D(right-x,top-y,TextureFormat.RGB24,false);
            cropped.SetPixels(screenshot.GetPixels(x,y,right-x,top-y));
            cropped.Apply();
            var bytes=pdf?EncodePdf(cropped.EncodeToJPG(95),cropped.width,cropped.height):
                cropped.EncodeToPNG();
            string certificateName = certificateStage == 0
                ? PlayerPrefs.GetString(CodeKey,"Certificate").Replace("-","_")
                : "Stage_" + certificateStage + "_Certificate";
            string file = "ChemQuest_" + certificateName + (pdf ? ".pdf" : ".png");
            string savedLocation;
#if UNITY_ANDROID && !UNITY_EDITOR
            if(GetAndroidApiLevel()>=29)
            {
                // Android 10+: MediaStore publishes the file in the phone's
                // public Downloads folder (no storage permission required).
                savedLocation=SaveInAndroidDownloads(file,bytes,pdf);
            }
            else
            {
                // Older Android versions may require runtime storage permission
                // for public Downloads. Never falsely claim the file is there.
                string privatePath=Path.Combine(Application.persistentDataPath,file);
                File.WriteAllBytes(privatePath,bytes);
                savedLocation="private app storage (Android 9 or earlier): "+privatePath;
            }
#else
            savedLocation=Path.Combine(Application.persistentDataPath,file);
            File.WriteAllBytes(savedLocation,bytes);
#endif
            if(status!=null)status.text="Certificate saved: "+savedLocation;
            Debug.Log("ChemQuest certificate exported: "+savedLocation);
        }
        catch(Exception e)
        {
            if(status!=null)status.text="Export failed: "+e.Message;
            Debug.LogException(e);
        }
        finally
        {
            if(screenshot!=null)Destroy(screenshot);
            if(cropped!=null)Destroy(cropped);
        }
    }
#if UNITY_ANDROID && !UNITY_EDITOR
    private static int GetAndroidApiLevel()
    {
        using(var version=new AndroidJavaClass("android.os.Build$VERSION"))
            return version.GetStatic<int>("SDK_INT");
    }

    // Saves into Files > Downloads > ChemQuest on Android 10+.
    // MediaStore is the supported Android scoped-storage API for creating
    // public PDF and PNG documents without special storage permissions.
    private static string SaveInAndroidDownloads(string file,byte[] bytes,bool pdf)
    {
        using(var player=new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
        using(var activity=player.GetStatic<AndroidJavaObject>("currentActivity"))
        using(var resolver=activity.Call<AndroidJavaObject>("getContentResolver"))
        using(var downloads=new AndroidJavaClass("android.provider.MediaStore$Downloads"))
        using(var collection=downloads.GetStatic<AndroidJavaObject>("EXTERNAL_CONTENT_URI"))
        using(var values=new AndroidJavaObject("android.content.ContentValues"))
        {
            values.Call("put","_display_name",file);
            values.Call("put","mime_type",pdf?"application/pdf":"image/png");
            values.Call("put","relative_path","Download/ChemQuest/");
            using(var pending=new AndroidJavaObject("java.lang.Integer",1))
                values.Call("put","is_pending",pending);
            AndroidJavaObject uri=null;
            bool finished=false;
            try
            {
                uri=resolver.Call<AndroidJavaObject>("insert",collection,values);
                if(uri==null)
                    throw new IOException("Android Downloads is not available.");
                using(var stream=resolver.Call<AndroidJavaObject>("openOutputStream",uri))
                {
                    if(stream==null)
                        throw new IOException("Could not open the Downloads file.");
                    // JNI forwards C# byte[] as a Java byte[].
                    stream.Call("write",bytes);
                    stream.Call("flush");
                }
                values.Call("clear");
                using(var published=new AndroidJavaObject("java.lang.Integer",0))
                    values.Call("put","is_pending",published);
                resolver.Call<int>("update",uri,values,null,null);
                finished=true;
                return "Downloads/ChemQuest/"+file;
            }
            finally
            {
                if(uri!=null)
                {
                    if(!finished)
                    {
                        try { resolver.Call<int>("delete",uri,null,null); }
                        catch(Exception cleanupError)
                        { Debug.LogWarning("Could not remove incomplete certificate: "+cleanupError.Message); }
                    }
                    uri.Dispose();
                }
            }
        }
    }
#endif

    // Minimal standards-compliant one-page PDF with a JPEG image embedded.
    private static byte[] EncodePdf(byte[] jpg,int width,int height)
    {
        using(var stream=new MemoryStream())
        {
            var offsets=new List<long>{0};
            Action<string> write=s=>{var data=Encoding.ASCII.GetBytes(s);stream.Write(data,0,data.Length);};
            write("%PDF-1.4\n");
            Action<int,string> obj=(id,contents)=>{
                offsets.Add(stream.Position);write(id+" 0 obj\n"+contents+"\nendobj\n");
            };
            obj(1,"<< /Type /Catalog /Pages 2 0 R >>");
            obj(2,"<< /Type /Pages /Kids [3 0 R] /Count 1 >>");
            obj(3,"<< /Type /Page /Parent 2 0 R /MediaBox [0 0 842 463] /Resources << /XObject << /Im0 5 0 R >> >> /Contents 4 0 R >>");
            string content="q 842 0 0 463 0 0 cm /Im0 Do Q\n";
            obj(4,"<< /Length "+Encoding.ASCII.GetByteCount(content)+" >>\nstream\n"+content+"endstream");
            offsets.Add(stream.Position);
            write("5 0 obj\n<< /Type /XObject /Subtype /Image /Width "+width+
                " /Height "+height+" /ColorSpace /DeviceRGB /BitsPerComponent 8 /Filter /DCTDecode /Length "+
                jpg.Length+" >>\nstream\n");
            stream.Write(jpg,0,jpg.Length);
            write("\nendstream\nendobj\n");
            long xref=stream.Position;
            write("xref\n0 6\n0000000000 65535 f \n");
            for(int i=1;i<=5;i++)write(offsets[i].ToString("D10")+" 00000 n \n");
            write("trailer\n<< /Root 1 0 R /Size 6 >>\nstartxref\n"+xref+"\n%%EOF");
            return stream.ToArray();
        }
    }
}
