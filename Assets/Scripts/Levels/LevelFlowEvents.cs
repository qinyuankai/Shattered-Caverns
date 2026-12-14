using UnityEngine;

public class LevelFlowEvents : MonoBehaviour
{
    public void CompleteLevel()
    {
        GameFlowController.Instance?.CompleteLevel();
    }

    public void FailLevel()
    {
        RestartLevel();
    }

    public void RestartLevel()
    {
        GameFlowController.Instance?.RestartLevel();
    }

    public void RespawnPlayer()
    {
        GameFlowController.Instance?.RespawnPlayer();
    }
}
