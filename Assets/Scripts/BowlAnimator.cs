using UnityEngine;
using System.Collections;

/// <summary>
/// Attach to Bowl. Uses the Animator on Bowl for both shake and open clips.
/// Set shakeDuration / liftDuration in Inspector to match your clip lengths.
/// </summary>
public class BowlAnimator : MonoBehaviour
{
    [Header("Animator")]
    [SerializeField] private Animator bowlAnimator;

    [Header("Clip Durations (must match your animation clips)")]
    [SerializeField] private float shakeDuration = 2f;
    [SerializeField] private float liftDuration  = 0.5f;

    public IEnumerator PlayShake(float duration)
    {
        bowlAnimator.SetTrigger("Shake");
        yield return new WaitForSeconds(shakeDuration);
    }

    public IEnumerator PlayLidOpen()
    {
        bowlAnimator.SetTrigger("Open");
        yield return new WaitForSeconds(liftDuration);
    }

    public void InstantReset()
    {
        bowlAnimator.ResetTrigger("Shake");
        bowlAnimator.ResetTrigger("Open");
        bowlAnimator.SetTrigger("Reset");
        bowlAnimator.Play("Idle", 0, 0f);
    }
}
