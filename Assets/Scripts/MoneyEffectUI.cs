using UnityEngine;
using System.Collections;
using TMPro;

public class MoneyEffectUI : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI effectText;
    [SerializeField] private float displayDuration = 1.5f;
    [SerializeField] private float riseSpeed = 60f;
    [SerializeField] private Color gainColor = Color.green;
    [SerializeField] private Color noMatchColor = Color.red;

    private Vector2 originalAnchoredPos;

    void Start()
    {
        if (effectText != null)
        {
            originalAnchoredPos = effectText.rectTransform.anchoredPosition;
            effectText.gameObject.SetActive(false);
        }
    }

    public void Show(int payout)
    {
        StopAllCoroutines();
        StartCoroutine(ShowEffect(payout));
    }

    IEnumerator ShowEffect(int amount)
    {
        if (effectText == null) yield break;

        effectText.gameObject.SetActive(true);
        effectText.rectTransform.anchoredPosition = originalAnchoredPos;

        if (amount > 0)
        {
            effectText.text  = $"+${amount}";
            effectText.color = gainColor;
        }
        else
        {
            effectText.text  = "No match!";
            effectText.color = noMatchColor;
        }

        Color startColor = effectText.color;
        float elapsed = 0f;

        while (elapsed < displayDuration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / displayDuration;

            // Rise upward
            effectText.rectTransform.anchoredPosition =
                originalAnchoredPos + Vector2.up * (riseSpeed * elapsed);

            // Fade out in the second half
            if (t > 0.5f)
            {
                float alpha = 1f - ((t - 0.5f) / 0.5f);
                effectText.color = new Color(startColor.r, startColor.g, startColor.b, alpha);
            }

            yield return null;
        }

        effectText.gameObject.SetActive(false);
        effectText.rectTransform.anchoredPosition = originalAnchoredPos;
        effectText.color = startColor;
    }
}