using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

public class GameManager : MonoBehaviour
{
    private int _targetsRemaining;
    [SerializeField] private GameObject ggPanel;

    private void Awake()
    {
        // Find all GuardScript instances that are marked as targets
        var targets = FindObjectsOfType<GuardScript>().Where(g => g != null && g.isTarget).ToArray();

        _targetsRemaining = targets.Length;

        foreach (GuardScript guard in targets)
        {
            guard.OnDeathEvent += HandleTargetDeath;
        }

        Debug.Log($"GameManager: Registered {_targetsRemaining} target(s).");
    }

    private void HandleTargetDeath(GuardScript guard)
    {
        guard.OnDeathEvent -= HandleTargetDeath;

        _targetsRemaining = Mathf.Max(0, _targetsRemaining - 1);
        Debug.Log($"GameManager: Target '{guard.name}' died. Remaining: {_targetsRemaining}");

        if (_targetsRemaining == 0)
        {
            AllTargetsFinished();
        }
    }

    private void AllTargetsFinished()
    {
        ggPanel.SetActive(true);

        var player = FindObjectOfType<PlayerScript>();
        if (player != null)
        {
            player.OnGameFinished();
        }
        else
        {
            Debug.LogWarning("PlayerScript not found in the scene. Make sure the Player has a PlayerScript component.");
        }
    }


    public void Restart()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }
}
