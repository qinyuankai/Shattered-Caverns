using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class DialogueView : MonoBehaviour
{
    public enum Season
    {
        Spring,
        Summer,
        Autumn,
        Winter
    }

    [SerializeField] private Image frame;
    [SerializeField] private Sprite springFrame;
    [SerializeField] private Sprite summerFrame;
    [SerializeField] private Sprite autumnFrame;
    [SerializeField] private Sprite winterFrame;
    [SerializeField] private Image leftPortrait;
    [SerializeField] private Image rightPortrait;
    [SerializeField] private TMP_Text speakerName;
    [SerializeField] private TMP_Text bodyText;
    [SerializeField] private TMP_Text continuePrompt;

    public Image LeftPortrait => leftPortrait;
    public Image RightPortrait => rightPortrait;
    public TMP_Text SpeakerName => speakerName;
    public TMP_Text BodyText => bodyText;
    public TMP_Text ContinuePrompt => continuePrompt;

    public void ApplySeason(Season season)
    {
        frame.sprite = season switch
        {
            Season.Summer => summerFrame,
            Season.Autumn => autumnFrame,
            Season.Winter => winterFrame,
            _ => springFrame
        };
    }
}
