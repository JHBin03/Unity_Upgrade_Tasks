using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Camera))]
public sealed class DungeonRush : MonoBehaviour
{
    [SerializeField] private Texture2D playerSpriteSheet;
    [SerializeField] private Texture2D forestGroundAtlas;
    [SerializeField] private Texture2D forestPropAtlas;
    [SerializeField] private DungeonRushSword startingSword;
    [SerializeField] private DungeonRushAttackArt playerAttackArt;

    private readonly DungeonRushRun run = new();
    private DungeonRushWorldView worldView;
    private Camera gameCamera;

    private void OnEnable()
    {
        if (run.Wave == 0)
            run.Restart();
        gameCamera = GetComponent<Camera>();
        if (run.EquippedSword != startingSword)
            run.EquipSword(startingSword);
        worldView = new DungeonRushWorldView(gameCamera, playerSpriteSheet,
            forestGroundAtlas, forestPropAtlas, startingSword, playerAttackArt);
        worldView.Draw(run);
    }

    private void Update()
    {
        Keyboard keyboard = Keyboard.current;
        if (run.IsFinished)
        {
            if (keyboard != null && keyboard.rKey.wasPressedThisFrame)
                run.Restart();
            run.Step(Vector2.zero, Vector2.zero, false, false, false, Time.deltaTime);
            return;
        }

        Vector2 movement = Vector2.zero;
        if (keyboard != null)
        {
            if (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed) movement.x--;
            if (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed) movement.x++;
            if (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed) movement.y++;
            if (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed) movement.y--;
        }

        Mouse mouse = Mouse.current;
        bool attackPressed = mouse != null && mouse.leftButton.wasPressedThisFrame;
        bool attackHeld = mouse != null && mouse.leftButton.isPressed;
        bool rolling = keyboard != null && keyboard.spaceKey.wasPressedThisFrame;
        Vector2 aimPoint = mouse == null
            ? run.PlayerPosition + DungeonRushCombat.OriginOffset + run.Combat.Aim
            : (Vector2)gameCamera.ScreenToWorldPoint(mouse.position.ReadValue());
        run.Step(movement, aimPoint, attackPressed, attackHeld, rolling, Time.deltaTime);
        if (run.Combat.IsSwingSoundDue)
            worldView.PlaySwing(run.EquippedSword.SwingSound);
    }

    private void LateUpdate()
    {
        worldView.Draw(run);
    }

    private void OnDisable()
    {
        worldView?.Dispose();
        worldView = null;
    }

    private void OnGUI()
    {
        if (worldView == null)
            return;

        const float width = DungeonRushWorldView.ViewWidth;
        const float height = DungeonRushWorldView.ViewHeight;
        float scale = DungeonRushWorldView.GetScreenScale();
        Vector3 offset = new((Screen.width - width * scale) / 2f,
            (Screen.height - height * scale) / 2f, 0f);
        Matrix4x4 previous = GUI.matrix;
        GUI.matrix = Matrix4x4.TRS(offset, Quaternion.identity, new Vector3(scale, scale, 1f));
        GUI.BeginGroup(new Rect(0f, 0f, width, height));

        GUI.Box(new Rect(16f, 12f, 350f, 34f),
            $"HP {run.Health}/{run.MaxHealth}     Lv. {run.Level}     XP {run.Experience}/{DungeonRushRun.ExperiencePerLevel}");
        GUI.Box(new Rect(576f, 12f, 208f, 34f),
            $"Wave {run.Wave}/{DungeonRushRun.LastWave}     Enemies {run.Enemies.Count}");
        GUI.Box(new Rect(16f, 414f, 495f, 24f), "Move: WASD / Arrows     Aim: Mouse     Swing: LMB     Roll: Space");
        if (run.EquippedSword != null)
            GUI.Box(new Rect(624f, 414f, 160f, 24f), run.EquippedSword.ItemName);

        if (run.IsFinished)
        {
            Color previousColor = GUI.color;
            GUI.color = new Color32(14, 16, 20, 255);
            GUI.DrawTexture(new Rect(265f, 160f, 270f, 130f), Texture2D.whiteTexture);
            GUI.color = previousColor;
            GUI.Box(new Rect(277f, 173f, 246f, 34f), run.Cleared ? "Dungeon Cleared" : "Game Over");
            if (GUI.Button(new Rect(310f, 225f, 180f, 42f), "Restart (R)"))
                run.Restart();
        }

        GUI.EndGroup();
        GUI.matrix = previous;
    }
}
