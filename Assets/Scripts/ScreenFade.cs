using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class ScreenFade : MonoBehaviour
{
    public static ScreenFade instance;
    public Image fadeImage;
    public float blackoutTime = 0.5f;
    public float blackDelay = 0.15f;
    public float revealTime = 1.2f;

    Coroutine revealRoutine;
    bool dying;

    void Awake()
    {
        instance = this;
        fadeImage.raycastTarget = false;
        SetAlpha(1f);
    }

    void Start()
    {
        revealRoutine = StartCoroutine(Reveal());
    }

    public void Hit()
    {
        if (dying) return;
        dying = true;
        StopCoroutine(revealRoutine);
        StartCoroutine(BlackoutAndReset());
    }

    IEnumerator Reveal()
    {
        yield return Fade(1f, 0f, revealTime);
    }

    IEnumerator BlackoutAndReset()
    {
        yield return Fade(fadeImage.color.a, 1f, blackoutTime);
        yield return new WaitForSecondsRealtime(blackDelay);
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    IEnumerator Fade(float from, float to, float duration)
    {
        duration = Mathf.Max(duration, 0.01f);
        float time = 0f;
        while (time < duration)
        {
            time += Time.unscaledDeltaTime;
            SetAlpha(Mathf.Lerp(from, to, Mathf.Clamp01(time / duration)));
            yield return null;
        }
        SetAlpha(to);
    }

    void SetAlpha(float alpha)
    {
        Color color = fadeImage.color;
        color.a = alpha;
        fadeImage.color = color;
    }
}
