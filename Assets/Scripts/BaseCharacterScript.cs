using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static CharacterTypeScript;

public abstract class BaseCharacter : MonoBehaviour
{
    public CharacterType characterType;
    public Vector2 CharPosition;
    public Vector3 FuturePosition;
    public MoveSpaceScript CurrentSpace;

    public static List<BaseCharacter> AllCharacters = new List<BaseCharacter>();

    protected float moveDuration = 0.5f;
    protected float moveTimer = 0f;
    protected float moveSpeed = 2f;
    protected Vector3 vertOffset = new Vector3(0, 0.5f, 0);
    protected int RolledDice = 6;
    protected List<Vector2> allMovements = new List<Vector2>();
    public int Health = 3;

    protected Animator animator;

    protected bool isDashAttacking = false;
    private Quaternion baseRotation;

    private Coroutine rotateRoutine;
    public float rotateSpeed = 720f; // degrees per second
    


    protected virtual void Awake()
    {
        FuturePosition = transform.position;
        animator = GetComponentInChildren<Animator>();
        AllCharacters.Add(this);
        baseRotation = transform.rotation;
    }

    protected virtual void Update()
    {
        if (Vector3.Distance(transform.position, FuturePosition) > 0.01f)
        {
            moveTimer += Time.deltaTime;
            transform.position = Vector3.Lerp(transform.position, FuturePosition, Time.deltaTime * moveSpeed);
        }
    }

    protected virtual void Start()
    {
        MoveSpaceScript[] spaces = Object.FindObjectsByType<MoveSpaceScript>(FindObjectsSortMode.None);
        foreach (var space in spaces)
        {
            if (space.SquarePosition == CharPosition)
            {
                MoveToSpace(space); // Ensures CharPosition and CurrentSpace are correct
                break;
            }
        }
    }

    public virtual Vector2[] GetMovementPattern()
    {
        switch (characterType)
        {
            case CharacterType.PlayerPawn: return new[] { new Vector2(0, 1), new Vector2(1,0), new Vector2(-1,0), new Vector2(0,-1) };
            case CharacterType.EnemyPawn: return new[] { new Vector2(0, -1) };
            case CharacterType.PlayerRook:
            case CharacterType.EnemyRook:
                return new[] { new Vector2(1, 0), new Vector2(0, 1), new Vector2(-1, 0), new Vector2(0, -1) };
            case CharacterType.PlayerBishop:
            case CharacterType.EnemyBishop:
                return new[] { new Vector2(1, 1), new Vector2(-1, 1), new Vector2(-1, -1), new Vector2(1, -1) };
            case CharacterType.PlayerKnight:
            case CharacterType.EnemyKnight:
                return new[] {
                    new Vector2(-1, 2), new Vector2(-2, 1), new Vector2(-1, -2), new Vector2(-2, -1),
                    new Vector2(1, -2), new Vector2(2, -1), new Vector2(1, 2), new Vector2(2, 1)
                };
            case CharacterType.PlayerQueen:
            case CharacterType.EnemyQueen:
                return new[] {
                    new Vector2(1, 0), new Vector2(0, 1), new Vector2(-1, 0), new Vector2(0, -1),
                    new Vector2(1, 1), new Vector2(-1, 1), new Vector2(-1, -1), new Vector2(1, -1)
                };
            case CharacterType.PlayerKing:
            case CharacterType.EnemyKing:
                return new[] {
                    new Vector2(1, 0), new Vector2(0, 1), new Vector2(-1, 0), new Vector2(0, -1),
                    new Vector2(1, 1), new Vector2(-1, 1), new Vector2(-1, -1), new Vector2(1, -1)
                };
            default: return new Vector2[0];
        }
    }

    public virtual List<Vector2> GetAttackOffsets()
    {
        switch (characterType)
        {
            case CharacterType.PlayerPawn: return new List<Vector2> { new Vector2(1, -1), new Vector2(-1, -1), new Vector2(1, 1), new Vector2(-1, 1) };
            case CharacterType.EnemyPawn: return new List<Vector2> { new Vector2(1, -1), new Vector2(-1, -1), new Vector2(1,1), new Vector2(-1,1)};
            default: return new List<Vector2>(GetMovementPattern());
        }
    }


    public virtual bool CanAttackPlayer(Vector2 fromPosition, Vector2 playerGridPos)
    {
        var attackOffsets = GetAttackOffsets();
        foreach (Vector2 offset in attackOffsets)
        {
            if (fromPosition + offset == playerGridPos)
                return true;
        }
        return false;
    }

    protected void MoveToSpace(MoveSpaceScript space, bool rotate = true)
    {
        // Rotate toward destination tile BEFORE movement starts
        RotateToward(space.transform);

        FuturePosition = space.transform.position + vertOffset;
        CharPosition = space.SquarePosition;
        CurrentSpace = space;

        // Only play movement animation if NOT in DashAttack
        if (!isDashAttacking && animator != null)
            animator.SetTrigger("Move");

        moveTimer = 0f; // ensures smooth lerp
    }


    public virtual void TakeDamage(int amount)
    {

        if(animator != null)
        {
            animator.SetTrigger("IsHit");
        }

        if (characterType.ToString().Contains("Player") && amount > 1)
        {
            amount = 1; // Cap damage to 1 for player
        }

        Health -= amount;
        Debug.Log($"{gameObject.name} took {amount} damage. Remaining HP: {Health}");

        if (Health <= 0)
        {
            Die();
        }
    }


    protected virtual void Die()
    {
        Debug.Log($"{gameObject.name} has died.");
        AllCharacters.Remove(this);
        Destroy(gameObject);
    }

    protected void MakeSpacesUnavailable()
    {
        Debug.Log("MakeSpacesUnavailable called by: " + gameObject.name);
        foreach (var space in Object.FindObjectsByType<MoveSpaceScript>(FindObjectsSortMode.None))
        {
            space.MakeUnavailable();
        }
    }

    protected MoveSpaceScript GetSpaceAtPosition(MoveSpaceScript[] spaces, Vector2 position)
    {
        foreach (var space in spaces)
        {
            if (space.SquarePosition == position)
                return space;
        }
        return null;
    }

    protected List<Vector2> GenerateReachableOffsets(Vector2[] pattern, int depth)
    {
        List<Vector2> results = new List<Vector2>();
        MoveSpaceScript[] spaces = Object.FindObjectsByType<MoveSpaceScript>(FindObjectsSortMode.None);

        bool isSingleStep = characterType.ToString().Contains("Pawn") ||
                            characterType.ToString().Contains("King") ||
                            characterType.ToString().Contains("Knight");

        foreach (Vector2 dir in pattern)
        {
            if (isSingleStep)
            {
                Vector2 targetPos = CharPosition + dir;
                MoveSpaceScript space = GetSpaceAtPosition(spaces, targetPos);
                if (space != null && !space.IsObstacle)
                {
                    results.Add(dir);
                }
            }
            else
            {
                for (int i = 1; i <= depth; i++)
                {
                    Vector2 step = dir * i;
                    Vector2 targetPos = CharPosition + step;
                    MoveSpaceScript space = GetSpaceAtPosition(spaces, targetPos);
                    if (space == null || space.IsObstacle) break;
                    results.Add(step);
                }
            }
        }

        return results;
    }




    protected void GenerateOffsetsRecursive(Vector2 current, Vector2[] pattern, int depth, List<Vector2> results)
    {
        if (depth == 0)
        {
            results.Add(current);
            return;
        }

        foreach (Vector2 step in pattern)
        {
            GenerateOffsetsRecursive(current + step, pattern, depth - 1, results);
        }
    }

    public virtual int CalculateDamage(CharacterType type, Vector2 attackerPos, Vector2 targetPos, int range)
    {
        int baseDamage = GetBaseDamage(type);
        int distance = Mathf.Abs((int)(attackerPos.x - targetPos.x)) + Mathf.Abs((int)(attackerPos.y - targetPos.y));

        if (distance > range)
            return 0;

        float proximityFactor = 1f - ((float)distance / range); // 1 at close, 0 at max
        float scaledDamage = Mathf.Lerp(1f, baseDamage, proximityFactor); // 1 at far, baseDamage at close

        return Mathf.RoundToInt(scaledDamage);
    }


    public IEnumerator DashAttack(BaseCharacter target)
    {
        if (isDashAttacking)
        {
            yield break;
        }
        isDashAttacking = true;

        MoveSpaceScript originalSpace = CurrentSpace;

        // Compute direct halfway point in world space, not grid
        Vector3 startWorldPos = transform.position;
        Vector3 targetWorldPos = target.transform.position;
        Vector3 midPointWorld = (startWorldPos + targetWorldPos) / 2f;
        // midPointWorld.y += vertOffset.y; // keep vertical offset

        // Face target BEFORE moving
        RotateToward(target.transform);

        if (animator != null)
            animator.SetTrigger("Attack");

        // Step 1 — move halfway directly in world space
        FuturePosition = midPointWorld;
        moveTimer = 0f; // reset lerp timer
        yield return new WaitForSeconds(moveDuration);

        // Step 2 — deal damage
        int dmg = CalculateDamage(characterType, CharPosition, target.CharPosition, RolledDice);
        target.TakeDamage(dmg);

        yield return new WaitForSeconds(0.25f);

        // Step 3 — return or move onto kill spot
        if (target.Health > 0)
            MoveToSpace(originalSpace);
        else
            MoveToSpace(target.CurrentSpace);

        yield return new WaitForSeconds(moveDuration);

        // Reset facing direction
        ResetRotation();

        isDashAttacking = false;
    }



    private MoveSpaceScript GetClosestSpaceTo(Vector2 position, MoveSpaceScript[] spaces)
    {
        MoveSpaceScript closest = null;
        float minDist = float.MaxValue;

        foreach (var space in spaces)
        {
            float dist = Vector2.Distance(space.SquarePosition, position);
            if (dist < minDist && !space.IsObstacle)
            {
                minDist = dist;
                closest = space;
            }
        }

        return closest;
    }


    public int GetBaseDamage(CharacterType type)
    {
        switch (type)
        {
            case CharacterType.PlayerRook:
            case CharacterType.PlayerBishop:
            case CharacterType.PlayerQueen:
                return 6;
            case CharacterType.PlayerKnight:
                return 2;
            case CharacterType.PlayerPawn:
                return 1;
            case CharacterType.PlayerKing:
                return 3;
            default:
                return 0;
        }
    }

    private void RotateToward(Transform target)
    {
        if (rotateRoutine != null)
            StopCoroutine(rotateRoutine);

        rotateRoutine = StartCoroutine(RotateRoutine(target));
    }

    private IEnumerator RotateRoutine(Transform target)
    {
        while (true)
        {
            Vector3 dir = target.position - transform.position;
            dir.y = 0;

            if (dir.sqrMagnitude < 0.001f)
                yield break;

            Quaternion targetRot = Quaternion.LookRotation(dir);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, targetRot, rotateSpeed * Time.deltaTime);

            // Stop when close enough
            if (Quaternion.Angle(transform.rotation, targetRot) < 1f)
            {
                transform.rotation = targetRot;
                yield break;
            }

            yield return null;
        }
    }


    private void ResetRotation()
    {
        if (rotateRoutine != null)
            StopCoroutine(rotateRoutine);

        rotateRoutine = StartCoroutine(RotateBackRoutine());
    }

    private IEnumerator RotateBackRoutine()
    {
        while (true)
        {
            transform.rotation = Quaternion.RotateTowards(transform.rotation, baseRotation, rotateSpeed * Time.deltaTime);

            if (Quaternion.Angle(transform.rotation, baseRotation) < 1f)
            {
                transform.rotation = baseRotation;
                yield break;
            }

            yield return null;
        }
    }

}
