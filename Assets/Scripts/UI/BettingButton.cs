using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;
using System.Collections;
using System.Collections.Generic;

public class BettingButton : MonoBehaviour, IPointerClickHandler
{
    [Header("Button Settings")]
    [SerializeField] private DiceSystem.Symbol animalSymbol;

    [Header("Mark Spawn")]
    [SerializeField] private Transform markSpawnPoint;
    [SerializeField] private Color markColor = new Color(1f, 0.84f, 0f);
    [SerializeField] private float cubeSize = 0.08f;
    [SerializeField] private float spawnHeight = 0.4f;
    [SerializeField] private float randomOffset = 0.04f;

    [Header("Colors")]
    [SerializeField] private Color normalColor = Color.white;
    [SerializeField] private Color hoverColor = Color.yellow;
    [SerializeField] private Color selectedColor = Color.green;

    private Button button;
    private BettingManager bettingManager;
    private ColorBlock colorBlock;
    private TextMeshProUGUI buttonText;
    private int betCount = 0;
    private string originalText;
    private List<GameObject> markCubes = new List<GameObject>();

    void Start()
    {
        button = GetComponent<Button>();
        bettingManager = FindObjectOfType<BettingManager>();

        buttonText = GetComponentInChildren<TextMeshProUGUI>();
        if (buttonText != null)
            originalText = buttonText.text;

        if (button == null || bettingManager == null) return;

        colorBlock = button.colors;
        colorBlock.normalColor = normalColor;
        colorBlock.highlightedColor = hoverColor;
        colorBlock.pressedColor = hoverColor;
        colorBlock.selectedColor = normalColor;
        button.colors = colorBlock;
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (bettingManager == null) return;

        if (eventData.button == PointerEventData.InputButton.Left)
            PlaceMark();
        else if (eventData.button == PointerEventData.InputButton.Right)
            RemoveMark();
    }

    // ==================== PLACE / REMOVE ====================

    void PlaceMark()
    {
        bool success = bettingManager.PlaceBet(animalSymbol);
        if (!success) return;

        betCount++;
        UpdateButtonVisual();
        SpawnMarkCube();
        AudioManager.Instance?.PlayMarkPlace();
    }

    void RemoveMark()
    {
        if (betCount <= 0) return;

        bettingManager.RemoveBet(animalSymbol);
        betCount--;
        UpdateButtonVisual();
        DespawnLastCube();
        AudioManager.Instance?.PlayMarkRemove();
    }

    // ==================== BUTTON VISUAL ====================

    void UpdateButtonVisual()
    {
        if (buttonText != null)
            buttonText.text = betCount > 1 ? originalText + " " + betCount + "x" : originalText;

        colorBlock.normalColor = betCount > 0 ? selectedColor : normalColor;
        colorBlock.highlightedColor = hoverColor;
        colorBlock.pressedColor = hoverColor;
        button.colors = colorBlock;
        button.OnDeselect(null);
    }

    // ==================== 3D MARK CUBES ====================

    void SpawnMarkCube()
    {
        if (markSpawnPoint == null) return;

        GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
        cube.name = "BetMark";
        cube.transform.localScale = Vector3.one * cubeSize;

        // Spawn above the point with small random offset so they don't stack perfectly
        Vector3 spawnPos = markSpawnPoint.position + Vector3.up * spawnHeight;
        spawnPos.x += Random.Range(-randomOffset, randomOffset);
        spawnPos.z += Random.Range(-randomOffset, randomOffset);
        cube.transform.position = spawnPos;
        cube.transform.rotation = Random.rotation;

        // Gold color
        Renderer rend = cube.GetComponent<Renderer>();
        rend.material.color = markColor;

        // Physics — settles quickly on the table
        Rigidbody rb = cube.AddComponent<Rigidbody>();
        rb.mass = 0.05f;
        rb.drag = 1f;
        rb.angularDrag = 3f;

        markCubes.Add(cube);
    }

    void DespawnLastCube()
    {
        if (markCubes.Count == 0) return;

        int last = markCubes.Count - 1;
        GameObject cube = markCubes[last];
        markCubes.RemoveAt(last);

        // Fling upward then destroy
        Rigidbody rb = cube.GetComponent<Rigidbody>();
        if (rb != null)
            rb.AddForce(Vector3.up * 3f, ForceMode.Impulse);

        Destroy(cube, 0.5f);
    }

    // ==================== WIN PULSE ====================

    public DiceSystem.Symbol GetSymbol() => animalSymbol;
    public List<GameObject> GetMarkCubes() => markCubes;
    public Transform GetMarkSpawnPoint() => markSpawnPoint;

    public void PlayWinPulse(Color winColor, int pulses = 3, float pulseDuration = 1.2f)
    {
        StartCoroutine(WinPulseRoutine(winColor, pulses, pulseDuration));
    }

    IEnumerator WinPulseRoutine(Color winColor, int pulses, float pulseDuration)
    {
        Color baseColor = colorBlock.normalColor;
        float elapsed = 0f;

        while (elapsed < pulseDuration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / pulseDuration;
            float pulse = Mathf.Abs(Mathf.Sin(t * Mathf.PI * pulses));
            colorBlock.normalColor = Color.Lerp(baseColor, winColor, pulse);
            button.colors = colorBlock;
            button.OnDeselect(null);
            yield return null;
        }

        colorBlock.normalColor = baseColor;
        button.colors = colorBlock;
        button.OnDeselect(null);
    }

    // ==================== RESET ====================

    public void ResetVisual()
    {
        betCount = 0;

        foreach (GameObject cube in markCubes)
        {
            if (cube != null) Destroy(cube);
        }
        markCubes.Clear();

        if (buttonText != null)
            buttonText.text = originalText;

        colorBlock.normalColor = normalColor;
        colorBlock.highlightedColor = hoverColor;
        colorBlock.pressedColor = hoverColor;
        button.colors = colorBlock;
        button.OnDeselect(null);
    }
}
