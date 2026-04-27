using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using TMPro;

public class DiceController : MonoBehaviour
{
    public enum Symbol { Shrimp, Crab, Fish, Rooster, Gourd, Tiger }
    public enum GameState { Idle, Rolling, ShowingResults }
    
    [Header("Dice Settings")]
    public int numberOfDice = 3;
    public GameObject dicePrefab;
    
    [Header("Physics Settings")]
    public float throwForce = 5f;
    public float throwTorque = 10f;
    public Vector3 throwDirection = new Vector3(0, 1, 0.2f);
    
    [Header("Game Settings")]
    public GameState currentState = GameState.Idle;
    public int rerollsRemaining = 2;
    public float maxRollTime = 3f;
    public float stoppedVelocityThreshold = 0.1f;
    
    [Header("Charm Visual Effects")]
    public Color charmGlowColor = Color.yellow;
    public float charmEffectDuration = 1f;
    
    [Header("Ground")]
    public GameObject ground;
    
    // Private lists
    private List<GameObject> diceObjects = new List<GameObject>();
    private List<Rigidbody> diceRigidbodies = new List<Rigidbody>();
    private List<Symbol> currentRoll = new List<Symbol>();
    private List<bool> heldDice = new List<bool>();
    private List<DiceWeights> diceWeightsList = new List<DiceWeights>();
    private GameObject charmPopupPrefab;

    // Charm weight class
    public class DiceWeights
    {
        public Dictionary<Symbol, float> symbolWeights = new Dictionary<Symbol, float>();
        public float totalWeight = 0f;
        public Symbol favoredSymbol;
        
        public void SetWeight(Symbol symbol, float weight)
        {
            if (symbolWeights.ContainsKey(symbol))
            {
                totalWeight -= symbolWeights[symbol];
            }
            
            symbolWeights[symbol] = weight;
            totalWeight += weight;
        }
    }

    void Start()
    {
        SetupGround();
        SetupDice();
        SetupCamera();
        CreateCharmPopupPrefab();
        Debug.Log("Game ready! Press SPACE to roll, C to apply Shrimp charm to first die.");
    }

    void SetupGround()
    {
        if (ground == null)
        {
            ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Ground";
            ground.transform.position = Vector3.zero;
            ground.transform.localScale = new Vector3(2, 1, 2);
            ground.GetComponent<Renderer>().material.color = new Color(0.2f, 0.5f, 0.2f);
        }
    }

    void SetupDice()
    {
        for (int i = 0; i < numberOfDice; i++)
        {
            Vector3 position = new Vector3(i * 2f - 2f, 0.5f, 0f);
            GameObject die = Instantiate(dicePrefab, position, Quaternion.identity);
            die.name = $"Die_{i}";
            
            Rigidbody rb = die.AddComponent<Rigidbody>();
            rb.mass = 1f;
            rb.drag = 0.5f;
            rb.angularDrag = 0.5f;
            rb.useGravity = true;
            rb.isKinematic = true;
            
            diceObjects.Add(die);
            diceRigidbodies.Add(rb);
            currentRoll.Add(Symbol.Shrimp);
            heldDice.Add(false);
            diceWeightsList.Add(null); // No charms initially
        }
        
        Debug.Log($"Created {numberOfDice} dice.");
    }

    void SetupCamera()
    {
        Camera.main.transform.position = new Vector3(0, 8, -8);
        Camera.main.transform.LookAt(new Vector3(0, 0, 0));
    }

    void CreateCharmPopupPrefab()
    {
        charmPopupPrefab = new GameObject("CharmPopup");
        
        TextMeshPro tmp = charmPopupPrefab.AddComponent<TextMeshPro>();
        tmp.text = "CHARM!";
        tmp.fontSize = 8;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = Color.yellow;
        tmp.fontStyle = FontStyles.Bold;
        tmp.sortingOrder = 10;
        tmp.outlineWidth = 0.2f;
        tmp.outlineColor = Color.black;
        
        charmPopupPrefab.SetActive(false);
    }

    void Update()
    {
        // Press SPACE to roll
        if (Input.GetKeyDown(KeyCode.Space) && currentState == GameState.Idle && rerollsRemaining > 0)
        {
            StartCoroutine(RollDice());
        }
        
        // Press C to apply charm (testing)
        if (Input.GetKeyDown(KeyCode.C))
        {
            ApplyCharm(0, Symbol.Shrimp, 0.7f); // 70% Shrimp on first die
            Debug.Log("Charm applied! First die now has 70% chance for Shrimp.");
        }
        
        // Press R to remove charm (testing)
        if (Input.GetKeyDown(KeyCode.R))
        {
            RemoveCharm(0);
            Debug.Log("Charm removed from first die.");
        }
        
        // Click dice to hold/unhold
        if (Input.GetMouseButtonDown(0) && currentState == GameState.Idle)
        {
            TryHoldDice();
        }
    }

    IEnumerator RollDice()
    {
        Debug.Log("Rolling dice...");
        currentState = GameState.Rolling;
        rerollsRemaining--;
        
        for (int i = 0; i < numberOfDice; i++)
        {
            if (!heldDice[i])
            {
                ThrowDie(i);
            }
        }
        
        yield return new WaitForSeconds(0.5f);
        
        float elapsed = 0f;
        bool allStopped = false;
        
        while (!allStopped && elapsed < maxRollTime)
        {
            allStopped = true;
            
            for (int i = 0; i < numberOfDice; i++)
            {
                if (!heldDice[i])
                {
                    if (diceRigidbodies[i].velocity.magnitude > stoppedVelocityThreshold ||
                        diceRigidbodies[i].angularVelocity.magnitude > stoppedVelocityThreshold)
                    {
                        allStopped = false;
                        break;
                    }
                }
            }
            
            elapsed += Time.deltaTime;
            yield return null;
        }
        
        foreach (var rb in diceRigidbodies)
        {
            rb.isKinematic = true;
        }
        
        ReadDiceResults(); // This now applies charms
        
        currentState = GameState.ShowingResults;
        CalculateScore();
        
        yield return new WaitForSeconds(1f);
        
        currentState = GameState.Idle;
        Debug.Log($"Roll complete. Rerolls remaining: {rerollsRemaining}");
    }

    void ThrowDie(int index)
    {
        Rigidbody rb = diceRigidbodies[index];
        GameObject die = diceObjects[index];
        
        die.transform.position = new Vector3(index * 2f - 2f, 5f, 0f);
        die.transform.rotation = Random.rotation;
        
        rb.isKinematic = false;
        
        Vector3 randomThrow = throwDirection;
        randomThrow.x += Random.Range(-0.3f, 0.3f);
        randomThrow.z += Random.Range(-0.3f, 0.3f);
        rb.AddForce(randomThrow * throwForce, ForceMode.Impulse);
        
        Vector3 randomTorque = new Vector3(
            Random.Range(-1f, 1f),
            Random.Range(-1f, 1f),
            Random.Range(-1f, 1f)
        ).normalized;
        rb.AddTorque(randomTorque * throwTorque, ForceMode.Impulse);
    }

    void ReadDiceResults()
    {
        for (int i = 0; i < numberOfDice; i++)
        {
            if (!heldDice[i])
            {
                Symbol physicalResult = GetTopFace(diceObjects[i]);
                Symbol finalResult = ApplyWeights(i, physicalResult);
                currentRoll[i] = finalResult;
                
                // If charm changed the result, show visual effect
                if (physicalResult != finalResult)
                {
                    Debug.Log($"✨ Die {i}: {physicalResult} → {finalResult} (CHARM ACTIVATED!)");
                    StartCoroutine(ActivateCharmEffect(i, finalResult));
                }
                else
                {
                    Debug.Log($"Die {i}: {finalResult}");
                }
            }
        }
    }

    Symbol ApplyWeights(int diceIndex, Symbol physicalResult)
    {
        DiceWeights weights = GetDiceWeights(diceIndex);
        
        if (weights == null || weights.totalWeight <= 0)
        {
            return physicalResult; // No charm, use physical result
        }
        
        // Weighted random
        float roll = Random.Range(0f, weights.totalWeight);
        float cumulative = 0f;
        
        foreach (var kvp in weights.symbolWeights)
        {
            cumulative += kvp.Value;
            if (roll < cumulative)
            {
                return kvp.Key;
            }
        }
        
        return physicalResult;
    }

    IEnumerator ActivateCharmEffect(int diceIndex, Symbol finalSymbol)
    {
        GameObject die = diceObjects[diceIndex];
        Vector3 diePosition = die.transform.position;
        
        // 1. Show popup text
        GameObject popup = Instantiate(charmPopupPrefab, diePosition + Vector3.up * 2f, Quaternion.identity);
        popup.SetActive(true);
        
        DiceWeights weights = GetDiceWeights(diceIndex);
        string symbolName = weights != null ? weights.favoredSymbol.ToString() : finalSymbol.ToString();
        
        TextMeshPro popupText = popup.GetComponent<TextMeshPro>();
        if (popupText != null)
        {
            popupText.text = $"{symbolName}\nCHARM!";
            popup.transform.LookAt(Camera.main.transform);
            popup.transform.Rotate(0, 180, 0);
        }
        
        // 2. Pulse effect on die
        StartCoroutine(PulseDie(diceIndex));
        
        // 3. Animate popup
        StartCoroutine(AnimatePopup(popup));
        
        // 4. Wait then rotate die to correct face
        yield return new WaitForSeconds(0.3f);
        yield return StartCoroutine(SnapDieToFace(diceIndex, finalSymbol));
    }

    IEnumerator PulseDie(int diceIndex)
    {
        GameObject die = diceObjects[diceIndex];
        Vector3 originalScale = die.transform.localScale;
        
        float elapsed = 0f;
        while (elapsed < charmEffectDuration)
        {
            float pulse = Mathf.Sin(elapsed * 10f) * 0.15f;
            die.transform.localScale = originalScale * (1f + pulse);
            elapsed += Time.deltaTime;
            yield return null;
        }
        
        die.transform.localScale = originalScale;
    }

    IEnumerator AnimatePopup(GameObject popup)
    {
        TextMeshPro tmp = popup.GetComponent<TextMeshPro>();
        Vector3 startPos = popup.transform.position;
        Vector3 endPos = startPos + Vector3.up * 2f;
        
        float duration = 1.5f;
        float elapsed = 0f;
        
        while (elapsed < duration)
        {
            float t = elapsed / duration;
            popup.transform.position = Vector3.Lerp(startPos, endPos, t);
            
            if (tmp != null)
            {
                Color color = tmp.color;
                color.a = 1f - t;
                tmp.color = color;
            }
            
            popup.transform.localScale = Vector3.one * (1f + t * 0.5f);
            elapsed += Time.deltaTime;
            yield return null;
        }
        
        Destroy(popup);
    }

    IEnumerator SnapDieToFace(int diceIndex, Symbol symbol)
    {
        GameObject die = diceObjects[diceIndex];
        Quaternion targetRotation = GetRotationForSymbol(symbol);
        Quaternion startRotation = die.transform.rotation;
        
        float duration = 0.5f;
        float elapsed = 0f;
        
        while (elapsed < duration)
        {
            float t = elapsed / duration;
            float smoothT = 1f - (1f - t) * (1f - t); // Ease out
            
            die.transform.rotation = Quaternion.Slerp(startRotation, targetRotation, smoothT);
            elapsed += Time.deltaTime;
            yield return null;
        }
        
        die.transform.rotation = targetRotation;
    }

    Quaternion GetRotationForSymbol(Symbol symbol)
    {
        // Match the face orientations from our mesh
        switch (symbol)
        {
            case Symbol.Shrimp:   return Quaternion.Euler(0, 0, 0);      // Top
            case Symbol.Crab:     return Quaternion.Euler(180, 0, 0);    // Bottom
            case Symbol.Fish:     return Quaternion.Euler(-90, 0, 0);    // Front
            case Symbol.Rooster:  return Quaternion.Euler(90, 0, 0);     // Back
            case Symbol.Gourd:    return Quaternion.Euler(0, 0, -90);    // Right
            case Symbol.Tiger:    return Quaternion.Euler(0, 0, 90);     // Left
            default:              return Quaternion.identity;
        }
    }

    public void ApplyCharm(int diceIndex, Symbol favoredSymbol, float bonusChance)
    {
        DiceWeights weights = new DiceWeights();
        weights.favoredSymbol = favoredSymbol;
        
        // Favored symbol gets the bonus chance
        weights.SetWeight(favoredSymbol, bonusChance);
        
        // Other symbols share the rest
        float remainingProbability = 1f - bonusChance;
        float otherSymbolWeight = remainingProbability / 5f;
        
        foreach (Symbol symbol in System.Enum.GetValues(typeof(Symbol)))
        {
            if (symbol != favoredSymbol)
            {
                weights.SetWeight(symbol, otherSymbolWeight);
            }
        }
        
        diceWeightsList[diceIndex] = weights;
        Debug.Log($"Charm applied to die {diceIndex}: {favoredSymbol} now has {bonusChance * 100}% chance");
    }

    public void RemoveCharm(int diceIndex)
    {
        if (diceIndex >= 0 && diceIndex < diceWeightsList.Count)
        {
            diceWeightsList[diceIndex] = null;
        }
    }

    DiceWeights GetDiceWeights(int diceIndex)
    {
        if (diceIndex >= 0 && diceIndex < diceWeightsList.Count)
        {
            return diceWeightsList[diceIndex];
        }
        return null;
    }

    Symbol GetTopFace(GameObject die)
    {
        Vector3[] faceNormals = new Vector3[]
        {
            Vector3.up,      // Shrimp (top)
            Vector3.down,    // Crab (bottom)
            Vector3.forward, // Fish (front)
            Vector3.back,    // Rooster (back)
            Vector3.right,   // Gourd (right)
            Vector3.left     // Tiger (left)
        };
        
        Symbol[] faceSymbols = new Symbol[]
        {
            Symbol.Shrimp,
            Symbol.Crab,
            Symbol.Fish,
            Symbol.Rooster,
            Symbol.Gourd,
            Symbol.Tiger
        };
        
        float maxDot = -1f;
        int topFaceIndex = 0;
        
        for (int i = 0; i < faceNormals.Length; i++)
        {
            Vector3 worldNormal = die.transform.TransformDirection(faceNormals[i]);
            float dot = Vector3.Dot(worldNormal, Vector3.up);
            
            if (dot > maxDot)
            {
                maxDot = dot;
                topFaceIndex = i;
            }
        }
        
        return faceSymbols[topFaceIndex];
    }

    void TryHoldDice()
    {
        Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);
        RaycastHit hit;
        
        if (Physics.Raycast(ray, out hit))
        {
            for (int i = 0; i < diceObjects.Count; i++)
            {
                if (hit.collider.gameObject == diceObjects[i])
                {
                    ToggleHold(i);
                    break;
                }
            }
        }
    }

    void ToggleHold(int index)
    {
        if (currentState != GameState.Idle) return;
        
        heldDice[index] = !heldDice[index];
        
        if (heldDice[index])
        {
            diceObjects[index].transform.localScale = Vector3.one * 1.2f;
            Debug.Log($"Die {index} HELD");
        }
        else
        {
            diceObjects[index].transform.localScale = Vector3.one;
            Debug.Log($"Die {index} RELEASED");
        }
    }

    void CalculateScore()
    {
        Dictionary<Symbol, int> counts = new Dictionary<Symbol, int>();
        
        foreach (Symbol symbol in System.Enum.GetValues(typeof(Symbol)))
        {
            counts[symbol] = 0;
        }
        
        foreach (Symbol rolled in currentRoll)
        {
            counts[rolled]++;
        }
        
        int score = 0;
        foreach (var kvp in counts)
        {
            if (kvp.Value == 2) score += 2;
            if (kvp.Value == 3) score += 10;
        }
        
        Debug.Log($"SCORE: {score} points");
        Debug.Log($"Results: {string.Join(", ", currentRoll)}");
    }

    

}