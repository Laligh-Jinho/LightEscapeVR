using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class EscapeGameManager : MonoBehaviour
{
    [Header("Puzzles")]
    [SerializeField] private P1PuzzleManager p1;
    [SerializeField] private P2PuzzleManager p2;
    [SerializeField] private string correctCode = "835";

    [Header("Door")]
    [SerializeField] private Transform door;
    [SerializeField] private Vector3 openOffset = new Vector3(0, 3.2f, 0);
    [SerializeField, Min(0.1f)] private float doorSpeed = 2f;

    [Header("Exit")]
    [SerializeField] private Transform playerHead;
    [SerializeField] private BoxCollider exitZone;

    [Header("Text")]
    [SerializeField] private TMP_Text codeText;
    [SerializeField] private TMP_Text feedbackText;
    [SerializeField] private TMP_Text outsideFeedbackText;

    private string input = "";
    private Vector3 closedPosition;
    private Vector3 openPosition;

    private bool unlocked;
    private bool escaped;
    private bool restarting;
    private bool ready;

    public bool IsEscaped => escaped;

    private void Start()
    {
        if (p1 == null || p2 == null || door == null ||
            playerHead == null || exitZone == null ||
            codeText == null || feedbackText == null ||
            string.IsNullOrEmpty(correctCode))
        {
            Debug.LogError(
                "EscapeGameManager: Assign all Inspector references.",
                this
            );
            enabled = false;
            return;
        }

        closedPosition = door.localPosition;
        openPosition = closedPosition + openOffset;

        input = "";
        unlocked = false;
        escaped = false;
        restarting = false;
        ready = true;

        RefreshCode();
        ShowMessage(
            "Find the digits.\nEnter them in P1 - P2 - P3 order.",
            Color.white
        );
    }

    private void Update()
    {
        if (!ready || restarting || !unlocked)
            return;

        door.localPosition = Vector3.MoveTowards(
            door.localPosition,
            openPosition,
            doorSpeed * Time.deltaTime
        );

        bool doorFullyOpen =
            Vector3.Distance(door.localPosition, openPosition) < 0.01f;

        if (!escaped && doorFullyOpen && IsHeadInsideExit())
        {
            escaped = true;
            ShowMessage(
                "ESCAPED!\nPress RESTART to play again.",
                Color.green
            );
        }
    }

    private bool IsHeadInsideExit()
    {
        Vector3 localPoint =
            exitZone.transform.InverseTransformPoint(playerHead.position)
            - exitZone.center;

        Vector3 halfSize = exitZone.size * 0.5f;

        return Mathf.Abs(localPoint.x) <= halfSize.x
            && Mathf.Abs(localPoint.y) <= halfSize.y
            && Mathf.Abs(localPoint.z) <= halfSize.z;
    }

    public void PressDigit(int digit)
    {
        if (!CanInput() || digit < 0 || digit > 9)
            return;

        if (input.Length >= correctCode.Length)
            return;

        input += digit.ToString();
        RefreshCode();

        ShowMessage("Press ENTER to confirm.", Color.white);
    }

    public void ClearInput()
    {
        if (!CanInput())
            return;

        input = "";
        RefreshCode();
        ShowMessage("Input cleared.", Color.white);
    }

    public void SubmitCode()
    {
        if (!CanInput())
            return;

        if (input.Length != correctCode.Length)
        {
            ShowMessage(
                $"Enter {correctCode.Length} digits.",
                Color.yellow
            );
            return;
        }

        if (!p1.IsSolved || !p2.IsSolved)
        {
            ShowMessage(
                "Complete P1 and P2 first.",
                Color.yellow
            );
            return;
        }

        if (input != correctCode)
        {
            input = "";
            RefreshCode();
            ShowMessage(
                "Wrong code. Try again.",
                new Color(1f, 0.4f, 0.3f)
            );
            return;
        }

        unlocked = true;
        ShowMessage(
            "Correct! Door unlocked.\nWalk through the exit.",
            Color.green
        );
    }

    public void RestartGame()
    {
        if (restarting)
            return;

        Scene scene = SceneManager.GetActiveScene();

        if (scene.buildIndex < 0)
        {
            Debug.LogError(
                "Add MainRoom to the active Build Profile Scene List.",
                this
            );

            if (feedbackText != null)
                ShowMessage("Restart setup error. Check Console.", Color.red);

            return;
        }

        restarting = true;
        Time.timeScale = 1f;
        SceneManager.LoadSceneAsync(scene.buildIndex);
    }

    private bool CanInput()
    {
        return ready && !restarting && !unlocked;
    }

    private void RefreshCode()
    {
        codeText.text = input.PadRight(correctCode.Length, '_');
    }

    private void ShowMessage(string message, Color color)
    {
        feedbackText.text = message;
        feedbackText.color = color;

        if (outsideFeedbackText != null)
        {
            outsideFeedbackText.text = message;
            outsideFeedbackText.color = color;
        }
    }
}
