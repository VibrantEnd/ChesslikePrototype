using System.Linq;
using UnityEngine;
using System.Collections;
using static CharacterTypeScript;

public class PlayerCharacter : BaseCharacter
{
    public Camera MainCamera;

    protected override void Awake()
    {
        base.Awake();
        MainCamera = Camera.main;
    }

    protected override void Update()
    {
        base.Update();

        if (isDashAttacking) return;

        if (Input.GetMouseButtonDown(0))
        {
            Ray ray = MainCamera.ScreenPointToRay(Input.mousePosition);
            if (Physics.Raycast(ray, out RaycastHit hit))
            {
                var space = hit.collider?.GetComponent<MoveSpaceScript>();
                if (space != null)
                {
                    if (space.CanAttack)
                    {
                        var target = AllCharacters.FirstOrDefault(c =>
                            c != this && c.CharPosition == space.SquarePosition);

                        if (target != null)
                        {
                            StartCoroutine(DashAttack(target));
                            MakeSpacesUnavailable();
                            TurnManager.Instance.PlayerActionTaken();
                            return;
                        }
                    }

                    if (space.IsAvailable)
                    {
                        MoveToSpace(space);
                        MakeSpacesUnavailable();
                        TurnManager.Instance.PlayerActionTaken();
                    }
                }
            }
        }

        if (Input.GetKeyDown(KeyCode.Space))
        {
            MakeSpacesUnavailable();
            SpaceCheck();
        }

        if (Input.GetKeyDown(KeyCode.G)) SetCharacterType(CharacterType.PlayerKing);
        if (Input.GetKeyDown(KeyCode.K)) SetCharacterType(CharacterType.PlayerKnight);
        if (Input.GetKeyDown(KeyCode.P)) SetCharacterType(CharacterType.PlayerPawn);
        if (Input.GetKeyDown(KeyCode.Q)) SetCharacterType(CharacterType.PlayerQueen);
        if (Input.GetKeyDown(KeyCode.R)) SetCharacterType(CharacterType.PlayerRook);
        if (Input.GetKeyDown(KeyCode.B)) SetCharacterType(CharacterType.PlayerBishop);
    }

    public void SetCharacterType(CharacterType newType)
    {
        MakeSpacesUnavailable();
        characterType = newType;
        SpaceCheck();
    }

    public void SpaceCheck()
    {
        MoveSpaceScript[] spaces = Object.FindObjectsByType<MoveSpaceScript>(FindObjectsSortMode.None);
        allMovements.Clear();

        Vector2[] moveType = GetMovementPattern();
        bool isLinear = characterType.ToString().Contains("Rook") ||
                        characterType.ToString().Contains("Bishop") ||
                        characterType.ToString().Contains("Queen");

        foreach (Vector2 dir in moveType)
        {
            if (isLinear)
            {
                for (int i = 1; i <= RolledDice; i++)
                {
                    Vector2 step = dir * i;
                    Vector2 targetPos = CharPosition + step;
                    MoveSpaceScript space = GetSpaceAtPosition(spaces, targetPos);
                    if (space == null || space.IsObstacle) break;
                    allMovements.Add(step);
                }
            }
            else
            {
                Vector2 targetPos = CharPosition + dir;
                MoveSpaceScript space = GetSpaceAtPosition(spaces, targetPos);
                if (space != null && !space.IsObstacle)
                {
                    allMovements.Add(dir);
                }
            }
        }

        //  Mark movement tiles green
        foreach (Vector2 offset in allMovements)
        {
            Vector2 targetPos = CharPosition + offset;
            MoveSpaceScript space = GetSpaceAtPosition(spaces, targetPos);
            if (space == null || space.IsObstacle) continue;

            bool enemyOnTile = AllCharacters.Any(c =>
                c != this &&
                c.characterType.ToString().Contains("Enemy") &&
                c.CharPosition == targetPos);

            if (!enemyOnTile)
            {
                space.MarkAsAvailable();
            }
        }

        Vector2[] attackPattern = GetAttackOffsets().ToArray();
        bool isLinearAttack = characterType.ToString().Contains("Rook") ||
                              characterType.ToString().Contains("Bishop") ||
                              characterType.ToString().Contains("Queen");

        foreach (Vector2 dir in attackPattern)
        {
            if (isLinearAttack)
            {
                for (int i = 1; i <= RolledDice; i++)
                {
                    Vector2 step = dir * i;
                    Vector2 targetPos = CharPosition + step;
                    MoveSpaceScript space = GetSpaceAtPosition(spaces, targetPos);
                    if (space == null || space.IsObstacle) break;

                    var target = AllCharacters.FirstOrDefault(c =>
                        c != this &&
                        c.characterType.ToString().Contains("Enemy") &&
                        c.CharPosition == targetPos);

                    if (target != null)
                    {
                        space.MarkAsAttackable();
                        break; // Stop after first enemy in this direction
                    }
                }
            }
            else
            {
                Vector2 targetPos = CharPosition + dir;
                MoveSpaceScript space = GetSpaceAtPosition(spaces, targetPos);
                if (space == null || space.IsObstacle) continue;

                var target = AllCharacters.FirstOrDefault(c =>
                    c != this &&
                    c.characterType.ToString().Contains("Enemy") &&
                    c.CharPosition == targetPos);

                if (target != null)
                {
                    space.MarkAsAttackable();
                }
            }
        }

    }


}
