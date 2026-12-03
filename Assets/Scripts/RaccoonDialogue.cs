
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class RaccoonDialogue : MonoBehaviour
{
    [Header("Raccoon")]
    [SerializeField] private Image raccoonImage;
    [SerializeField] private RectTransform raccoonTransform;

    [Header("Sprites")]
    [SerializeField] private Sprite idleSprite;
    [SerializeField] private Sprite talkingSprite;

    [Header("Dialogue UI")]
    [SerializeField] private GameObject dialogueBox;
    [SerializeField] private TMP_Text dialogueText;

    [Header("Random Messages")]
    [TextArea(2, 4)]
    [SerializeField] private string[] messages;

    [Header("Dialogue Timing")]
    [SerializeField] private float minInterval = 8f;
    [SerializeField] private float maxInterval = 15f;
    [SerializeField] private float dialogueDuration = 4f;

    [Header("Idle Sway")]
    [SerializeField] private float swayAngle = 8f;
    [SerializeField] private float swaySpeed = 2f;

    [Header("Squish Animation")]
    [SerializeField] private float squishDuration = 0.3f;
    [SerializeField] private float squishAmount = 0.2f;

    private bool isTalking;
    private Vector3 originalScale;

    private void Start()
    {
        originalScale = raccoonTransform.localScale;

        raccoonImage.sprite = idleSprite;
        dialogueBox.SetActive(false);

        StartCoroutine(DialogueLoop());
    }

    private void Update()
    {
        // Idle sway when not talking.
        if (!isTalking)
        {
            float sway = Mathf.Sin(Time.time * swaySpeed)
                         * swayAngle;

            raccoonTransform.localRotation =
                Quaternion.Euler(0f, 0f, sway);
        }
    }

    private IEnumerator DialogueLoop()
    {
        while (true)
        {
            // Wait a random amount of time.
            float waitTime = Random.Range(
                minInterval,
                maxInterval
            );

            yield return new WaitForSeconds(waitTime);

            // Display a random message.
            if (messages.Length > 0)
            {
                ShowDialogue();

                yield return new WaitForSeconds(
                    dialogueDuration
                );

                HideDialogue();
            }
        }
    }

    private void ShowDialogue()
    {
        isTalking = true;

        dialogueBox.SetActive(true);

        raccoonImage.sprite = talkingSprite;

        int randomIndex = Random.Range(
            0,
            messages.Length
        );

        dialogueText.text = messages[randomIndex];

        // Reset rotation before squishing.
        raccoonTransform.localRotation = Quaternion.identity;

        StartCoroutine(SquishAnimation());
    }

    private void HideDialogue()
    {
        isTalking = false;

        dialogueBox.SetActive(false);

        raccoonImage.sprite = idleSprite;

        raccoonTransform.localScale = originalScale;
    }

    private IEnumerator SquishAnimation()
    {
        float timer = 0f;

        while (timer < squishDuration)
        {
            timer += Time.deltaTime;

            float progress = timer / squishDuration;

            // One quick squash and stretch.
            float wave = Mathf.Sin(progress * Mathf.PI);

            float scaleX = 1f + wave * squishAmount;
            float scaleY = 1f - wave * squishAmount;

            raccoonTransform.localScale = new Vector3(
                originalScale.x * scaleX,
                originalScale.y * scaleY,
                originalScale.z
            );

            yield return null;
        }

        raccoonTransform.localScale = originalScale;
    }
}
