using TMPro;
using UnityEngine;
using UnityEngine.Events;

public sealed class P1PuzzleManager : MonoBehaviour
{
    [Header("Answer")]
    [SerializeField, Range(1, 5)]
    private int correctStatueId = 2;

    [Header("Feedback")]
    [SerializeField] private TMP_Text feedbackText;

    [Header("Progress")]
    [SerializeField] private bool isSolved;
    [SerializeField] private UnityEvent onSolved = new UnityEvent();

    public bool IsSolved => isSolved;

    private void Start()
    {
        ResetPuzzle();
    }

    public void SelectStatue(int statueId)
    {
        if (!isActiveAndEnabled || isSolved)
            return;

        if (statueId < 1 || statueId > 5)
        {
            Debug.LogWarning("P1: Invalid statue ID.", this);
            return;
        }

        if (statueId == correctStatueId)
        {
            // Record completion before notifying other objects.
            isSolved = true;

            ShowFeedback(
                "Correct! P1 complete.\n<size=180%>8</size>",
                Color.green
            );

            Debug.Log($"P1 solved: Statue_{statueId:00}", this);
            onSolved.Invoke();
        }
        else
        {
            ShowFeedback(
                "Not this one. Try again.",
                new Color(1f, 0.4f, 0.3f)
            );

            Debug.Log($"P1 wrong answer: Statue_{statueId:00}", this);
        }
    }

    [ContextMenu("Reset Puzzle")]
    public void ResetPuzzle()
    {
        isSolved = false;

        ShowFeedback(
            "Find the statue that does not react to light.",
            Color.white
        );
    }

    private void ShowFeedback(string message, Color color)
    {
        if (feedbackText == null)
            return;

        feedbackText.text = message;
        feedbackText.color = color;
    }
}