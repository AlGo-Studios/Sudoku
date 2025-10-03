using UnityEngine;
using UnityEngine.UI;

public class HowToPlayController : MonoBehaviour
{
    [Header("Bridge")]
    [SerializeField] private MainMenuManager main;

    [Header("Pages")]
    [SerializeField] private GameObject landingPagePanel;
    [SerializeField] private GameObject[] instructivePages;
    [SerializeField] private GameObject[] techniquesPages;

    [Header("Landing Buttons")]
    [SerializeField] private Button instructiveButton;
    [SerializeField] private Button techniquesButton;
    [SerializeField] private Button landingPlayButton;
    [SerializeField] private Button landingBackButton;

    [Header("Techniques Last Page")]
    [SerializeField] private Button techniquesLastPlayButton;

    [Header("Back Buttons (All pages)")]
    [SerializeField] private Button[] backToMenuButtons;

    private GameObject[] allLocalPanels;
    private bool wired;

    private void OnEnable()
    {
        BuildLocalArray();
        ShowOnlyLocal(landingPagePanel);
        WireOnce();
    }

    private void BuildLocalArray()
    {
        int len = 1 + (instructivePages?.Length ?? 0) + (techniquesPages?.Length ?? 0);
        allLocalPanels = new GameObject[len];
        int i = 0;
        allLocalPanels[i++] = landingPagePanel;
        if (instructivePages != null) foreach (var p in instructivePages) allLocalPanels[i++] = p;
        if (techniquesPages != null) foreach (var p in techniquesPages) allLocalPanels[i++] = p;
    }

    private void WireOnce()
    {
        if (wired) return;

        if (instructiveButton) instructiveButton.onClick.AddListener(() => OpenInstructive(0));
        if (techniquesButton) techniquesButton.onClick.AddListener(() => OpenTechniques(0));
        if (landingPlayButton) landingPlayButton.onClick.AddListener(Play);
        if (landingBackButton) landingBackButton.onClick.AddListener(BackToMenu);
        if (techniquesLastPlayButton) techniquesLastPlayButton.onClick.AddListener(Play);

        if (backToMenuButtons != null)
            foreach (var b in backToMenuButtons)
                if (b) b.onClick.AddListener(BackToMenu);

        wired = true;
    }

    private void ShowOnlyLocal(GameObject target)
    {
        if (allLocalPanels == null) return;
        foreach (var p in allLocalPanels)
        {
            if (!p) continue;
            p.SetActive(p == target);
        }
    }

    public void OpenInstructive(int index)
    {
        if (instructivePages == null || index < 0 || index >= instructivePages.Length)
        {
            ShowOnlyLocal(landingPagePanel); return;
        }
        ShowOnlyLocal(instructivePages[index]);
    }

    public void NextInstructive(int currentIndex)
    {
        int next = currentIndex + 1;
        if (instructivePages != null && next < instructivePages.Length)
        {
            ShowOnlyLocal(instructivePages[next]);
        }
        else
        {
            // Instructive04 -> Techniques01
            OpenTechniques(0);
        }
    }

    public void OpenTechniques(int index)
    {
        if (techniquesPages == null || index < 0 || index >= techniquesPages.Length)
        {
            ShowOnlyLocal(landingPagePanel); return;
        }
        ShowOnlyLocal(techniquesPages[index]);
    }

    public void NextTechniques(int currentIndex)
    {
        int next = currentIndex + 1;
        if (techniquesPages != null && next < techniquesPages.Length)
        {
            ShowOnlyLocal(techniquesPages[next]);
        }
        else
        {
            // Son sayfada Next çağrılırsa Play davranışı çalışsın (opsiyonel)
            Play();
        }
    }

    public void SkipToMenu() => BackToMenu();

    // Play (Techniques04 içindeki Play)
    public void Play() => BackToMenu();

    // Back (landing veya sayfalardaki geri)
    public void BackToMenu()
    {
        if (main) main.BacktoMenu();
    }
}
