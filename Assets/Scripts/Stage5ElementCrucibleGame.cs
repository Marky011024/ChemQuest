using System;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using TMPro;

// ChemQuest Stage 5: gameplay follows the revised Element Crucible manuscript.
// Samples are fictional teaching examples, not identified real chemicals.
public class Stage5ElementCrucibleGame : MonoBehaviour
{
    public int Level=1;
    public Sprite EnergySprite;
    public Sprite BackgroundSprite;
    private static readonly Color Navy=new Color32(9,23,45,255);
    private static readonly Color Panel=new Color32(23,48,78,255);
    private static readonly Color Teal=new Color32(20,139,147,255);
    private static readonly Color Cyan=new Color32(80,198,243,255);
    private static readonly Color Gold=new Color32(255,206,100,255);
    private readonly string[] samples={"A","B","C"};
    private readonly string[] thermal={"Softens/melts at low setting","Remains solid under this heating range","Remains solid under this heating range"};
    private readonly string[] mechanical={"Soft material; little shape retention","Brittle: chips/fragments after impact","Malleable: bends/flattens without shattering"};
    private readonly string[] types={"MOLECULAR","IONIC","METALLIC"};
    private int selected=-1,wrong,completedCount;
    private bool failed,completed,paused;
    private readonly bool[] examined=new bool[3];
    private readonly bool[] classified=new bool[3];
    private readonly bool[,] probed=new bool[3,3];
    private int[] selectedBin={-1,-1,-1};
    private string stateName="SOLID";
    private int stateIndex;
    private TMP_Text feedback,progress,scoreText,finalScore,energyText,timer,selectedLabel,evidenceText,resultLabel;
    private GameObject failPanel,completePanel,pausePanel,emptyPanel;
    private GameObject level1BowPanel,level2BowPanel,level3BowPanel;
    private TMP_Text level3BowQuestion,level3BowHint;
    private int level3BowStep=-1;
    private ChemQuestBowData.Snapshot approvedBow;
    private TMP_Text level2BowQuestion,level2BowHint;
    private int level2BowStep=-1;
    private TMP_Text level1BowQuestion,level1BowHint;
    private int level1BowStep=-1;
    private Slider heat;
    private Stage5VisualLabDemo visualLab;
    private Stage5ReferenceLayout exactReference;
    private Transform root;
    private float nextEnergyUpdate;
    public bool CanInteract=>!failed&&!completed&&!paused&&Time.timeScale>0&&
        EnergyManager.Instance!=null&&EnergyManager.Instance.HasEnergy;
    private string Header=>Level==1?"THERMAL RESISTANCE TRIAL":
        Level==2?"HARDNESS & DUCTILITY ASSAY":"SOLUTION & PHASE CONDUCTIVITY";
    private string Instructions=>Level==1?
        "Drag each unknown sample onto the heating bench. Adjust heat and TEST to record evidence.":
        Level==2?"Drag samples onto the mechanical bench. Use STRIKE and PRESS to compare breaking and deformation.":
        "Test SOLID, MOLTEN and AQUEOUS conditions when applicable. Then drag A/B/C into the classification bins.";

    private void Start()
    {
        Time.timeScale=1;
        EnsureInput();
        if(EnergyManager.Instance==null)new GameObject("SharedEnergyManager",typeof(EnergyManager));
        if(GameObject.Find("Stage5Level"+Level+"Canvas")==null)BuildEditableUI();
        root=GameObject.Find("Stage5Level"+Level+"Canvas").transform;
        if(Level==1)PolishStage5Level1Layout();
        PolishStage5ReferenceLayout();
        Bind();
        // Each laboratory run starts with an empty heater and zero power.
        // No previous slider value should carry into an untested sample.
        if(Level==1 && heat!=null)
        {
            heat.SetValueWithoutNotify(0f);
            UpdateHeatReadout(0f);
        }
        // Add actual animated experiments inside the existing drop station.
        // All overlays are non-raycasting so drag/drop controls keep working.
        var station = Find(root,"TestStation") as RectTransform;
        if(station!=null)
        {
            visualLab=GetComponent<Stage5VisualLabDemo>();
            if(visualLab==null)visualLab=gameObject.AddComponent<Stage5VisualLabDemo>();
            visualLab.Initialize(Level,station);
            // The animated bench has its own live state label; hide the two
            // old centered text overlays so they cannot cover melting,
            // fragments, probes, or the moving ions. All evidence remains
            // available in Lab Notebook and the bottom feedback strip.
            if(selectedLabel!=null)selectedLabel.enabled=false;
            if(resultLabel!=null)resultLabel.enabled=false;
            if(Level==1 && heat!=null)visualLab.SetHeat(heat.value);
        }
        else Debug.LogWarning("CHEMQUEST Stage 5: TestStation was not found for visual simulation.");
        // Match every visible heater, hammer, press, and conductivity object
        // to the three full reference illustrations. The existing original
        // controls remain the only elements driving game state.
        exactReference=GetComponent<Stage5ReferenceLayout>();
        if(exactReference==null)exactReference=gameObject.AddComponent<Stage5ReferenceLayout>();
        if(exactReference.Initialize(Level,root,visualLab))
        {
            UpdateEvidence();
            if(Level==1 && heat!=null)exactReference.ReferenceHeatChanged(heat.value);
            if(progress!=null)exactReference.ReferenceSetProgress(progress.text);
        }
        if(Level==1)EnsureLevel1BowPanel();
        if(Level==2)EnsureLevel2BowPanel();
        if(Level==3)EnsureLevel3BowPanel();
        RefreshEnergy();
    }

    public void BuildEditableUI()
    {
        if(GameObject.Find("Stage5Level"+Level+"Canvas")!=null)return;
        var canvasGO=new GameObject("Stage5Level"+Level+"Canvas",typeof(RectTransform),
            typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));
        var canvas=canvasGO.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;
        var scaler=canvasGO.GetComponent<CanvasScaler>();
        scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution=new Vector2(1280,720);
        scaler.matchWidthOrHeight=1f;
        var back=Image(canvasGO.transform,"Background",Vector2.zero,new Vector2(1280,720),Navy);
        back.sprite=BackgroundSprite;back.raycastTarget=false;
        back.rectTransform.anchorMin=Vector2.zero;back.rectTransform.anchorMax=Vector2.one;
        back.rectTransform.offsetMin=Vector2.zero;back.rectTransform.offsetMax=Vector2.zero;
        if(BackgroundSprite!=null)
        {
            var shade=Image(canvasGO.transform,"DarkOverlay",Vector2.zero,
                new Vector2(1280,720),new Color32(5,16,35,222));
            shade.raycastTarget=false;shade.rectTransform.anchorMin=Vector2.zero;
            shade.rectTransform.anchorMax=Vector2.one;
            shade.rectTransform.offsetMin=Vector2.zero;shade.rectTransform.offsetMax=Vector2.zero;
        }
        Txt(canvasGO.transform,"StageText","STAGE 5   |   LEVEL "+Level,19,new Vector2(0,333),
            new Vector2(760,31),Cyan);
        Txt(canvasGO.transform,"LevelTitle",Header,31,new Vector2(0,290),
            new Vector2(980,51),Color.white);
        Txt(canvasGO.transform,"Instructions",Instructions,18,new Vector2(0,244),
            new Vector2(1070,50),Color.white);
        Txt(canvasGO.transform,"Score","SCORE\n000000",18,new Vector2(540,313),
            new Vector2(125,56),Gold);
        Txt(canvasGO.transform,"EnergyLabel","ENERGY",13,new Vector2(-555,350),
            new Vector2(120,24),Color.white);
        for(int i=0;i<5;i++)
        {
            var img=Image(canvasGO.transform,"Energy"+(i+1),new Vector2(-552+i*43,307),
                new Vector2(35,41),EnergySprite==null?Gold:Color.white);
            if(EnergySprite!=null){img.sprite=EnergySprite;img.preserveAspect=true;}
            img.raycastTarget=false;
        }
        Txt(canvasGO.transform,"EnergyCount","5 / 5",14,
            new Vector2(-315,340),new Vector2(80,27),Color.white);
        Btn(canvasGO.transform,"MenuButton","MENU",new Vector2(-535,238),
            new Vector2(132,44),new Color32(46,84,122,255));

        var board=Image(canvasGO.transform,"LabBoard",new Vector2(0,-6),
            new Vector2(1080,420),Panel);board.raycastTarget=false;
        Txt(board.transform,"BoardTitle",Level==1?"HEATING WORKBENCH":Level==2?
            "MECHANICAL PROPERTY WORKBENCH":"ELECTRICAL CONDUCTIVITY WORKBENCH",19,
            new Vector2(0,182),new Vector2(820,36),Cyan);
        var bank=Image(board.transform,"SampleBank",new Vector2(-340,-25),
            new Vector2(260,275),new Color32(12,33,58,255));bank.raycastTarget=false;
        Txt(bank.transform,"BankLabel","UNKNOWN SAMPLES",18,new Vector2(0,111),
            new Vector2(240,35),Color.white);
        for(int i=0;i<3;i++)
        {
            var token=Btn(bank.transform,"Sample"+i,"SAMPLE "+samples[i],
                new Vector2(0,55-i*62),new Vector2(194,53),
                i==0?new Color32(75,124,175,255):i==1?
                new Color32(124,93,148,255):new Color32(72,143,130,255));
            // Button remains for keyboard/touch accessibility; drag is the primary interaction.
            token.gameObject.AddComponent<CanvasGroup>();
            token.gameObject.AddComponent<Stage5SampleDrag>().SampleIndex=i;
        }
        var station=Image(board.transform,"TestStation",new Vector2(35,2),
            new Vector2(430,284),new Color32(14,38,67,255));
        station.gameObject.AddComponent<Stage5SampleDrop>().BinIndex=-1;
        Txt(station.transform,"StationLabel","DROP A SAMPLE HERE",19,
            new Vector2(0,94),new Vector2(395,45),Gold);
        Txt(station.transform,"SelectedSample","NO SAMPLE LOADED",22,
            new Vector2(0,20),new Vector2(398,52),Color.white);
        Txt(station.transform,"ExperimentResult","Observe the selected sample",16,
            new Vector2(0,-73),new Vector2(392,82),Cyan);
        var indicator=Image(station.transform,"TestIndicator",new Vector2(0,-123),
            new Vector2(100,12),new Color32(70,90,120,255));
        indicator.raycastTarget=false;
        var panel=Image(board.transform,"EvidenceBoard",new Vector2(385,-20),
            new Vector2(230,296),new Color32(12,33,58,255));panel.raycastTarget=false;
        Txt(panel.transform,"EvidenceTitle","LAB NOTEBOOK",18,new Vector2(0,119),
            new Vector2(215,34),Gold);
        Txt(panel.transform,"EvidenceText","A: NOT TESTED\n\nB: NOT TESTED\n\nC: NOT TESTED",
            15,new Vector2(0,-10),new Vector2(212,215),Color.white);

        if(Level==1)
        {
            Txt(canvasGO.transform,"HeatLabel","HEAT SETTING",16,
                new Vector2(-310,-238),new Vector2(180,31),Gold);
            var sliderGO=new GameObject("HeatSlider",typeof(RectTransform),typeof(Slider));
            sliderGO.transform.SetParent(canvasGO.transform,false);
            var rt=sliderGO.GetComponent<RectTransform>();
            rt.sizeDelta=new Vector2(310,35);rt.anchoredPosition=new Vector2(-90,-242);
            var bg=Image(sliderGO.transform,"Track",Vector2.zero,
                new Vector2(310,12),new Color32(45,85,116,255));
            var fill=Image(sliderGO.transform,"Fill",new Vector2(-75,0),
                new Vector2(155,12),Teal);
            var knob=Image(sliderGO.transform,"Handle",new Vector2(0,0),
                new Vector2(25,30),Gold);
            var s=sliderGO.GetComponent<Slider>();
            s.targetGraphic=knob;s.fillRect=fill.rectTransform;
            s.handleRect=knob.rectTransform;s.minValue=0;s.maxValue=100;s.value=0;
            Btn(canvasGO.transform,"TestButton","APPLY HEAT / OBSERVE",
                new Vector2(330,-242),new Vector2(320,48),Teal);
        }
        else if(Level==2)
        {
            Btn(canvasGO.transform,"StrikeButton","STRIKE SAMPLE",
                new Vector2(-150,-242),new Vector2(260,51),new Color32(123,77,104,255));
            Btn(canvasGO.transform,"PressButton","PRESS SAMPLE",
                new Vector2(160,-242),new Vector2(260,51),Teal);
        }
        else
        {
            Btn(canvasGO.transform,"SolidButton","SOLID",new Vector2(-342,-236),
                new Vector2(160,43),new Color32(58,89,137,255));
            Btn(canvasGO.transform,"MoltenButton","MOLTEN",new Vector2(-155,-236),
                new Vector2(160,43),new Color32(58,89,137,255));
            Btn(canvasGO.transform,"AqueousButton","AQUEOUS",new Vector2(30,-236),
                new Vector2(160,43),new Color32(58,89,137,255));
            Btn(canvasGO.transform,"ProbeButton","TEST PROBE",new Vector2(260,-236),
                new Vector2(245,43),Teal);
            for(int j=0;j<3;j++)
            {
                var bin=Image(canvasGO.transform,"Bin"+j,
                    new Vector2(-330+j*330,-307),new Vector2(285,57),
                    new Color32(23,92,120,255));
                bin.gameObject.AddComponent<Stage5SampleDrop>().BinIndex=j;
                Txt(bin.transform,"Label",j==0?"IONIC COMPOUND":j==1?
                    "COVALENT MOLECULE":"METALLIC ELEMENT",16,Vector2.zero,
                    new Vector2(272,52),Color.white);
            }
        }
        Txt(canvasGO.transform,"Progress","PROGRESS  0 / 3",18,new Vector2(0,-278),
            new Vector2(400,31),Cyan);
        Txt(canvasGO.transform,"Feedback","Perform the experiment and record observations.",16,
            new Vector2(0,-353),new Vector2(980,36),Gold);
        Btn(canvasGO.transform,"SubmitButton",Level==3?"CHECK CLASSIFICATION":"SUBMIT LAB RESULTS",
            new Vector2(440,-352),new Vector2(230,45),Teal);

        pausePanel=Modal(canvasGO.transform,"PausePanel","GAME PAUSED","Your experiment has been paused.");
        Btn(pausePanel.transform,"ContinueButton","CONTINUE",new Vector2(0,5),
            new Vector2(290,58),Teal);
        Btn(pausePanel.transform,"PauseLevelButton","LEVEL SELECTION",new Vector2(0,-78),
            new Vector2(290,58),new Color32(45,83,123,255));
        Btn(pausePanel.transform,"PauseStageButton","STAGE SELECTION",new Vector2(0,-159),
            new Vector2(290,58),new Color32(45,83,123,255));
        pausePanel.SetActive(false);
        failPanel=Modal(canvasGO.transform,"FailedPanel","STAGE FAILED!",
            "Second incorrect submission. One energy has been deducted.");
        Btn(failPanel.transform,"RetryButton","RETRY",new Vector2(-156,-130),
            new Vector2(270,61),Teal);
        Btn(failPanel.transform,"FailLevelButton","LEVEL SELECTION",new Vector2(156,-130),
            new Vector2(270,61),new Color32(45,83,123,255));
        failPanel.SetActive(false);
        completePanel=Modal(canvasGO.transform,"CompletePanel",
            Level==3?"ELEMENT CRUCIBLE COMPLETE!":"LEVEL COMPLETE!",
            "Workbench observations recorded successfully.");
        Txt(completePanel.transform,"FinalScore","FINAL SCORE 000000",27,
            new Vector2(0,-33),new Vector2(640,50),Gold);
        Btn(completePanel.transform,"NextButton",Level==3?"STAGE SELECTION":"NEXT LEVEL",
            new Vector2(160,-139),new Vector2(280,58),Teal);
        Btn(completePanel.transform,"CompleteLevelButton","LEVEL SELECTION",
            new Vector2(-160,-139),new Vector2(280,58),new Color32(45,83,123,255));
        completePanel.SetActive(false);
        emptyPanel=Modal(canvasGO.transform,"OutOfEnergyPanel","OUT OF ENERGY",
            "Energy automatically regenerates every 15 minutes.");
        Txt(emptyPanel.transform,"EnergyTimer","NEXT ENERGY 15:00",23,
            new Vector2(0,-55),new Vector2(620,44),Gold);
        Btn(emptyPanel.transform,"EmptyLevelButton","LEVEL SELECTION",
            new Vector2(0,-152),new Vector2(300,55),Teal);
        emptyPanel.SetActive(false);
        if(Level==1)EnsureLevel1BowPanel();
        if(Level==2)EnsureLevel2BowPanel();
        if(Level==3)EnsureLevel3BowPanel();
    }


    // Polishes an existing serialized Stage5Level1 scene, so none of the
    // gameplay components, drag targets, or scoring logic are replaced.
    // Positions use the 1280x720 canvas reference resolution.
    public void PolishStage5Level1Layout()
    {
        if(Level!=1)return;
        Transform canvas=GameObject.Find("Stage5Level1Canvas")?.transform;
        if(canvas==null)return;

        // The illustrated background already contains the Stage 5 branding.
        // Remove only duplicate floating headings that cover it.
        foreach(string name in new[]{"StageText","LevelTitle","Instructions"})
        {
            Transform duplicate=Find(canvas,name);
            if(duplicate!=null)duplicate.gameObject.SetActive(false);
        }

        Transform board=Find(canvas,"LabBoard");
        SetRect(board,new Vector2(0,-24),new Vector2(1100,486));
        Image boardImage=board?.GetComponent<Image>();
        if(boardImage!=null)
        {
            boardImage.color=new Color32(15,40,71,255);
            var outline=boardImage.GetComponent<Outline>();
            if(outline==null)outline=boardImage.gameObject.AddComponent<Outline>();
            outline.effectColor=new Color32(65,168,212,200);
            outline.effectDistance=new Vector2(1.5f,1.5f);
        }

        var title=Find(board,"BoardTitle")?.GetComponent<TMP_Text>();
        if(title!=null)
        {
            title.text="THERMAL RESISTANCE TRIAL";
            title.fontStyle=FontStyles.Bold;
            title.color=Gold;
            title.fontSize=25;
            SetRect(title.transform,new Vector2(0,200),new Vector2(920,43));
        }
        Transform prompt=Find(board,"Stage5Level1Prompt");
        if(prompt==null)
        {
            var text=Txt(board,"Stage5Level1Prompt",
                "Drag each unknown sample onto the heating bench. Apply heat and record evidence.",
                16,new Vector2(0,164),new Vector2(1000,33),Color.white);
            prompt=text.transform;
        }
        else
        {
            var text=prompt.GetComponent<TMP_Text>();
            if(text!=null)text.text=
                "Drag each unknown sample onto the heating bench. Apply heat and record evidence.";
        }
        SetRect(prompt,new Vector2(0,164),new Vector2(1000,33));

        Transform bank=Find(board,"SampleBank");
        SetRect(bank,new Vector2(-383,4),new Vector2(260,245));
        SetRect(Find(bank,"BankLabel"),new Vector2(0,99),new Vector2(248,30));
        for(int i=0;i<3;i++)
            SetRect(Find(bank,"Sample"+i),
                new Vector2(0,42-i*64),new Vector2(216,53));

        Transform station=Find(board,"TestStation");
        SetRect(station,new Vector2(-8,4),new Vector2(430,245));
        SetRect(Find(station,"StationLabel"),new Vector2(0,78),new Vector2(405,39));
        SetRect(Find(station,"SelectedSample"),new Vector2(0,10),new Vector2(410,48));
        SetRect(Find(station,"ExperimentResult"),new Vector2(0,-65),new Vector2(410,58));
        SetRect(Find(station,"TestIndicator"),new Vector2(0,-103),new Vector2(100,10));

        Transform notebook=Find(board,"EvidenceBoard");
        SetRect(notebook,new Vector2(392,4),new Vector2(244,245));
        SetRect(Find(notebook,"EvidenceTitle"),new Vector2(0,98),new Vector2(235,32));
        SetRect(Find(notebook,"EvidenceText"),new Vector2(0,-12),new Vector2(232,178));

        // Place the slider and its fill/handle safely within the lab panel.
        Transform heatCaption=Find(canvas,"HeatLabel");
        SetRect(heatCaption,new Vector2(-367,-201),new Vector2(190,31));
        if(heatCaption!=null)
        {
            var label=heatCaption.GetComponent<TMP_Text>();
            if(label!=null){label.text="HEAT LEVEL";label.fontSize=16;}
        }
        Slider slider=Find(canvas,"HeatSlider")?.GetComponent<Slider>();
        if(slider!=null)
        {
            SetRect(slider.transform,new Vector2(65,-201),new Vector2(600,45));
            RectTransform track=Find(slider.transform,"Track")?.GetComponent<RectTransform>();
            if(track!=null)
            {
                track.anchorMin=track.anchorMax=new Vector2(.5f,.5f);
                track.pivot=new Vector2(.5f,.5f);
                track.anchoredPosition=Vector2.zero;
                track.sizeDelta=new Vector2(600,14);
            }
            RectTransform fill=slider.fillRect;
            if(fill!=null)
            {
                fill.anchorMin=fill.anchorMax=new Vector2(0,.5f);
                fill.pivot=new Vector2(0,.5f);
                fill.anchoredPosition=Vector2.zero;
                fill.sizeDelta=new Vector2(0,14);
            }
            RectTransform handle=slider.handleRect;
            if(handle!=null)
            {
                handle.anchorMin=handle.anchorMax=new Vector2(0,.5f);
                handle.pivot=new Vector2(.5f,.5f);
                handle.anchoredPosition=Vector2.zero;
                handle.sizeDelta=new Vector2(28,34);
            }
            slider.direction=Slider.Direction.LeftToRight;
        }

        // Show the actual slider setting as a percentage (not a temperature).
        // The experiment currently uses a 0-100 relative heat input.
        Transform readout=Find(canvas,"HeatValueText");
        if(readout==null)
            readout=Txt(canvas,"HeatValueText","HEAT: 0%",16,
                new Vector2(445,-201),new Vector2(120,33),Gold).transform;
        SetRect(readout,new Vector2(445,-201),new Vector2(120,33));
        var valueText=readout.GetComponent<TMP_Text>();
        if(valueText!=null && slider!=null)
            valueText.text="HEAT: "+Mathf.RoundToInt(slider.value)+"%";

        // Raise the action row and give progress its own dark plate.
        const float actionY=-304f;
        Transform progressPlate=Find(canvas,"Level1ProgressPlate");
        if(progressPlate==null)
        {
            var image=Image(canvas,"Level1ProgressPlate",new Vector2(0,actionY),
                new Vector2(300,50),new Color32(10,34,63,255));
            image.raycastTarget=false;
            progressPlate=image.transform;
            var edge=image.gameObject.AddComponent<Outline>();
            edge.effectColor=new Color32(55,183,223,255);
            edge.effectDistance=new Vector2(1,1);
        }
        SetRect(progressPlate,new Vector2(0,actionY),new Vector2(300,50));
        // Behind the progress text and controls, but in front of the background.
        progressPlate.SetSiblingIndex(Mathf.Max(0,Find(canvas,"LabBoard").GetSiblingIndex()+1));
        SetRect(Find(canvas,"TestButton"),new Vector2(-326,actionY),new Vector2(284,50));
        SetRect(Find(canvas,"Progress"),new Vector2(0,actionY),new Vector2(292,42));
        SetRect(Find(canvas,"SubmitButton"),new Vector2(327,actionY),new Vector2(283,50));
        var submit=Find(canvas,"SubmitButton")?.GetComponentInChildren<TMP_Text>(true);
        if(submit!=null)
        {
            submit.text="SUBMIT LAB RESULTS";
            submit.enableAutoSizing=true;
            submit.fontSizeMin=13;
            submit.fontSizeMax=18;
        }
        var progressLabel=Find(canvas,"Progress")?.GetComponent<TMP_Text>();
        if(progressLabel!=null)
        {
            progressLabel.fontSize=17;
            progressLabel.fontStyle=FontStyles.Bold;
            progressLabel.enableAutoSizing=true;
            progressLabel.fontSizeMin=15;
            progressLabel.fontSizeMax=17;
            progressLabel.textWrappingMode=TextWrappingModes.NoWrap;
        }

        // Dedicated lower workbench strip: not part of the action button row.
        Transform instructionStrip=Find(canvas,"Level1InstructionStrip");
        if(instructionStrip==null)
        {
            var background=Image(canvas,"Level1InstructionStrip",
                new Vector2(0,-243),new Vector2(930,31),
                new Color32(10,34,63,255));
            background.raycastTarget=false;
            instructionStrip=background.transform;
            var line=background.gameObject.AddComponent<Outline>();
            line.effectColor=new Color32(39,143,183,190);
            line.effectDistance=new Vector2(1,1);
        }
        SetRect(instructionStrip,new Vector2(0,-243),new Vector2(930,31));
        instructionStrip.GetComponent<Image>().raycastTarget=false;
        instructionStrip.SetSiblingIndex(
            Mathf.Max(0,Find(canvas,"LabBoard").GetSiblingIndex()+1));

        var feedbackText=Find(canvas,"Feedback")?.GetComponent<TMP_Text>();
        if(feedbackText!=null)
        {
            SetRect(feedbackText.transform,new Vector2(0,-243),new Vector2(890,27));
            feedbackText.enableAutoSizing=true;
            feedbackText.fontSizeMin=12;
            feedbackText.fontSizeMax=16;
            feedbackText.textWrappingMode=TextWrappingModes.NoWrap;
        }
    }

    // Reference-matched styling shared by all three Stage 5 workbenches.
    // All original interactable components, sample-drag scripts, listeners,
    // and data collectors remain unchanged.
    public void PolishStage5ReferenceLayout()
    {
        var canvas=GameObject.Find("Stage5Level"+Level+"Canvas")?.transform;
        if(canvas==null)return;
        Transform board=Find(canvas,"LabBoard");
        if(board==null)return;

        foreach(var name in new[]{"StageText","LevelTitle","Instructions"})
        {
            var duplicate=Find(canvas,name);
            if(duplicate!=null)duplicate.gameObject.SetActive(false);
        }

        SetRect(board,new Vector2(0,-24),new Vector2(1100,486));
        var boardImage=board.GetComponent<Image>();
        if(boardImage!=null)
        {
            boardImage.color=new Color32(7,31,63,251);
            boardImage.raycastTarget=false;
            AddGlowBorder(boardImage,new Color32(65,198,245,230),new Vector2(2,2));
        }
        var title=Find(board,"BoardTitle")?.GetComponent<TMP_Text>();
        if(title!=null)
        {
            title.text=Header;
            title.fontSize=27;
            title.color=Gold;
            title.fontStyle=FontStyles.Bold;
            SetRect(title.transform,new Vector2(0,205),new Vector2(1020,43));
        }

        var prompt=Find(board,"Stage5ReferencePrompt");
        if(prompt==null)
            prompt=Txt(board,"Stage5ReferencePrompt",Instructions,15,
                new Vector2(0,168),new Vector2(1020,32),Color.white).transform;
        var promptLabel=prompt.GetComponent<TMP_Text>();
        if(promptLabel!=null)promptLabel.text=Instructions;
        SetRect(prompt,new Vector2(0,168),new Vector2(1020,32));

        // Retire the old Level 1 prompt so the reference-style text is not doubled.
        var previousPrompt=Find(board,"Stage5Level1Prompt");
        if(previousPrompt!=null)previousPrompt.gameObject.SetActive(false);

        Transform bank=Find(board,"SampleBank");
        Transform station=Find(board,"TestStation");
        Transform notebook=Find(board,"EvidenceBoard");
        SetRect(bank,new Vector2(-391,5),new Vector2(262,245));
        SetRect(station,new Vector2(-11,5),new Vector2(475,245));
        SetRect(notebook,new Vector2(392,5),new Vector2(234,245));
        DecoratePanel(bank);
        DecoratePanel(station);
        DecoratePanel(notebook);
        SetRect(Find(bank,"BankLabel"),new Vector2(0,99),new Vector2(252,31));
        SetRect(Find(notebook,"EvidenceTitle"),new Vector2(0,99),new Vector2(224,31));
        for(int i=0;i<3;i++)
        {
            var token=Find(bank,"Sample"+i);
            SetRect(token,new Vector2(0,47-i*67),new Vector2(228,56));
            var background=token?.GetComponent<Image>();
            if(background!=null)
            {
                background.color=i==0?new Color32(33,117,192,255):
                    i==1?new Color32(110,57,161,255):new Color32(12,151,153,255);
                AddGlowBorder(background,new Color32(77,196,244,190),new Vector2(1.4f,1.4f));
            }
            var text=token?.GetComponentInChildren<TMP_Text>(true);
            if(text!=null){text.fontSize=19;text.fontStyle=FontStyles.Bold;}
        }
        var notebookText=Find(notebook,"EvidenceText")?.GetComponent<TMP_Text>();
        if(notebookText!=null)
        {
            SetRect(notebookText.transform,new Vector2(0,-9),new Vector2(216,172));
            notebookText.fontSize=14;
            notebookText.enableAutoSizing=true;
            notebookText.fontSizeMin=11;
            notebookText.fontSizeMax=14;
            notebookText.color=new Color32(225,240,251,255);
        }
        // The new demo owns this text. Leaving the original label active
        // caused the unreadable orange-over-orange collision in screenshots.
        var stationLabel=Find(station,"StationLabel");
        if(stationLabel!=null)stationLabel.gameObject.SetActive(false);
        var testIndicator=Find(station,"TestIndicator");
        if(testIndicator!=null)testIndicator.gameObject.SetActive(false);

        // Keep the original controls clickable; decorate rather than replace.
        var buttonNames=new[]{"TestButton","StrikeButton","PressButton",
            "ProbeButton","SubmitButton","SolidButton","MoltenButton",
            "AqueousButton"};
        foreach(var name in buttonNames)
        {
            var action=Find(canvas,name);
            var img=action?.GetComponent<Image>();
            if(img!=null)AddGlowBorder(img,new Color32(77,202,239,220),new Vector2(1.3f,1.3f));
            var text=action?.GetComponentInChildren<TMP_Text>(true);
            if(text!=null) {text.fontStyle=FontStyles.Bold; text.enableAutoSizing=true;
                text.fontSizeMin=11; text.fontSizeMax=19;}
        }
        var progressLabel=Find(canvas,"Progress")?.GetComponent<TMP_Text>();
        if(progressLabel!=null)
        {
            progressLabel.color=Cyan;
            progressLabel.fontStyle=FontStyles.Bold;
        }
    }

    private static void DecoratePanel(Transform obj)
    {
        var image=obj?.GetComponent<Image>();
        if(image==null)return;
        image.color=new Color32(5,30,59,252);
        // Station is a functional drop target, so preserve its raycasting state.
        AddGlowBorder(image,new Color32(46,169,231,217),new Vector2(1.4f,1.4f));
    }

    private static void AddGlowBorder(Image target,Color color,Vector2 distance)
    {
        var existing=target.GetComponent<Outline>();
        if(existing==null)existing=target.gameObject.AddComponent<Outline>();
        existing.effectColor=color;existing.effectDistance=distance;
        existing.useGraphicAlpha=false;
    }

    private static void SetRect(Transform target,Vector2 position,Vector2 size)
    {
        if(target==null)return;
        var rect=target.GetComponent<RectTransform>();
        if(rect==null)return;
        rect.anchorMin=rect.anchorMax=new Vector2(.5f,.5f);
        rect.pivot=new Vector2(.5f,.5f);
        rect.anchoredPosition=position;
        rect.sizeDelta=size;
    }

    private static Image Image(Transform parent,string name,Vector2 pos,Vector2 size,Color tint)
    {
        var go=new GameObject(name,typeof(RectTransform),typeof(Image));
        go.transform.SetParent(parent,false);var r=go.GetComponent<RectTransform>();
        r.sizeDelta=size;r.anchoredPosition=pos;
        var image=go.GetComponent<Image>();image.color=tint;
        return image;
    }
    private static TMP_Text Txt(Transform parent,string name,string value,int font,Vector2 pos,Vector2 size,Color color)
    {
        var go=new GameObject(name,typeof(RectTransform),typeof(TextMeshProUGUI));
        go.transform.SetParent(parent,false);var r=go.GetComponent<RectTransform>();
        r.sizeDelta=size;r.anchoredPosition=pos;
        var txt=go.GetComponent<TextMeshProUGUI>();txt.text=value;
        txt.fontSize=font;txt.color=color;txt.alignment=TextAlignmentOptions.Center;
        txt.raycastTarget=false;txt.textWrappingMode=TextWrappingModes.Normal;
        return txt;
    }
    private static Button Btn(Transform parent,string name,string caption,Vector2 pos,Vector2 size,Color color)
    {
        var image=Image(parent,name,pos,size,color);
        var btn=image.gameObject.AddComponent<Button>();
        btn.targetGraphic=image;
        Txt(image.transform,"Caption",caption,18,Vector2.zero,size,Color.white);
        return btn;
    }
    private static GameObject Modal(Transform parent,string name,string heading,string info)
    {
        var backdrop=Image(parent,name,Vector2.zero,new Vector2(1280,720),new Color32(5,13,29,236));
        var r=backdrop.rectTransform;r.anchorMin=Vector2.zero;r.anchorMax=Vector2.one;
        r.offsetMin=Vector2.zero;r.offsetMax=Vector2.zero;
        var card=Image(backdrop.transform,"ModalCard",Vector2.zero,
            new Vector2(720,420),Panel);card.raycastTarget=false;
        Txt(backdrop.transform,"Title",heading,36,new Vector2(0,121),new Vector2(680,71),Gold);
        Txt(backdrop.transform,"Description",info,20,new Vector2(0,40),
            new Vector2(675,100),Color.white);
        return backdrop.gameObject;
    }
    private static Transform Find(Transform parent,string name)
    {
        if(parent==null)return null;
        foreach(var child in parent.GetComponentsInChildren<Transform>(true))
            if(child.name==name)return child;
        return null;
    }
    private static void EnsureInput()
    {
        var eventSystem=FindObjectOfType<EventSystem>();
        if(eventSystem==null)eventSystem=new GameObject("EventSystem",typeof(EventSystem)).GetComponent<EventSystem>();
        foreach(var legacy in eventSystem.GetComponents<StandaloneInputModule>())legacy.enabled=false;
        if(eventSystem.GetComponent<InputSystemUIInputModule>()==null)
        {
            var input=eventSystem.gameObject.AddComponent<InputSystemUIInputModule>();
            input.AssignDefaultActions();
        }
    }
    private void Wire(string name,Action action)
    {
        foreach(var b in root.GetComponentsInChildren<Button>(true))
        {
            if(b.name!=name)continue;
            b.onClick.RemoveAllListeners();
            b.onClick.AddListener(()=>action());
        }
    }
    private void Bind()
    {
        progress=Find(root,"Progress")?.GetComponent<TMP_Text>();
        feedback=Find(root,"Feedback")?.GetComponent<TMP_Text>();
        scoreText=Find(root,"Score")?.GetComponent<TMP_Text>();
        finalScore=Find(root,"FinalScore")?.GetComponent<TMP_Text>();
        energyText=Find(root,"EnergyCount")?.GetComponent<TMP_Text>();
        timer=Find(root,"EnergyTimer")?.GetComponent<TMP_Text>();
        selectedLabel=Find(root,"SelectedSample")?.GetComponent<TMP_Text>();
        resultLabel=Find(root,"ExperimentResult")?.GetComponent<TMP_Text>();
        evidenceText=Find(root,"EvidenceText")?.GetComponent<TMP_Text>();
        heat=Find(root,"HeatSlider")?.GetComponent<Slider>();
        if(Level==1 && heat!=null)
        {
            heat.onValueChanged.RemoveListener(UpdateHeatReadout);
            heat.onValueChanged.AddListener(UpdateHeatReadout);
            UpdateHeatReadout(heat.value);
        }
        pausePanel=Find(root,"PauseMenuPanel")?.gameObject;
        if(pausePanel==null)pausePanel=Find(root,"PausePanel")?.gameObject;
        failPanel=Find(root,"FailedPanel")?.gameObject;
        completePanel=Find(root,"CompletePanel")?.gameObject;
        emptyPanel=Find(root,"OutOfEnergyPanel")?.gameObject;
        foreach(var d in root.GetComponentsInChildren<Stage5SampleDrag>(true))
        {
            d.Game=this;d.ResetToken();
            int index=d.SampleIndex;
            var b=d.GetComponent<Button>();
            if(b!=null){b.onClick.RemoveAllListeners();b.onClick.AddListener(()=>LoadSample(index));}
        }
        foreach(var target in root.GetComponentsInChildren<Stage5SampleDrop>(true))target.Game=this;
        Wire("MenuButton",Pause);
        Wire("PauseButton",Pause);
        Wire("Stage5PauseButton",Pause);
        Wire("ContinueButton",Resume);
        Wire("PauseLevelButton",()=>Go("Stage5LevelSelection"));
        Wire("LevelSelectionButton",()=>Go("Stage5LevelSelection"));
        Wire("PauseStageButton",()=>Go("StageSelection"));
        Wire("StageSelectionButton",()=>Go("StageSelection"));
        Wire("RetryButton",()=>Go("Stage5Level"+Level));
        Wire("FailLevelButton",()=>Go("Stage5LevelSelection"));
        Wire("CompleteLevelButton",()=>Go("Stage5LevelSelection"));
        Wire("EmptyLevelButton",()=>Go("Stage5LevelSelection"));
        Wire("NextButton",()=>Go(Level==3?"StageSelection":"Stage5Level"+(Level+1)));
        // Update older serialized UI scenes without needing to rebuild Stage 5.
        if(Level==3 && completePanel!=null)
        {
            var nextText=Find(completePanel.transform,"NextButton")?.GetComponentInChildren<TMP_Text>(true);
            if(nextText!=null)nextText.text="STAGE SELECTION";
        }
        // Certificate is only shown when all 15 levels are completed.
        if(Level==3 && completePanel!=null)
        {
            var certificateButton=Find(completePanel.transform,"CertificateButton");
            if(certificateButton==null)
            {
                Btn(completePanel.transform,"CertificateButton","VIEW CERTIFICATE",
                    new Vector2(0,-77),new Vector2(292,48),Teal);
                certificateButton=Find(completePanel.transform,"CertificateButton");
            }
            // The certificate is a single, separate optional action.
            // Keep it above navigation, including for previously saved scenes.
            if(certificateButton!=null)
            {
                var certRect=certificateButton.GetComponent<RectTransform>();
                if(certRect!=null)
                {
                    certRect.anchorMin=certRect.anchorMax=new Vector2(.5f,.5f);
                    certRect.anchoredPosition=new Vector2(0,-77);
                    certRect.sizeDelta=new Vector2(292,48);
                }
            }
            var button=certificateButton?.GetComponent<Button>();
            if(button!=null)
            {
                button.onClick.RemoveAllListeners();
                button.onClick.AddListener(()=>Go("ChemQuestCertificate"));
                button.gameObject.SetActive(ChemQuestCertificate.AllLevelsComplete());
            }
        }
        Wire("TestButton",ApplyHeat);
        Wire("StrikeButton",()=>MechanicalTest(false));
        Wire("PressButton",()=>MechanicalTest(true));
        Wire("SolidButton",()=>SelectState(0));
        Wire("MoltenButton",()=>SelectState(1));
        Wire("AqueousButton",()=>SelectState(2));
        Wire("ProbeButton",Probe);
        Wire("SubmitButton",Submit);
        if(Level==1)EnsureLevel1BowPanel();
        if(Level==2)EnsureLevel2BowPanel();
        if(Level==3)EnsureLevel3BowPanel();
        foreach(var panel in new[]{pausePanel,failPanel,completePanel,emptyPanel})
            if(panel!=null)panel.SetActive(false);
        selected=-1;wrong=0;completedCount=0;failed=completed=paused=false;
        level1BowStep=-1;
        level2BowStep=-1;
        level3BowStep=-1;
        for(int i=0;i<3;i++){examined[i]=classified[i]=false;selectedBin[i]=-1;
            for(int j=0;j<3;j++)probed[i,j]=false;}
        UpdateEvidence();
        RefreshBins();
        if(feedback!=null)feedback.text=Instructions;
    }
    public void DropSample(int sample,int bin)
    {
        if(!CanInteract)return;
        if(bin<0){LoadSample(sample);return;}
        if(Level!=3)return;
        selectedBin[sample]=bin;
        RefreshBins();
        if(exactReference!=null)exactReference.ModularClassificationChanged(sample,bin);
        if(feedback!=null)feedback.text="Placed sample "+samples[sample]+
            " in "+(bin==0?"IONIC":bin==1?"MOLECULAR":"METALLIC")+" bin. Press CHECK to submit.";
    }
    private void RefreshBins()
    {
        if(Level!=3)return;
        for(int bin=0;bin<3;bin++)
        {
            var panel=Find(root,"Bin"+bin);
            if(panel==null)continue;
            string type=bin==0?"IONIC COMPOUND":bin==1?"COVALENT MOLECULE":"METALLIC ELEMENT";
            string placed="";
            for(int sample=0;sample<3;sample++)
                if(selectedBin[sample]==bin)placed+=" "+samples[sample];
            var label=Find(panel,"Label")?.GetComponent<TMP_Text>();
            if(label!=null)label.text=type+(placed.Length>0?" |"+placed:"");
        }
    }

    // Exact-reference UI actions route back into the original gameplay.
    // Scoring, retries, energy, BOW and validation remain unchanged.
    public void ReferenceAction(int action)
    {
        if(!CanInteract)return;
        switch(action)
        {
            case 0:ApplyHeat();break;
            case 1:MechanicalTest(false);break;
            case 2:MechanicalTest(true);break;
            case 3:Probe();break;
            case 4:Submit();break;
            case 50:Pause();break;
        }
    }

    public void ReferenceSetHeat(float setting)
    {
        if(!CanInteract||Level!=1||heat==null)return;
        heat.value=Mathf.Clamp(setting,0f,100f);
    }

    public void ReferenceChoosePhase(int state)
    {
        if(CanInteract&&Level==3)SelectState(state);
    }

    public void ReferencePlaceSelectedInBin(int bin)
    {
        if(CanInteract&&Level==3)
        {
            if(selected<0){Info("Choose a sample first, then its classification bin.");return;}
            DropSample(selected,bin);
        }
    }

    private void LoadSample(int index)
    {
        if(!CanInteract)return;
        selected=index;
        if(Level==1 && heat!=null)
        {
            heat.value=0f;
            UpdateHeatReadout(0f);
            if(exactReference!=null)exactReference.ReferenceHeatChanged(0f);
        }
        if(exactReference!=null)exactReference.SampleChanged(index);
        // Show a distinct glowing selection border like the reference UI,
        // while retaining the original draggable sample buttons.
        var sampleBank=Find(root,"SampleBank");
        for(int i=0;i<3;i++)
        {
            var token=Find(sampleBank,"Sample"+i);
            var outline=token?.GetComponent<Outline>();
            if(outline!=null)
            {
                outline.effectColor=i==index?new Color32(255,213,93,255):
                    new Color32(77,196,244,170);
                outline.effectDistance=i==index?new Vector2(3,3):new Vector2(1.4f,1.4f);
            }
        }
        if(selectedLabel!=null)selectedLabel.text="SAMPLE "+samples[index]+" LOADED";
        if(resultLabel!=null)resultLabel.text="Ready for "+(Level==1?"heat test":Level==2?"strike/press test":"probe test");
        SetIndicator(new Color32(70,90,120,255));
        if(visualLab!=null)
        {
            visualLab.SelectSample(index);
            if(Level==1 && heat!=null)visualLab.SetHeat(heat.value);
            if(Level==3)visualLab.SetPhase(stateIndex);
        }
        if(feedback!=null)feedback.text="Sample "+samples[index]+" placed on workbench.";
    }
    private void UpdateHeatReadout(float level)
    {
        if(Level!=1 || root==null)return;
        var label=Find(root,"HeatValueText")?.GetComponent<TMP_Text>();
        if(label!=null)label.text="HEAT: "+Mathf.RoundToInt(level)+"%";
        if(visualLab!=null)visualLab.SetHeat(level);
        if(exactReference!=null)exactReference.ReferenceHeatChanged(level);
    }

    private void ApplyHeat()
    {
        if(!CanInteract||Level!=1)return;
        if(selected<0){Info("Drag a sample onto the heating bench first.");return;}
        float amount=heat==null?0:heat.value;
        if(amount<60){Info("Increase the heat above 60% to complete this comparison.");return;}
        examined[selected]=true;
        if(visualLab!=null)visualLab.HeatTest(amount);
        if(exactReference!=null)exactReference.ThermalResult(selected);
        resultLabel.text=thermal[selected];
        ReactionEffect("THERMAL TEST COMPLETE");
        SetIndicator(selected==0?new Color32(255,177,71,255):new Color32(80,180,239,255));
        Info("Recorded thermal observation for sample "+samples[selected]+
            ". Compare all three; melting behavior alone is not conclusive.");
        UpdateEvidence();
    }
    private readonly bool[,] actions=new bool[3,2];
    private void MechanicalTest(bool press)
    {
        if(!CanInteract||Level!=2)return;
        if(selected<0){Info("Place a sample in the mechanical station first.");return;}
        actions[selected,press?1:0]=true;
        if(visualLab!=null)visualLab.MechanicalTest(press);
        if(exactReference!=null)exactReference.MechanicalResult(selected,press);
        string response=selected==0?(press?"Soft sample compresses":"Surface is soft"):
            selected==1?(press?"Crystal resists deformation":"Brittle sample breaks into pieces"):
            (press?"Metallic sample flattens":"Metal retains cohesion after impact");
        resultLabel.text=response;
        ReactionEffect(press?"PRESS OBSERVATION":"IMPACT OBSERVATION");
        SetIndicator(selected==1?new Color32(240,105,115,255):
            selected==2?new Color32(75,202,165,255):new Color32(255,205,104,255));
        if(actions[selected,0]&&actions[selected,1])examined[selected]=true;
        Info("Observation saved: "+samples[selected]+". Test both STRIKE and PRESS.");
        UpdateEvidence();
    }
    private void SelectState(int s)
    {
        if(!CanInteract||Level!=3)return;
        stateIndex=s;
        stateName=s==0?"SOLID":s==1?"MOLTEN":"AQUEOUS";
        if(visualLab!=null)visualLab.SetPhase(s);
        if(exactReference!=null)exactReference.PhaseChanged(s);
        Info("Selected state: "+stateName+". Place sample and click TEST PROBE.");
    }
    private GameObject classificationPopup;
    private TMP_Text classificationPrompt;
    private readonly Stage4DriftSlot[] classificationSlots = new Stage4DriftSlot[3];

    private bool ConductivityNotebookComplete()
    {
        for(int i=0;i<3;i++)
            if(!probed[i,0] || !probed[i,1] || (i==1 && !probed[i,2]))
                return false;
        return true;
    }

    private void OpenClassificationPopup()
    {
        if(classificationPopup==null)
        {
            var shade=Image(root,"Stage5ClassificationPopup",Vector2.zero,
                new Vector2(1280,720),new Color32(5,13,29,235));
            shade.rectTransform.anchorMin=Vector2.zero;
            shade.rectTransform.anchorMax=Vector2.one;
            shade.rectTransform.offsetMin=shade.rectTransform.offsetMax=Vector2.zero;
            classificationPopup=shade.gameObject;
            var card=Image(shade.transform,"AssignmentCard",Vector2.zero,new Vector2(1130,480),Panel);
            Txt(card.transform,"Heading","CLASSIFY THE SAMPLES",32,new Vector2(0,185),
                new Vector2(1080,45),Gold);
            classificationPrompt=Txt(card.transform,"Prompt","",18,new Vector2(0,131),
                new Vector2(1050,38),Color.white);
            string[] categories={"IONIC COMPOUND","COVALENT MOLECULE","METALLIC ELEMENT"};
            string[] materials={"A · Paraffin wax","B · Sodium chloride","C · Copper"};
            string[] correctSamples={"B","A","C"};
            var tray=new GameObject("ClassificationTray",typeof(RectTransform));
            var trayRect=tray.GetComponent<RectTransform>();
            trayRect.SetParent(card.transform,false);
            for(int i=0;i<3;i++)
            {
                float x=-350+i*350;
                var tile=Image(trayRect,"Sample"+i,new Vector2(x,65),new Vector2(278,54),Teal);
                var sprite=Resources.Load<Sprite>("ChemQuestStage5Modular/Sample"+(char)('A'+i));
                if(sprite!=null)
                {
                    tile.sprite=sprite;
                    tile.color=Color.white;
                    tile.preserveAspect=true;
                }
                else Txt(tile.transform,"Label",materials[i],20,Vector2.zero,new Vector2(270,48),Color.white);
                tile.gameObject.AddComponent<Stage4DriftTile>().Configure(
                    ((char)('A'+i)).ToString(),trayRect,card.transform,root.GetComponent<Canvas>());

                Txt(card.transform,"Category"+i,categories[i],20,new Vector2(x,-7),
                    new Vector2(320,38),Gold);
                var target=Image(card.transform,"CategorySlot"+i,new Vector2(x,-68),
                    new Vector2(310,66),Navy);
                Txt(target.transform,"DropLabel","DROP SAMPLE HERE",16,Vector2.zero,
                    new Vector2(285,45),Cyan);
                classificationSlots[i]=target.gameObject.AddComponent<Stage4DriftSlot>();
                classificationSlots[i].CorrectAnswerId=correctSamples[i];
            }
            Btn(card.transform,"Notebook","VIEW NOTEBOOK",new Vector2(-158,-181),
                new Vector2(275,54),Navy).onClick.AddListener(()=>classificationPopup.SetActive(false));
            Btn(card.transform,"Check","CHECK CLASSIFICATION",new Vector2(158,-181),
                new Vector2(285,54),Teal).onClick.AddListener(CheckClassification);
        }
        classificationPrompt.text="Drag each sample into a category, then check your assignment.";
        classificationPopup.SetActive(true);
        classificationPopup.transform.SetAsLastSibling();
    }

    private void CheckClassification()
    {
        if(!CanInteract || !ConductivityNotebookComplete())return;
        foreach(var slot in classificationSlots)
        {
            if(slot.IsFilled)continue;
            classificationPrompt.text="Assign all three samples before checking.";
            return;
        }
        if(!classificationSlots[0].IsCorrect || !classificationSlots[1].IsCorrect ||
            !classificationSlots[2].IsCorrect)
        {
            classificationPrompt.text="Review your notebook and try a different assignment.";
            WrongAttempt("Use the thermal, mechanical, and conductivity evidence together.");
            if(failed)classificationPopup.SetActive(false);
            return;
        }
        for(int bin=0;bin<3;bin++)
            DropSample(classificationSlots[bin].Occupant.AnswerId[0]-'A',bin);
        classificationPopup.SetActive(false);
        level3BowStep=0;
        ShowLevel3BowQuestion();
    }

    private void Probe()
    {
        if(!CanInteract||Level!=3)return;
        if(selected<0){Info("Place a sample on the conductivity station first.");return;}
        if(selected==2&&stateIndex==2)
        {
            Info("Aqueous metal is not modeled as a dissolved metal sample. Try solid or molten.");
            return;
        }
        bool wasComplete=ConductivityNotebookComplete();
        probed[selected,stateIndex]=true;
        bool conducts=selected==1?stateIndex!=0:selected==2;
        if(visualLab!=null)visualLab.ProbeTest(conducts);
        if(exactReference!=null)exactReference.ProbeResult(selected,conducts);
        if(resultLabel!=null)resultLabel.text="PROBE: "+(conducts?"LAMP ON — CONDUCTS":"LAMP OFF — NO DETECTABLE CONDUCTION");
        SetIndicator(conducts?new Color32(79,231,151,255):new Color32(80,91,119,255));
        ReactionEffect(conducts?"CONDUCTIVITY DETECTED":"NO CONDUCTIVITY");
        Info("Recorded "+stateName+" conductivity for sample "+samples[selected]+".");
        UpdateEvidence();
        if(!wasComplete && ConductivityNotebookComplete())OpenClassificationPopup();
    }
    private void Submit()
    {
        if(!CanInteract)return;
        if(Level<3)
        {
            for(int i=0;i<3;i++)
                if(!examined[i]){WrongAttempt("Not all samples have complete observations.");return;}
            if(Level==1)
            {
                level1BowStep=0;
                ShowLevel1BowQuestion();
            }
            else
            {
                level2BowStep=0;
                ShowLevel2BowQuestion();
            }
            return;
        }
        if(!ConductivityNotebookComplete())
        {
            Info("Test each sample in solid and molten states, plus aqueous solution for the ionic sample.");
            return;
        }
        OpenClassificationPopup();
    }
    // A separate BOW learning check is shown after all three thermal tests.
    // These materials are fictional teaching samples; thermal results alone
    // do not establish a unique ionic/covalent/metallic classification.
    public void EnsureLevel1BowPanel()
    {
        if(Level!=1)return;
        var parent=GameObject.Find("Stage5Level1Canvas")?.transform;
        if(parent==null)return;
        var obj=Find(parent,"Stage5Level1BowCheck");
        if(obj==null)
        {
            var shade=Image(parent,"Stage5Level1BowCheck",Vector2.zero,
                new Vector2(1280,720),new Color32(5,13,29,228));
            shade.raycastTarget=true;
            var sr=shade.rectTransform;
            sr.anchorMin=Vector2.zero;sr.anchorMax=Vector2.one;
            sr.offsetMin=Vector2.zero;sr.offsetMax=Vector2.zero;
            var card=Image(shade.transform,"BowCard",Vector2.zero,
                new Vector2(770,430),Panel);
            card.raycastTarget=true;
            Txt(card.transform,"BowTitle","BOW LEARNING CHECK",31,
                new Vector2(0,149),new Vector2(720,51),Gold);
            Txt(card.transform,"BowDescription",
                "Answer two questions about thermal evidence and material properties.",17,
                new Vector2(0,97),new Vector2(735,44),Color.white);
            Txt(card.transform,"BowQuestion","",21,
                new Vector2(0,16),new Vector2(710,79),Color.white);
            Txt(card.transform,"BowHint","",15,
                new Vector2(0,-70),new Vector2(712,33),Gold);
            Btn(card.transform,"BowAnswerA","CHOICE A",
                new Vector2(-175,-143),new Vector2(335,58),Teal);
            Btn(card.transform,"BowAnswerB","CHOICE B",
                new Vector2(175,-143),new Vector2(335,58),new Color32(63,91,132,255));
            obj=shade.transform;
        }
        level1BowPanel=obj.gameObject;
        level1BowQuestion=Find(obj,"BowQuestion")?.GetComponent<TMP_Text>();
        level1BowHint=Find(obj,"BowHint")?.GetComponent<TMP_Text>();
        if(Application.isPlaying)
        {
            Wire("BowAnswerA",()=>AnswerLevel1Bow(0));
            Wire("BowAnswerB",()=>AnswerLevel1Bow(1));
        }
        level1BowPanel.SetActive(false);
    }
    private void SetBowAnswer(string name,string value)
    {
        if(level1BowPanel==null)return;
        var obj=Find(level1BowPanel.transform,name);
        var caption=obj==null?null:obj.GetComponentInChildren<TMP_Text>(true);
        if(caption!=null)caption.text=value;
    }
    private void ShowLevel1BowQuestion()
    {
        if(Level!=1)return;
        if(level1BowStep==0)approvedBow=ChemQuestBowData.Load(5,1);
        if(level1BowPanel==null)EnsureLevel1BowPanel();
        if(level1BowPanel==null)return;
        SetLevel1BackgroundFeedbackVisible(false);
        if(level1BowQuestion!=null)level1BowQuestion.text=level1BowStep==0?
            "Which conclusion is supported by comparing the heating tests?":
            "What should a scientist do before identifying a material's bonding type?";
        SetBowAnswer("BowAnswerA",level1BowStep==0?
            "The samples respond differently to heating":
            "Combine thermal evidence with other property tests");
        SetBowAnswer("BowAnswerB",level1BowStep==0?
            "All three samples must have the same bonding type":
            "Identify its bond type using only the heating result");
        var synced=approvedBow?.At(level1BowStep);
        if(synced!=null)
        {
            if(level1BowQuestion!=null)level1BowQuestion.text=synced.prompt;
            SetBowAnswer("BowAnswerA",synced.a);
            SetBowAnswer("BowAnswerB",synced.b);
        }
        if(level1BowHint!=null)level1BowHint.text="";
        level1BowPanel.SetActive(true);
        level1BowPanel.transform.SetAsLastSibling();
    }
    private void AnswerLevel1Bow(int choice)
    {
        if(Level!=1 || !CanInteract || level1BowPanel==null ||
            !level1BowPanel.activeSelf || level1BowStep<0 || level1BowStep>=2)return;
        if (EnergyManager.Instance != null && !EnergyManager.Instance.HasEnergy) return;
        bool wrongAnswer = choice!=(approvedBow?.At(level1BowStep)?.correct ?? 0);
        using var recordedAnswer = ChemQuestQuizRecord.RecordAnswer(5, 1, level1BowStep, !wrongAnswer);
        if (wrongAnswer)
        {
            ChemQuestSoundtrack.Wrong();
            WrongAttempt("Heating alone cannot conclusively identify bonding type.");
            if(failed)
            {
                level1BowPanel.SetActive(false);
                if(failPanel!=null)failPanel.transform.SetAsLastSibling();
            }
            else if(level1BowHint!=null)
                ChemQuestHintPopup.Show(approvedBow?.At(level1BowStep)?.hint ?? (level1BowStep==0?
                    "HINT: Compare what happened to samples A, B, and C.":
                    "HINT: Use conductivity and mechanical properties too."));
            return;
        }
        ChemQuestSoundtrack.Correct();
        level1BowStep++;
        if(level1BowStep<2)ShowLevel1BowQuestion();
        else
        {
            level1BowPanel.SetActive(false);
            CompleteLevel();
        }
    }
    private void SetLevel1BackgroundFeedbackVisible(bool value)
    {
        if(Level!=1 || root==null)return;
        foreach(var name in new[]{"Feedback","Progress"})
        {
            var obj=Find(root,name);
            if(obj!=null)obj.gameObject.SetActive(value);
        }
    }

    // Grade 9 BOW check: interpret mechanical observations after all
    // three unknown samples have been tested by STRIKE and PRESS.
    // Save this UI in the scene with the Stage 5 editor menu command.
    public void EnsureLevel2BowPanel()
    {
        if(Level!=2)return;
        var parent=GameObject.Find("Stage5Level2Canvas")?.transform;
        if(parent==null)return;
        var obj=Find(parent,"Stage5Level2BowCheck");
        if(obj==null)
        {
            var shade=Image(parent,"Stage5Level2BowCheck",Vector2.zero,
                new Vector2(1280,720),new Color32(5,13,29,228));
            shade.raycastTarget=true;
            var sr=shade.rectTransform;
            sr.anchorMin=Vector2.zero;sr.anchorMax=Vector2.one;
            sr.offsetMin=Vector2.zero;sr.offsetMax=Vector2.zero;
            var card=Image(shade.transform,"BowCard",Vector2.zero,
                new Vector2(770,430),Panel);
            card.raycastTarget=true;
            Txt(card.transform,"BowTitle","BOW LEARNING CHECK",31,
                new Vector2(0,149),new Vector2(720,51),Gold);
            Txt(card.transform,"BowDescription",
                "Answer two questions about mechanical properties and metallic bonding.",17,
                new Vector2(0,97),new Vector2(735,44),Color.white);
            Txt(card.transform,"BowQuestion","",21,
                new Vector2(0,16),new Vector2(710,79),Color.white);
            Txt(card.transform,"BowHint","",15,
                new Vector2(0,-70),new Vector2(712,33),Gold);
            Btn(card.transform,"BowAnswerA","CHOICE A",
                new Vector2(-175,-143),new Vector2(335,58),Teal);
            Btn(card.transform,"BowAnswerB","CHOICE B",
                new Vector2(175,-143),new Vector2(335,58),
                new Color32(63,91,132,255));
            obj=shade.transform;
        }
        level2BowPanel=obj.gameObject;
        level2BowQuestion=Find(obj,"BowQuestion")?.GetComponent<TMP_Text>();
        level2BowHint=Find(obj,"BowHint")?.GetComponent<TMP_Text>();
        if(Application.isPlaying)
        {
            Wire("BowAnswerA",()=>AnswerLevel2Bow(0));
            Wire("BowAnswerB",()=>AnswerLevel2Bow(1));
        }
        level2BowPanel.SetActive(false);
    }
    private void SetLevel2BowAnswer(string name,string value)
    {
        if(level2BowPanel==null)return;
        var obj=Find(level2BowPanel.transform,name);
        var caption=obj==null?null:obj.GetComponentInChildren<TMP_Text>(true);
        if(caption!=null)caption.text=value;
    }
    private void ShowLevel2BowQuestion()
    {
        if(Level!=2)return;
        if(level2BowStep==0)approvedBow=ChemQuestBowData.Load(5,2);
        if(level2BowPanel==null)EnsureLevel2BowPanel();
        if(level2BowPanel==null)return;
        SetLevel2BackgroundFeedbackVisible(false);
        if(level2BowQuestion!=null)level2BowQuestion.text=level2BowStep==0?
            "Which observation is evidence that a sample is malleable?":
            "Why can metallic substances change shape without shattering?";
        SetLevel2BowAnswer("BowAnswerA",level2BowStep==0?
            "It bends or flattens when pressed":
            "Delocalized electrons maintain bonding as layers slide");
        SetLevel2BowAnswer("BowAnswerB",level2BowStep==0?
            "It breaks into fragments when struck":
            "All metallic bonds disappear when layers move");
        var synced=approvedBow?.At(level2BowStep);
        if(synced!=null)
        {
            if(level2BowQuestion!=null)level2BowQuestion.text=synced.prompt;
            SetLevel2BowAnswer("BowAnswerA",synced.a);
            SetLevel2BowAnswer("BowAnswerB",synced.b);
        }
        if(level2BowHint!=null)level2BowHint.text="";
        level2BowPanel.SetActive(true);
        level2BowPanel.transform.SetAsLastSibling();
    }
    private void AnswerLevel2Bow(int choice)
    {
        if(Level!=2 || !CanInteract || level2BowPanel==null ||
            !level2BowPanel.activeSelf || level2BowStep<0 || level2BowStep>=2)return;
        if (EnergyManager.Instance != null && !EnergyManager.Instance.HasEnergy) return;
        bool wrongAnswer = choice!=(approvedBow?.At(level2BowStep)?.correct ?? 0);
        using var recordedAnswer = ChemQuestQuizRecord.RecordAnswer(5, 2, level2BowStep, !wrongAnswer);
        if (wrongAnswer)
        {
            ChemQuestSoundtrack.Wrong();
            WrongAttempt("Compare deformation and brittle fracture, then consider the mobile electrons.");
            if(failed)
            {
                level2BowPanel.SetActive(false);
                if(failPanel!=null)failPanel.transform.SetAsLastSibling();
            }
            else if(level2BowHint!=null)
                ChemQuestHintPopup.Show(approvedBow?.At(level2BowStep)?.hint ?? (level2BowStep==0?
                    "HINT: Malleable materials deform instead of shattering.":
                    "HINT: Mobile electrons hold the positive metal ions together."));
            return;
        }
        ChemQuestSoundtrack.Correct();
        level2BowStep++;
        if(level2BowStep<2)ShowLevel2BowQuestion();
        else
        {
            level2BowPanel.SetActive(false);
            CompleteLevel();
        }
    }
    private void SetLevel2BackgroundFeedbackVisible(bool value)
    {
        if(Level!=2 || root==null)return;
        foreach(var name in new[]{"Feedback","Progress"})
        {
            var obj=Find(root,name);
            if(obj!=null)obj.gameObject.SetActive(value);
        }
    }

    // Final Stage 5 BOW: check reasoning about phase-dependent conductivity
    // before awarding Stage 5 completion/certificate eligibility.
    public void EnsureLevel3BowPanel()
    {
        if(Level!=3)return;
        var parent=GameObject.Find("Stage5Level3Canvas")?.transform;
        if(parent==null)return;
        var obj=Find(parent,"Stage5Level3BowCheck");
        if(obj==null)
        {
            var shade=Image(parent,"Stage5Level3BowCheck",Vector2.zero,
                new Vector2(1280,720),new Color32(5,13,29,228));
            shade.raycastTarget=true;
            var sr=shade.rectTransform;
            sr.anchorMin=Vector2.zero;sr.anchorMax=Vector2.one;
            sr.offsetMin=Vector2.zero;sr.offsetMax=Vector2.zero;
            var card=Image(shade.transform,"BowCard",Vector2.zero,
                new Vector2(790,435),Panel);
            card.raycastTarget=true;
            Txt(card.transform,"BowTitle","BOW LEARNING CHECK",31,
                new Vector2(0,150),new Vector2(740,54),Gold);
            Txt(card.transform,"BowDescription",
                "Answer two questions about the conductivity of bonding types.",17,
                new Vector2(0,98),new Vector2(755,42),Color.white);
            Txt(card.transform,"BowQuestion","",21,
                new Vector2(0,14),new Vector2(728,87),Color.white);
            Txt(card.transform,"BowHint","",15,
                new Vector2(0,-71),new Vector2(736,32),Gold);
            Btn(card.transform,"BowAnswerA","CHOICE A",
                new Vector2(-180,-145),new Vector2(343,62),Teal);
            Btn(card.transform,"BowAnswerB","CHOICE B",
                new Vector2(180,-145),new Vector2(343,62),
                new Color32(63,91,132,255));
            obj=shade.transform;
        }
        level3BowPanel=obj.gameObject;
        level3BowQuestion=Find(obj,"BowQuestion")?.GetComponent<TMP_Text>();
        level3BowHint=Find(obj,"BowHint")?.GetComponent<TMP_Text>();
        if(Application.isPlaying)
        {
            Wire("BowAnswerA",()=>AnswerLevel3Bow(0));
            Wire("BowAnswerB",()=>AnswerLevel3Bow(1));
        }
        level3BowPanel.SetActive(false);
    }
    private void SetLevel3BowAnswer(string name,string value)
    {
        if(level3BowPanel==null)return;
        var obj=Find(level3BowPanel.transform,name);
        var caption=obj==null?null:obj.GetComponentInChildren<TMP_Text>(true);
        if(caption!=null)caption.text=value;
    }
    private void ShowLevel3BowQuestion()
    {
        if(Level!=3)return;
        if(level3BowStep==0)approvedBow=ChemQuestBowData.Load(5,3);
        if(level3BowPanel==null)EnsureLevel3BowPanel();
        if(level3BowPanel==null)return;
        SetLevel3BackgroundFeedbackVisible(false);
        if(level3BowQuestion!=null)level3BowQuestion.text=level3BowStep==0?
            "Why does an ionic compound usually conduct when molten, but not when solid?":
            "Why do metallic solids conduct electricity?";
        SetLevel3BowAnswer("BowAnswerA",level3BowStep==0?
            "Ions can move when molten, but are fixed in a solid":
            "Delocalized electrons move through the metal");
        SetLevel3BowAnswer("BowAnswerB",level3BowStep==0?
            "Its electrons disappear when the compound melts":
            "Metal cations move freely through the solid lattice");
        var synced=approvedBow?.At(level3BowStep);
        if(synced!=null)
        {
            if(level3BowQuestion!=null)level3BowQuestion.text=synced.prompt;
            SetLevel3BowAnswer("BowAnswerA",synced.a);
            SetLevel3BowAnswer("BowAnswerB",synced.b);
        }
        if(level3BowHint!=null)level3BowHint.text="";
        level3BowPanel.SetActive(true);
        level3BowPanel.transform.SetAsLastSibling();
    }
    private void AnswerLevel3Bow(int choice)
    {
        if(Level!=3 || !CanInteract || level3BowPanel==null ||
            !level3BowPanel.activeSelf || level3BowStep<0 || level3BowStep>=2)return;
        if (EnergyManager.Instance != null && !EnergyManager.Instance.HasEnergy) return;
        bool wrongAnswer = choice!=(approvedBow?.At(level3BowStep)?.correct ?? 0);
        using var recordedAnswer = ChemQuestQuizRecord.RecordAnswer(5, 3, level3BowStep, !wrongAnswer);
        if (wrongAnswer)
        {
            ChemQuestSoundtrack.Wrong();
            WrongAttempt("Think about mobile charged particles in ionic and metallic materials.");
            if(failed)
            {
                level3BowPanel.SetActive(false);
                if(failPanel!=null)failPanel.transform.SetAsLastSibling();
            }
            else if(level3BowHint!=null)
                ChemQuestHintPopup.Show(approvedBow?.At(level3BowStep)?.hint ?? (level3BowStep==0?
                    "HINT: In molten ionic compounds, ions are mobile.":
                    "HINT: Metals contain mobile delocalized electrons."));
            return;
        }
        ChemQuestSoundtrack.Correct();
        level3BowStep++;
        if(level3BowStep<2)ShowLevel3BowQuestion();
        else
        {
            level3BowPanel.SetActive(false);
            CompleteLevel();
        }
    }
    private void SetLevel3BackgroundFeedbackVisible(bool value)
    {
        if(Level!=3 || root==null)return;
        foreach(var name in new[]{"Feedback","Progress"})
        {
            var obj=Find(root,name);
            if(obj!=null)obj.gameObject.SetActive(value);
        }
    }

    private void WrongAttempt(string message)
    {
        wrong = ChemQuestQuizRecord.RegisterLevelMistake();
        if(wrong==1)
        {
            int currentBowStep=Level==1?level1BowStep:Level==2?level2BowStep:level3BowStep;
            ChemQuestHintPopup.Show(currentBowStep>=0
                ? (approvedBow?.At(currentBowStep)?.hint ?? message)
                : message);
            return;
        }
        failed=true;
        EnergyManager.Instance.LoseEnergy();
        if(failPanel!=null){failPanel.SetActive(true);failPanel.transform.SetAsLastSibling();}
        var retry=Find(root,"RetryButton")?.GetComponent<Button>();
        if(retry!=null)retry.interactable=EnergyManager.Instance.HasEnergy;
        RefreshEnergy();
    }
    private void CompleteLevel()
    {
        completed=true;
        int points=wrong==0?100:75;
        points = ChemQuestStudentProgress.SaveFirstLevelScore("Stage5Level"+Level, points);
        if(Level<3)PlayerPrefs.SetInt("Stage5Level"+(Level+1)+"Unlocked",1);
        else PlayerPrefs.SetInt("Stage5Completed",1);
        PlayerPrefs.Save();
        if(Level==3)
        {
            ChemQuestCertificate.RecordIfEligible();
            var certificateButton=completePanel==null?null:
                Find(completePanel.transform,"CertificateButton")?.gameObject;
            if(certificateButton!=null)
                certificateButton.SetActive(ChemQuestCertificate.AllLevelsComplete());
        }
        if(Level==1)SetLevel1BackgroundFeedbackVisible(false);
        if(Level==2)SetLevel2BackgroundFeedbackVisible(false);
        if(Level==3)SetLevel3BackgroundFeedbackVisible(false);
        if(scoreText!=null)scoreText.text="SCORE\n"+points.ToString("D6");
        if(finalScore!=null)finalScore.text="FINAL SCORE "+points.ToString("D6");
        if(Level==3)PolishLevel3CompletionPanel();
        if(completePanel!=null){completePanel.SetActive(true);completePanel.transform.SetAsLastSibling();}
        if(Level==3 && ChemQuestCertificate.AllLevelsComplete() &&
           !ChemQuestAssessmentGate.PostCompleted)
        {
            // Immediately after the final chemistry puzzle + BOW, conduct the
            // post-test. It then opens the newly earned certificate.
            var assessment=GetComponent<ChemQuestAssessmentGate>();
            if(assessment==null)assessment=gameObject.AddComponent<ChemQuestAssessmentGate>();
            assessment.OpenPostIfEligible();
        }
    }
    private void PolishLevel3CompletionPanel()
    {
        if(completePanel==null)return;
        var description=Find(completePanel.transform,"Description")?.GetComponent<TMP_Text>();
        if(description==null)return;
        description.text="Classification and learning check complete.";
        var rt=description.rectTransform;
        rt.anchorMin=rt.anchorMax=new Vector2(.5f,.5f);
        rt.pivot=new Vector2(.5f,.5f);
        rt.anchoredPosition=new Vector2(0,51);
        rt.sizeDelta=new Vector2(662,54);
        description.fontSize=20;
        description.lineSpacing=0;
        description.alignment=TextAlignmentOptions.Center;
        description.textWrappingMode=TextWrappingModes.Normal;
        description.overflowMode=TextOverflowModes.Ellipsis;
        description.raycastTarget=false;

        var header=Find(completePanel.transform,"Title")?.GetComponent<TMP_Text>();
        if(header!=null)
        {
            var titleRect=header.rectTransform;
            titleRect.anchorMin=titleRect.anchorMax=new Vector2(.5f,.5f);
            titleRect.anchoredPosition=new Vector2(0,158);
            titleRect.sizeDelta=new Vector2(680,46);
            header.fontSize=30;
            header.textWrappingMode=TextWrappingModes.NoWrap;
        }
        if(finalScore!=null)
        {
            var scoreRect=finalScore.rectTransform;
            scoreRect.anchorMin=scoreRect.anchorMax=new Vector2(.5f,.5f);
            scoreRect.anchoredPosition=new Vector2(0,-48);
            scoreRect.sizeDelta=new Vector2(640,36);
            finalScore.fontSize=22;
        }
        // Move the certificate underneath the score, and keep both
        // navigation buttons on their own bottom row.
        var cert=Find(completePanel.transform,"CertificateButton") as RectTransform;
        if(cert!=null)
        {
            cert.anchorMin=cert.anchorMax=new Vector2(.5f,.5f);
            cert.anchoredPosition=new Vector2(0,-104);
            cert.sizeDelta=new Vector2(278,44);
        }
        foreach(var name in new[]{"NextButton","CompleteLevelButton"})
        {
            var button=Find(completePanel.transform,name) as RectTransform;
            if(button==null)continue;
            button.anchorMin=button.anchorMax=new Vector2(.5f,.5f);
            button.anchoredPosition=new Vector2(
                name=="NextButton"?159:-159,-165);
            button.sizeDelta=new Vector2(278,52);
        }
    }

    private void UpdateEvidence()
    {
        if(evidenceText==null)return;
        string text="";
        for(int i=0;i<3;i++)
        {
            if(Level==3)
            {
                // Three concise evidence cards fit in the static notebook;
                // S/M/Aq mean solid, molten and aqueous respectively.
                string thermalNote=i==0?"Softens at low heat":"Solid in heat trial";
                string mechanicalNote=i==0?"Soft; low shape retention":
                    i==1?"Brittle on impact":"Malleable under pressure";
                string solid=probed[i,0]?(i==2?"ON":"OFF"):"?";
                string molten=probed[i,1]?(i==0?"OFF":"ON"):"?";
                string aqueous=i==1?(probed[i,2]?" | Aq: ON":" | Aq: ?"):"";
                text+=samples[i]+": "+thermalNote+"\n"+
                    mechanicalNote+"\n"+
                    "Probe S: "+solid+"  M: "+molten+aqueous+"\n\n";
            }
            else
            {
                string value=Level==1?(examined[i]?thermal[i]:"NOT TESTED"):
                    (examined[i]?mechanical[i]:"NEEDS STRIKE + PRESS");
                text+=samples[i]+": "+value+"\n\n";
            }
        }
        evidenceText.text=text;
        if(exactReference!=null)
        {
            var rows=new string[3];
            for(int i=0;i<3;i++)
            {
                if(Level==1)
                    rows[i]=examined[i]?
                        (i==0?"MELTED / LOW HEAT":"REMAINED SOLID"):"NOT TESTED";
                else if(Level==2)
                {
                    bool strike=actions[i,0],press=actions[i,1];
                    if(strike&&press)
                        rows[i]=i==0?"SOFT / DEFORMS":
                            i==1?"BRITTLE / SHATTERS":"MALLEABLE / FLATTENS";
                    else if(strike||press)
                        rows[i]=strike?"STRIKE DONE, PRESS NEXT":"PRESS DONE, STRIKE NEXT";
                    else rows[i]="NOT TESTED";
                }
                else
                {
                    string solid=probed[i,0]?(i==2?"ON":"OFF"):"--";
                    string molten=probed[i,1]?(i==0?"OFF":"ON"):"--";
                    string aq=i==1?(probed[i,2]?"ON":"--"):"N/A";
                    rows[i]="SOLID "+solid+"  MOLTEN "+molten+"\n     AQ "+aq;
                }
            }
            exactReference.SyncCompactNotebook(rows[0],rows[1],rows[2]);
        }
        int count=0;
        for(int i=0;i<3;i++)if(examined[i])count++;
        if(progress!=null)
        {
            if(Level==3)
            {
                int ready=0;
                for(int i=0;i<3;i++)
                    if(probed[i,0]&&probed[i,1]&&(i!=1||probed[i,2]))ready++;
                progress.text="CONDUCTIVITY TESTED  "+ready+" / 3";
            }
            else progress.text="SAMPLES TESTED  "+count+" / 3";
            if(exactReference!=null)exactReference.ReferenceSetProgress(progress.text);
        }
    }
    private void SetIndicator(Color color)
    {
        var indicator=Find(root,"TestIndicator")?.GetComponent<Image>();
        if(indicator!=null)indicator.color=color;
    }
    private void ReactionEffect(string message)
    {
        var effect=FindFirstObjectByType<ChemQuestReactionEffects>();
        if(effect!=null)effect.ExperimentFeedback(message);
    }
    private void Info(string text){if(feedback!=null)feedback.text=text;}
    private void Pause()
    {
        if(!CanInteract)return;paused=true;Time.timeScale=0;
        if(pausePanel!=null){pausePanel.SetActive(true);pausePanel.transform.SetAsLastSibling();}
    }
    private void Resume()
    {
        paused=false;Time.timeScale=1;
        if(pausePanel!=null)pausePanel.SetActive(false);
    }
    private void Go(string name)
    {
        Time.timeScale=1;
        if(!Application.CanStreamedLevelBeLoaded(name))
        {Debug.LogError("Stage 5 missing scene in Build Settings: "+name);return;}
        SceneManager.LoadScene(name);
    }
    private void Update()
    {
        if(Time.unscaledTime<nextEnergyUpdate)return;
        nextEnergyUpdate=Time.unscaledTime+.4f;
        RefreshEnergy();
    }
    private void RefreshEnergy()
    {
        var manager=EnergyManager.Instance;if(manager==null)return;
        manager.RefreshEnergy();
        for(int i=0;i<5;i++)
        {
            var icon=Find(root,"Energy"+(i+1))?.GetComponent<Image>();
            if(icon!=null)icon.enabled=i<manager.CurrentEnergy;
        }
        if(energyText!=null)energyText.text=manager.CurrentEnergy+" / 5";
        if(exactReference!=null)exactReference.ReferenceSetIndicators(
            completed?(wrong==0?100:75):0,manager.CurrentEnergy);
        if(emptyPanel!=null)
        {
            if(!manager.HasEnergy)
            {
                emptyPanel.SetActive(true);emptyPanel.transform.SetAsLastSibling();
                int seconds=manager.SecondsUntilNextEnergy();
                if(timer!=null)timer.text="NEXT ENERGY "+(seconds/60).ToString("00")+":"+
                    (seconds%60).ToString("00");
            }
            else if(emptyPanel.activeSelf)emptyPanel.SetActive(false);
        }
    }
    private void OnDestroy(){Time.timeScale=1;}
}
