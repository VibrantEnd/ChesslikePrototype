using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class TurnManager : MonoBehaviour
{
    public static TurnManager Instance;
    public int TurnCount = 0;
    public bool PlayerTurn = true;
    public int playerActionsRemaining = 3;
    public List<EnemyCharacter> Enemies = new List<EnemyCharacter>();

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject); // enforce singleton
    }

    public void PlayerActionTaken()
    {
        if (!PlayerTurn) return; // ignore if enemies are acting

        playerActionsRemaining--;
        if (playerActionsRemaining <= 0)
        {
            StartCoroutine(EnemyPhaseCoroutine());
        }
    }

    private IEnumerator EnemyPhaseCoroutine()
    {
        PlayerTurn = false;

        foreach (EnemyCharacter enemy in Enemies)
        {
            yield return enemy.TryAttackOrMove(); // wait for each enemy's action
        }

        // Reset for player turn
        playerActionsRemaining = 3;
        PlayerTurn = true;
        TurnCount++;
    }
}
