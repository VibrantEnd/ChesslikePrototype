using UnityEngine;

public class MoveSpaceScript : MonoBehaviour
{
    public bool IsAvailable;
    public bool CanAttack;
    public bool HasPlayer;
    public bool HasEnemy;
    public bool IsObstacle;
    public Vector2 SquarePosition;
    public Transform PhysicalPosition;

    private Renderer moveRenderer;
    private Color availableColor = new Color(0, 1, 0, 0.5f);
    private Color attackColor = new Color(1, 0, 0, 0.5f);
    private Color obstacleColor = new Color(0, 0, 1, 0.5f);
    private Color baseColor = new Color(0, 0, 0, 0);

    private void Awake()
    {
        moveRenderer = GetComponent<Renderer>();
        moveRenderer.material.color = IsObstacle ? obstacleColor : baseColor;
    }

    public void MarkAsAvailable()
    {
        if (!IsObstacle && !HasPlayer && !CanAttack)
        {
            IsAvailable = true;
            CanAttack = false;
            moveRenderer.material.color = availableColor;
        }
    }

    public void MarkAsAttackable()
    {
        if (!IsObstacle)
        {
            IsAvailable = false;
            CanAttack = true;
            moveRenderer.material.color = attackColor;
        }
    }

    public void MakeUnavailable()
    {
        IsAvailable = false;
        CanAttack = false;

        if (!IsObstacle)
        {
            moveRenderer.material.color = baseColor;
        }
    }

    public void ClearMarking()
    {
        MakeUnavailable(); // Alias for clarity
    }
}
