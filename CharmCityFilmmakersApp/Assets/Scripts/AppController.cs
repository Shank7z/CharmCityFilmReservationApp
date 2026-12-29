using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public enum Screens
{
    Splash,
    Login,
    Calendar
}

public class AppController : MonoBehaviour
{
    public static AppController Instance { get; private set; }

    public Transform splashScreen;
    public Transform loginScreen;
    public Transform loadingScreen;
    public Transform calendarScreen;
    public Transform currentScreen;

    private Transform pendingScreen;
    private Coroutine transition;
    private bool initializationStarted;
    private NavBar navigation;

    private void Awake()
    {
        navigation = FindFirstObjectByType<NavBar>(FindObjectsInactive.Include);
        SetNavigationVisible(false);
    }

    private void SetNavigationVisible(bool visible)
    {
        if (navigation != null && navigation.gameObject.activeSelf != visible)
            navigation.gameObject.SetActive(visible);
    }

    private void OnEnable()
    {
        SupabaseFunctionality.OnSupabaseConnected += LoadApp;
    }

    private void OnDisable()
    {
        SupabaseFunctionality.OnSupabaseConnected -= LoadApp;
    }

    private void Start()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        currentScreen = loginScreen;
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    public void LoadApp()
    {
        if (initializationStarted) return;
        initializationStarted = true;
        StartCoroutine(Initialize());
    }

    private IEnumerator Initialize()
    {
        yield return new WaitForSeconds(2);
        if (currentScreen != loginScreen)
        {
            yield return new WaitForSeconds(1);
            ChangeScreen(Screens.Login);
            while (transition != null) yield return null;
        }

        if (currentScreen == loginScreen)
            loginScreen.GetComponent<LoginHandler>().Load();
    }

    public void ChangeScreen(Screens screen)
    {
        Transform target = ResolveScreen(screen);
        if (target == null)
        {
            Debug.LogError($"Screen {screen} is not assigned.", this);
            return;
        }

        if (transition == null && target == currentScreen) return;
        pendingScreen = target;
        if (transition == null)
            transition = StartCoroutine(ProcessTransitions());
    }

    private Transform ResolveScreen(Screens screen)
    {
        switch (screen)
        {
            case Screens.Splash: return splashScreen;
            case Screens.Calendar: return calendarScreen;
            default: return loginScreen;
        }
    }

    private IEnumerator ProcessTransitions()
    {
        while (pendingScreen != null)
        {
            yield return FadeLoadingScreen(true);

            // Use the latest requested destination while the loading overlay fades in.
            Transform target = pendingScreen;
            pendingScreen = null;
            if (target != null && target != currentScreen)
            {
                target.gameObject.SetActive(true);
                if (currentScreen != null) currentScreen.gameObject.SetActive(false);
                currentScreen = target;
            }

            yield return new WaitForSeconds(1);
            yield return FadeLoadingScreen(false);
            if (pendingScreen == currentScreen) pendingScreen = null;
        }

        transition = null;
    }

    private IEnumerator FadeLoadingScreen(bool show)
    {
        if (show)
        {
            SetNavigationVisible(false);
            loadingScreen.gameObject.SetActive(true);
        }
        CanvasGroup group = loadingScreen.GetComponent<CanvasGroup>();
        float target = show ? 1f : 0f;
        while (group.alpha != target)
        {
            group.alpha = Mathf.MoveTowards(group.alpha, target, 4f * Time.unscaledDeltaTime);
            yield return null;
        }

        if (!show)
        {
            loadingScreen.gameObject.SetActive(false);
            SetNavigationVisible(currentScreen == calendarScreen);
        }
    }
}
