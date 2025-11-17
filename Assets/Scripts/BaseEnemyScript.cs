using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static CharacterTypeScript;

public class EnemyCharacter : BaseCharacter
{
    public int movementDepth = 1;        // Number of moves per turn (actions)
    public bool isRanged = false;
    public int minRange = 2;
    public int maxRange = 5;

    private MoveSpaceScript[] cachedSpaces;
    private bool _isTakingTurn = false; // guard flag

    protected override void Awake()
    {
        base.Awake();
    }

    protected override void Start()
    {
        base.Start();
        TurnManager.Instance.Enemies.Add(this);

        // Cache grid spaces once instead of finding them every turn
        cachedSpaces = Object.FindObjectsByType<MoveSpaceScript>(FindObjectsSortMode.None);
    }

    protected override void Update()
    {
        base.Update();
    }

    public void TakeTurn()
    {
        if (_isTakingTurn) return; // prevent multiple starts in the same turn
        StartCoroutine(TryAttackOrMove());
    }

    public IEnumerator TryAttackOrMove()
    {
        if (_isTakingTurn) yield break;
        _isTakingTurn = true;

        positionCache.Clear();

        yield return new WaitForSeconds(0.2f);

        MakeSpacesUnavailable();

        MoveSpaceScript[] spaces = cachedSpaces;
        BaseCharacter player = FindPlayerCharacter();
        if (player == null) { _isTakingTurn = false; yield break; }

        // --- ATTACK OR MOVE RULE ---
        // Attack only if possible from starting position
        if (CanAttackPlayer(CharPosition, player.CharPosition))
        {
            yield return StartCoroutine(DashAttack(player));
            _isTakingTurn = false;
            yield break;
        }

        // Otherwise, MOVE ONLY (no attacking after movement)
        Vector2 currentPos = CharPosition;
        for (int moveAction = 0; moveAction < movementDepth; moveAction++)
        {
            Vector2 bestOffset = Vector2.zero;
            float bestScore = float.MaxValue;

            // Generate offsets based on piece type
            List<Vector2> offsets = GenerateReachableOffsets(GetMovementPattern());

            foreach (Vector2 offset in offsets)
            {
                Vector2 newPos = currentPos + offset;
                MoveSpaceScript space = GetSpaceAtPosition(spaces, newPos);
                if (space == null || space.IsObstacle || IsSpaceOccupied(newPos))
                    continue;

                float score = EvaluatePositionWithLookaheadCached(newPos, player.CharPosition, spaces, movementDepth - moveAction - 1);

                if (isRanged)
                {
                    float dist = Vector2.Distance(newPos, player.CharPosition);
                    if (dist < minRange) score += (minRange - dist) * 50f;
                    else if (dist > maxRange) score += (dist - maxRange) * 10f;
                }

                if (score < bestScore)
                {
                    bestScore = score;
                    bestOffset = offset;
                }
            }

            if (bestScore == float.MaxValue)
                break;

            Vector2 finalTarget = currentPos + bestOffset;
            MoveSpaceScript finalSpace = GetSpaceAtPosition(spaces, finalTarget);
            if (finalSpace != null)
            {
                MoveToSpace(finalSpace);

                while (Vector3.Distance(transform.position, FuturePosition) > 0.01f)
                    yield return null;

                currentPos = finalTarget;
            }
        }

        // End turn without attacking
        _isTakingTurn = false;
    }

    // Struct-based cache key to avoid collisions
    private struct PositionKey
    {
        public Vector2 pos;
        public int depth;
        public PositionKey(Vector2 p, int d) { pos = p; depth = d; }
    }

    private Dictionary<PositionKey, float> positionCache = new Dictionary<PositionKey, float>();

    private float EvaluatePositionWithLookaheadCached(Vector2 fromPos, Vector2 playerPos, MoveSpaceScript[] spaces, int depth)
    {
        PositionKey key = new PositionKey(fromPos, depth);
        if (positionCache.TryGetValue(key, out float cachedScore))
            return cachedScore;

        if (CanAttackPlayer(fromPos, playerPos))
        {
            positionCache[key] = 0f;
            return 0f;
        }

        if (depth <= 0)
        {
            float dist = Mathf.Abs(fromPos.x - playerPos.x) + Mathf.Abs(fromPos.y - playerPos.y);
            positionCache[key] = dist;
            return dist;
        }

        float bestScore = float.MaxValue;
        List<Vector2> offsets = GenerateReachableOffsets(GetMovementPattern());

        foreach (Vector2 offset in offsets)
        {
            Vector2 newPos = fromPos + offset;
            MoveSpaceScript space = GetSpaceAtPosition(spaces, newPos);
            if (space == null || space.IsObstacle || IsSpaceOccupied(newPos))
                continue;

            float score = EvaluatePositionWithLookaheadCached(newPos, playerPos, spaces, depth - 1);
            if (score < bestScore) bestScore = score;
        }

        positionCache[key] = bestScore;
        return bestScore;
    }

    private bool IsSpaceOccupied(Vector2 position)
    {
        foreach (var enemy in TurnManager.Instance.Enemies)
            if (enemy != this && enemy.CharPosition == position)
                return true;

        foreach (var character in BaseCharacter.AllCharacters)
            if (character != this && character.characterType.ToString().Contains("Player") && character.CharPosition == position)
                return true;

        return false;
    }

    public override int CalculateDamage(CharacterType type, Vector2 attackerPos, Vector2 targetPos, int range)
    {
        return 1;
    }

    public bool CanAttackPlayer(Vector2 fromPosition, Vector2 playerPos)
    {
        var attackOffsets = GetAttackOffsets();
        foreach (Vector2 offset in attackOffsets)
            if (Vector2.Distance(fromPosition + offset, playerPos) < 0.1f)
                return true;

        return false;
    }

    private BaseCharacter FindPlayerCharacter()
    {
        foreach (var character in AllCharacters)
            if (character != this && character.characterType.ToString().Contains("Player"))
                return character;
        return null;
    }

    // --- NEW: Infinite range offsets for rook/bishop/queen ---
    private List<Vector2> GenerateReachableOffsets(Vector2[] directions)
    {
        List<Vector2> offsets = new List<Vector2>();

        foreach (var dir in directions)
        {
            if (characterType == CharacterType.EnemyRook ||
                characterType == CharacterType.EnemyBishop ||
                characterType == CharacterType.EnemyQueen ||
                characterType == CharacterType.PlayerRook ||
                characterType == CharacterType.PlayerBishop ||
                characterType == CharacterType.PlayerQueen)
            {
                // expand infinitely along direction
                for (int i = 1; i < 100; i++) // cap at 100 tiles
                    offsets.Add(dir * i);
            }
            else
            {
                // one-step offsets (pawn/king) or fixed jumps (knight)
                offsets.Add(dir);
            }
        }

        return offsets;
    }
}
