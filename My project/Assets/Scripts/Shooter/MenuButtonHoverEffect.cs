using UnityEngine;
using UnityEngine.EventSystems;
using TMPro;

namespace ShooterGame
{
    public class MenuButtonHoverEffect : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        [SerializeField] private TMP_Text targetText;
        [SerializeField] private Color normalColor = Color.white;
        [SerializeField] private Color hoverColor = new Color(1f, 0.72f, 0.18f, 1f);
        [SerializeField] private float hoverScale = 1.1f;

        private void Reset()
        {
            targetText = GetComponentInChildren<TMP_Text>();
        }

        private void OnEnable()
        {
            transform.localScale = Vector3.one;
            if (targetText == null) targetText = GetComponentInChildren<TMP_Text>();
            if (targetText != null) targetText.color = normalColor;
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            transform.localScale = Vector3.one * hoverScale;
            if (targetText != null) targetText.color = hoverColor;
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            transform.localScale = Vector3.one;
            if (targetText != null) targetText.color = normalColor;
        }
    }
}
