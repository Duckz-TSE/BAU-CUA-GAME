using UnityEngine;
using UnityEngine.EventSystems;
using System.Collections;

public class ButtonEffect : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
{
    [Header("Hover")]
    [SerializeField] private float hoverScale = 1.1f;
    [SerializeField] private float hoverSpeed = 10f;

    [Header("Click")]
    [SerializeField] private float clickScale = 0.85f;
    [SerializeField] private float clickBounceScale = 1.15f;
    [SerializeField] private float clickSpeed = 15f;

    private Vector3 originalScale;
    private Vector3 targetScale;
    private bool isHovering = false;
    private bool isPressed = false;

    void Start()
    {
        originalScale = transform.localScale;
        targetScale = originalScale;
    }

    void Update()
    {
        transform.localScale = Vector3.Lerp(transform.localScale, targetScale, Time.deltaTime * clickSpeed);
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        isHovering = true;
        if (!isPressed)
        {
            targetScale = originalScale * hoverScale;
        }
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        isHovering = false;
        if (!isPressed)
        {
            targetScale = originalScale;
        }
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        isPressed = true;
        targetScale = originalScale * clickScale;
        StartCoroutine(ClickBounce());
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        isPressed = false;
        targetScale = isHovering ? originalScale * hoverScale : originalScale;
    }

    IEnumerator ClickBounce()
    {
        // Wait for the squish
        yield return new WaitForSeconds(0.1f);

        if (isPressed)
        {
            // Bounce back up
            targetScale = originalScale * clickBounceScale;
            yield return new WaitForSeconds(0.1f);
            targetScale = isHovering ? originalScale * hoverScale : originalScale;
        }

        isPressed = false;
    }
}
