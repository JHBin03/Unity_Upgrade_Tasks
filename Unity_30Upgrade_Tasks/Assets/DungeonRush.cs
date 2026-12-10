using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Camera))]
public sealed partial class DungeonRush : MonoBehaviour
{
    [SerializeField] private Texture2D playerSpriteSheet;
    [SerializeField] private Texture2D forestGroundAtlas;
    [SerializeField] private Texture2D forestPropAtlas;
    [SerializeField] private DungeonRushSword startingSword;
    [SerializeField] private DungeonRushAttackArt playerAttackArt;

    private readonly DungeonRushRun run = new();
    private DungeonRushWorldView worldView;
    private Camera gameCamera;
    private GUISkin koreanSkin;
    private Font koreanFont;
    private DungeonRushSword trialSpear;
    private DungeonRushSword trialHammer;

    private readonly System.Collections.Generic.List<DungeonRushSword> forgedWeapons = new();

    private bool persistenceReady;
    private DungeonRushAudio gameAudio;

    private void OnEnable()
    {
        if (!run.Initialized)
            run.Restart(true);
        gameCamera = GetComponent<Camera>();
        if (trialSpear == null) trialSpear = DungeonRushSword.CreateTrial(DungeonRushWeaponKind.Spear, startingSword != null ? startingSword.SwingSound : null);
        if (trialHammer == null) trialHammer = DungeonRushSword.CreateTrial(DungeonRushWeaponKind.Hammer, startingSword != null ? startingSword.SwingSound : null);
        if (run.EquippedSword == null)
            run.EquipSword(startingSword);
        run.AddWeapon(trialSpear);
        run.AddWeapon(trialHammer);
        if (forgedWeapons.Count == 0)
            foreach (var weapon in run.Weapons)
            {
                var forged = DungeonRushSword.CreateForged(weapon);
                forgedWeapons.Add(forged);
                run.RegisterShopWeapon(forged);
            }
        if (!persistenceReady)
        { run.EnablePersistence(System.IO.Path.Combine(Application.persistentDataPath, "dungeon-rush-progress.json")); persistenceReady = true; }
        run.ShowTitle(false);
        DungeonRushAudio.LoadVolumes();
        selectedWeapon = run.EquippedSword;
        worldView = new DungeonRushWorldView(gameCamera, playerSpriteSheet,
            forestGroundAtlas, forestPropAtlas, startingSword, playerAttackArt);
        worldView.Draw(run);
        gameAudio = new DungeonRushAudio();
    }

    private void Update()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard != null && keyboard.f1Key.wasPressedThisFrame &&
            (run.Menu == JourneyMenu.None || run.Menu == JourneyMenu.Info))
        { run.ToggleInfo(); suppressInventoryClick = true; return; }
        if (run.MenuOpen)
        {
            suppressInventoryClick = true;
            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame) run.BackFromMenu();
            return;
        }
        if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame &&
            !run.InventoryOpen && !run.JournalOpen && !run.DialogueOpen && !run.ServiceOpen)
        { run.OpenPause(); suppressInventoryClick = true; return; }
        if (run.EndingShown)
        {
            suppressInventoryClick = true;
            if (keyboard != null && keyboard.rKey.wasPressedThisFrame) run.RequestNewGame();
            return;
        }
        if (keyboard != null && keyboard.jKey.wasPressedThisFrame)
        {
            ToggleJournal();
            return;
        }
        if (run.JournalOpen)
        {
            suppressInventoryClick = true;
            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame) ToggleJournal();
            else if (keyboard != null && keyboard.iKey.wasPressedThisFrame) ToggleInventory();
            return;
        }
        if (run.DialogueOpen)
        {
            suppressInventoryClick = true;
            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame) run.CloseDialogue();
            else if (keyboard != null && keyboard.eKey.wasPressedThisFrame) run.AdvanceDialogue();
            return;
        }
        if (keyboard != null)
        {
            if (run.ServiceOpen && (keyboard.escapeKey.wasPressedThisFrame || keyboard.eKey.wasPressedThisFrame))
            {
                run.CloseService();
                suppressInventoryClick = true;
                return;
            }
            if (keyboard.iKey.wasPressedThisFrame || (run.InventoryOpen && keyboard.escapeKey.wasPressedThisFrame))
                ToggleInventory();
            if (keyboard.digit1Key.wasPressedThisFrame) SelectWeapon(startingSword);
            if (keyboard.digit2Key.wasPressedThisFrame) SelectWeapon(trialSpear);
            if (keyboard.digit3Key.wasPressedThisFrame) SelectWeapon(trialHammer);
        }
        if (run.InventoryOpen || run.ServiceOpen) return;
        if (keyboard != null && keyboard.gKey.wasPressedThisFrame)
        { routeGuideVisible = !routeGuideVisible; return; }
        if (keyboard != null && keyboard.eKey.wasPressedThisFrame && run.Interact())
        {
            suppressInventoryClick = true;
            return;
        }
        if (run.Health <= 0)
        {
            if (keyboard != null && keyboard.rKey.wasPressedThisFrame) { run.RetryFromSafety(); selectedWeapon = run.EquippedSword; }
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
        if (mouse == null || !mouse.leftButton.isPressed) suppressInventoryClick = false;
        bool attackPressed = !suppressInventoryClick && mouse != null && mouse.leftButton.wasPressedThisFrame;
        bool attackHeld = !suppressInventoryClick && mouse != null && mouse.leftButton.isPressed;
        bool rolling = keyboard != null && keyboard.spaceKey.wasPressedThisFrame;
        Vector2 aimPoint = mouse == null
            ? run.PlayerPosition + DungeonRushCombat.OriginOffset + run.Combat.Aim
            : (Vector2)gameCamera.ScreenToWorldPoint(mouse.position.ReadValue());
        run.Step(movement, aimPoint, attackPressed, attackHeld, rolling, Time.unscaledDeltaTime);
        if (run.HitFeedback.SoundDue)
            worldView.PlayHit(run.HitFeedback.FinisherSound);
        if (run.SwingSoundDue)
            worldView.PlaySwing(run.EquippedSword.SwingSound,
                run.Combat.IsHammer ? 0.65f : run.Combat.IsSpear ? 1.2f : 1f);
    }

    private void LateUpdate()
    {
        worldView.Draw(run);
        if (DungeonRushAudioCues.Suspended(run)) worldView.StopActionAudio();
        gameAudio?.Tick(run, Time.unscaledDeltaTime);
    }

    private void OnDisable()
    {
        gameAudio?.Dispose();
        gameAudio = null;
        worldView?.Dispose();
        worldView = null;
    }

    private void OnDestroy()
    {
        Destroy(koreanSkin);
        Destroy(koreanFont);
        Destroy(trialSpear);
        Destroy(trialHammer);
        foreach (var weapon in forgedWeapons) Destroy(weapon);
        forgedWeapons.Clear();
    }

    private void OnGUI()
    {
        if (worldView == null)
            return;

        if (koreanSkin == null)
        {
            koreanFont = Font.CreateDynamicFontFromOSFont(new[] { "Malgun Gothic", "Apple SD Gothic Neo", "Noto Sans CJK KR", "NanumGothic" }, 14);
            koreanFont.hideFlags = HideFlags.HideAndDontSave;
            koreanSkin = Instantiate(GUI.skin);
            koreanSkin.hideFlags = HideFlags.HideAndDontSave;
            koreanSkin.font = koreanFont;
            koreanSkin.label.fontSize = koreanSkin.box.fontSize = koreanSkin.button.fontSize = 13;
        }
        GUISkin previousSkin = GUI.skin;
        GUI.skin = koreanSkin;
        const float width = DungeonRushWorldView.ViewWidth;
        const float height = DungeonRushWorldView.ViewHeight;
        float scale = DungeonRushWorldView.GetScreenScale();
        Vector3 offset = new((Screen.width - width * scale) / 2f,
            (Screen.height - height * scale) / 2f, 0f);
        Matrix4x4 previous = GUI.matrix;
        GUI.matrix = Matrix4x4.TRS(offset, Quaternion.identity, new Vector3(scale, scale, 1f));
        GUI.BeginGroup(new Rect(0f, 0f, width, height));
        if (run.MenuOpen)
        {
            DrawMenus();
            GUI.EndGroup(); GUI.matrix = previous; GUI.skin = previousSkin;
            return;
        }

        DrawCompactHUD();
        DrawAreaHUD(offset, scale, width, height);
        if (!run.InCitadel && !run.InVillage && !run.InGrove && !run.InMine) foreach (var drop in run.Loot.Drops)
        {
            Vector3 screen = gameCamera.WorldToScreenPoint(drop.Position);
            Vector2 point = new((screen.x - offset.x) / scale, (Screen.height - screen.y - offset.y) / scale);
            if (Vector2.Distance(drop.Position, run.PlayerPosition) > 120 || screen.z <= 0f || point.x < 0 || point.x > width || point.y < 0 || point.y > height) continue;
            Color old = GUI.color;
            GUI.color = drop.Kind == DungeonRushLootKind.Gold ? new Color(1f, 0.82f, 0.2f)
                : drop.Kind == DungeonRushLootKind.Material ? new Color(0.65f, 0.85f, 1f) : new Color(1f, 0.4f, 0.5f);
            GUI.DrawTexture(new Rect(point.x - 5, point.y - 5, 10, 10), Texture2D.whiteTexture);
            GUI.color = old;
            GUI.Box(new Rect(point.x - 59, point.y - 26 - (int)drop.Kind * 42, 118, 22), drop.Label);
        }
        for (int i = 0; i < Mathf.Min(2, run.Loot.Notices.Count); i++)
            GUI.Box(new Rect(568f, 382f - i * 25f, 216f, 24f), run.Loot.Notices[i].Text);
        if (!run.InCitadel && !run.InVillage && !run.InGrove && !run.InMine && run.Cleared)
            GUI.Label(new Rect(220, 60, 400, 24), "주변 몬스터 처치 완료 · 잠시 뒤 다시 나타납니다");

        if (run.InventoryOpen) DrawInventory();
        if (run.ServiceOpen) DrawService();
        if (run.DialogueOpen) DrawDialogue();
        if (run.JournalOpen) DrawJournal();

        if (!run.InventoryOpen && run.Health <= 0)
        {
            Color previousColor = GUI.color;
            GUI.color = new Color32(14, 16, 20, 255);
            GUI.DrawTexture(new Rect(265f, 160f, 270f, 130f), Texture2D.whiteTexture);
            GUI.color = previousColor;
            GUI.Box(new Rect(277f, 173f, 246f, 34f), run.Cleared ? "숲길 정리 완료" : "패배");
            if (GUI.Button(new Rect(310f, 225f, 180f, 42f), "안전 지점 재도전 (R)"))
                { run.RetryFromSafety(); selectedWeapon = run.EquippedSword; }
        }

        if (run.SaveStatus.Contains("저장 실패")) GUI.Label(new Rect(16, 346, 760, 24), run.SaveStatus);
        DrawCitadelHUD();
        GUI.EndGroup();
        GUI.matrix = previous;
        GUI.skin = previousSkin;
    }

    private void DrawExperienceHUD()
    {
        Color previousColor = GUI.color;
        GUI.color = new Color32(18, 26, 34, 255);
        GUI.DrawTexture(new Rect(16f, 380f, 370f, 26f), Texture2D.whiteTexture);
        GUI.color = new Color32(35, 125, 170, 255);
        GUI.DrawTexture(new Rect(18f, 382f, 366f * run.ExperienceProgress, 22f), Texture2D.whiteTexture);
        GUI.color = previousColor;
        GUI.Box(new Rect(16f, 380f, 370f, 26f), $"경험치 {run.Experience} / {run.ExperienceToNextLevel}   |   다음: 레벨 {run.Level + 1}");
        if (run.LevelUpNoticeRemaining > 0f)
            GUI.Box(new Rect(398f, 104f, 386f, 50f), run.LevelUpNotice);
    }
}
