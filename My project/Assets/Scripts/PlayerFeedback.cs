using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class PlayerFeedback : MonoBehaviour
{
    public static PlayerFeedback Instance { get; private set; }

    [Header("Camera Shake")]
    public float shakeDuration = 0.22f;
    public float shakeMagnitude = 0.18f;

    [Header("Screen Flash")]
    public float flashDuration = 0.2f;
    public Color flashColor = new Color(1f, 0.15f, 0.1f, 0.4f);

    private Image flashImage;
    private Coroutine shakeCoroutine;
    private Coroutine flashCoroutine;
    private Canvas uiCanvas;

    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
            return;
        }

        uiCanvas = Object.FindAnyObjectByType<Canvas>();
        SetupFlashOverlay();
    }

    public void TriggerHitFeedback()
    {
        TriggerShake();
        TriggerFlash();
    }

    public void ShowCoinPopup(Vector3 worldPos, int amount)
    {
        StartCoroutine(AnimatePopup(worldPos + Vector3.up * 0.8f, "+" + amount));
    }

    void TriggerShake()
    {
        if (Camera.main == null) return;
        if (shakeCoroutine != null) StopCoroutine(shakeCoroutine);
        shakeCoroutine = StartCoroutine(ShakeRoutine());
    }

    void TriggerFlash()
    {
        if (flashImage == null) return;
        if (flashCoroutine != null) StopCoroutine(flashCoroutine);
        flashCoroutine = StartCoroutine(FlashRoutine());
    }

    IEnumerator ShakeRoutine()
    {
        Transform camTransform = Camera.main.transform;
        float elapsed = 0f;

        while (elapsed < shakeDuration)
        {
            float strength = (1f - (elapsed / shakeDuration)) * shakeMagnitude;
            camTransform.position += Random.insideUnitSphere * strength;
            elapsed += Time.unscaledDeltaTime;
            yield return null;
        }
    }

    IEnumerator FlashRoutine()
    {
        flashImage.gameObject.SetActive(true);
        float elapsed = 0f;

        while (elapsed < flashDuration)
        {
            float alpha = Mathf.Lerp(flashColor.a, 0f, elapsed / flashDuration);
            flashImage.color = new Color(flashColor.r, flashColor.g, flashColor.b, alpha);
            elapsed += Time.unscaledDeltaTime;
            yield return null;
        }

        flashImage.color = new Color(flashColor.r, flashColor.g, flashColor.b, 0f);
        flashImage.gameObject.SetActive(false);
    }

    IEnumerator AnimatePopup(Vector3 startPos, string text)
    {
        GameObject popupObj = new GameObject("CoinPopup");
        popupObj.transform.position = startPos;

        TextMeshPro tmp = popupObj.AddComponent<TextMeshPro>();
        tmp.text = text;
        tmp.fontSize = 6f;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = new Color(1f, 0.9f, 0.2f, 1f);
        tmp.fontStyle = FontStyles.Bold;

        float duration = 0.65f;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            float t = elapsed / duration;
            popupObj.transform.position = startPos + Vector3.up * (t * 1.4f);
            if (Camera.main != null)
            {
                popupObj.transform.rotation = Camera.main.transform.rotation;
            }
            tmp.color = new Color(1f, 0.9f, 0.2f, 1f - t);
            elapsed += Time.deltaTime;
            yield return null;
        }

        Destroy(popupObj);
    }

    void SetupFlashOverlay()
    {
        if (uiCanvas == null) return;

        GameObject flashObj = new GameObject("HitFlashOverlay");
        flashObj.transform.SetParent(uiCanvas.transform, false);

        RectTransform rt = flashObj.AddComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        flashImage = flashObj.AddComponent<Image>();
        flashImage.raycastTarget = false;
        flashImage.color = new Color(flashColor.r, flashColor.g, flashColor.b, 0f);
        flashObj.SetActive(false);
    }
}
