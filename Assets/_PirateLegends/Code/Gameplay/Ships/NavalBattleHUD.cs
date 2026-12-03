using UnityEngine;
using UnityEngine.InputSystem;
using PirateLegends.Player;

namespace PirateLegends.Ships
{
    /// <summary>
    /// Clean Naval Battle HUD & Wave Respawner for SCN_NavalBattle_Test.unity.
    /// Shows La Desobediente hull integrity, active breaches, enemy warship HP bar,
    /// contextual [E] prompts (Helm, Cannons, Repair), and [R] to spawn a new enemy warship!
    /// </summary>
    public sealed class NavalBattleHUD : MonoBehaviour
    {
        [SerializeField] private ShipHealth playerShip;
        [SerializeField] private PirateShipHelm playerHelm;
        [SerializeField] private GameObject enemyShipPrefab;
        [SerializeField] private GameObject cannonballPrefab;

        private ShipHealth activeEnemy;
        private int shipsSunkCount;
        private GUIStyle titleStyle, labelStyle, promptStyle;

        public void Configure(ShipHealth pShip, PirateShipHelm pHelm, GameObject enemyPrefab, GameObject ballPrefab, ShipHealth initialEnemy)
        {
            playerShip = pShip;
            playerHelm = pHelm;
            enemyShipPrefab = enemyPrefab;
            cannonballPrefab = ballPrefab;
            BindEnemy(initialEnemy);
        }

        private void Start()
        {
            if (!activeEnemy)
            {
                foreach (var sh in FindObjectsByType<ShipHealth>())
                    if (!sh.IsPlayerShip) { BindEnemy(sh); break; }
            }
        }

        private void BindEnemy(ShipHealth enemy)
        {
            activeEnemy = enemy;
            if (activeEnemy) activeEnemy.OnShipSunk += HandleEnemySunk;
        }

        private void HandleEnemySunk(ShipHealth sunk)
        {
            shipsSunkCount++;
            Invoke(nameof(SpawnNewEnemyWarship), 5.5f);
        }

        private void Update()
        {
            if (Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame && (!activeEnemy || !activeEnemy.IsAlive))
                SpawnNewEnemyWarship();
        }

        private void SpawnNewEnemyWarship()
        {
            if (!enemyShipPrefab || !playerShip) return;
            float ang = Random.Range(0f, Mathf.PI * 2f);
            Vector3 spawnPos = playerShip.transform.position + new Vector3(Mathf.Cos(ang) * 115f, 0f, Mathf.Sin(ang) * 115f);
            spawnPos.y = playerShip.transform.position.y;
            var go = Instantiate(enemyShipPrefab, spawnPos, Quaternion.LookRotation(playerShip.transform.position - spawnPos));
            go.name = $"Galeon_CoronaNegra_{shipsSunkCount + 1}";
            var ai = go.GetComponent<EnemyShipAI>();
            if (ai) ai.Configure(playerShip.transform, cannonballPrefab);
            BindEnemy(go.GetComponent<ShipHealth>());
        }

        private void EnsureStyles()
        {
            if (titleStyle != null) return;
            titleStyle = new GUIStyle(GUI.skin.label) { fontSize = 15, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            titleStyle.normal.textColor = new Color(1f, 0.92f, 0.68f);
            labelStyle = new GUIStyle(GUI.skin.label) { fontSize = 13, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleLeft };
            labelStyle.normal.textColor = Color.white;
            promptStyle = new GUIStyle(GUI.skin.label) { fontSize = 14, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            promptStyle.normal.textColor = new Color(1f, 0.94f, 0.70f);
        }

        private void OnGUI()
        {
            EnsureStyles();

            // 1. TOP-CENTER: Enemy Corona Negra Warship HP Bar
            float topW = 460f;
            float topX = (Screen.width - topW) * 0.5f;
            GUI.color = new Color(0.05f, 0.06f, 0.10f, 0.86f);
            GUI.DrawTexture(new Rect(topX, 16f, topW, 66f), Texture2D.whiteTexture);
            GUI.color = Color.white;

            if (activeEnemy && activeEnemy.IsAlive)
            {
                GUI.Label(new Rect(topX, 18f, topW, 24f), $"GALEÓN CORONA NEGRA  ·  {activeEnemy.CurrentHull:0} / {activeEnemy.MaxHull:0}", titleStyle);
                float epct = Mathf.Clamp01(activeEnemy.CurrentHull / Mathf.Max(1f, activeEnemy.MaxHull));
                GUI.color = new Color(0.12f, 0.06f, 0.06f, 0.95f);
                GUI.DrawTexture(new Rect(topX + 24f, 46f, topW - 48f, 16f), Texture2D.whiteTexture);
                GUI.color = new Color(0.88f, 0.18f, 0.16f, 1f);
                GUI.DrawTexture(new Rect(topX + 26f, 48f, (topW - 52f) * epct, 12f), Texture2D.whiteTexture);
                GUI.color = Color.white;
            }
            else
            {
                GUI.Label(new Rect(topX, 24f, topW, 38f), $"¡VICTORIA NAVAL! Barcos hundidos: {shipsSunkCount}  ·  Próximo galeón en camino [R]", titleStyle);
            }

            // 2. TOP-LEFT: La Desobediente Hull Integrity + Naval Resources
            if (playerShip)
            {
                GUI.color = new Color(0.05f, 0.07f, 0.11f, 0.86f);
                GUI.DrawTexture(new Rect(20f, 16f, 340f, 94f), Texture2D.whiteTexture);
                GUI.color = Color.white;
                GUI.Label(new Rect(32f, 20f, 316f, 22f), $"LA DESOBEDIENTE  ·  CASCO {playerShip.CurrentHull:0}/{playerShip.MaxHull:0}", labelStyle);

                float ppct = Mathf.Clamp01(playerShip.CurrentHull / Mathf.Max(1f, playerShip.MaxHull));
                GUI.color = new Color(0.08f, 0.08f, 0.10f, 0.95f);
                GUI.DrawTexture(new Rect(32f, 45f, 316f, 16f), Texture2D.whiteTexture);
                GUI.color = ppct > 0.35f ? new Color(0.24f, 0.78f, 0.44f) : new Color(0.95f, 0.25f, 0.18f);
                GUI.DrawTexture(new Rect(34f, 47f, 312f * ppct, 12f), Texture2D.whiteTexture);
                GUI.color = Color.white;

                int br = playerShip.ActiveBreachCount;
                string status = br > 0
                    ? $"¡{br} BRECHA(S)! Acércate y pulsa [E] para reparar"
                    : $"ORO {ShipHealth.PlayerGold}  ·  MAT {ShipHealth.PlayerMaterials}  ·  CHISPAS {ShipHealth.PlayerSparks}";
                GUI.color = br > 0 ? new Color(1f, 0.55f, 0.28f) : new Color(0.95f, 0.85f, 0.52f);
                GUI.Label(new Rect(32f, 68f, 320f, 24f), status, labelStyle);
                GUI.color = Color.white;
            }

            // 3. BOTTOM-CENTER: Contextual Naval Controls Prompt
            string prompt = GetContextualPrompt();
            if (!string.IsNullOrEmpty(prompt))
            {
                float pw = 660f;
                float px = (Screen.width - pw) * 0.5f;
                float py = Screen.height - 56f;
                GUI.color = new Color(0.04f, 0.06f, 0.10f, 0.84f);
                GUI.DrawTexture(new Rect(px, py, pw, 36f), Texture2D.whiteTexture);
                GUI.color = Color.white;
                GUI.Label(new Rect(px, py, pw, 36f), prompt, promptStyle);
            }
        }

        private string GetContextualPrompt()
        {
            var board = ShipBoardingSystem.Instance;
            if (board && board.IsGrappled)
            {
                if (board.IsPlayerOnEnemyShip)
                    return "A BORDO DEL GALEÓN ENEMIGO  ·  [B] Saltar de vuelta a La Desobediente  ·  [G] Volver y cortar garfios";
                if (playerHelm && playerHelm.IsSteering)
                    return "¡GARFIOS ENGANCHADOS!  ·  [E] Soltar timón para abordar con [B]  ·  [G] Cortar cuerdas";
                return "¡GARFIOS ENGANCHADOS!  ·  [B] Saltar a abordar el barco enemigo  ·  [G] Cortar cuerdas";
            }

            if (ShipCannonStation.ActiveMannedCannon != null)
                return "CAÑÓN ACTIVO  ·  [Ratón] Apuntar arco  ·  [Clic Izq / Espacio] Disparar  ·  [E] Soltar cañón";

            string grappleHint = (board && board.CanThrowGrapples(out _, out float gDist))
                ? $"  ·  [G] LANZAR GARFIOS ({gDist:0}m)"
                : "";

            if (playerHelm && playerHelm.IsSteering)
                return $"TIMÓN  ·  [W/S/A/D] Navegar  ·  [Clic Izq] Babor  ·  [F] Estribor{grappleHint}  ·  [E] Soltar";

            var ph = PlayerHealth.Active;
            if (ph)
            {
                if (playerShip && playerShip.TryGetNearestActiveBreach(ph.transform.position, 4.2f, out _))
                    return "[E] Reparar brecha del casco (consume 1 Material)";
                if (playerHelm && playerHelm.CanTakeHelm)
                    return $"[E] Tomar el timón de La Desobediente{grappleHint}";
                foreach (var c in FindObjectsByType<ShipCannonStation>())
                    if ((c.transform.position - ph.transform.position).sqrMagnitude < 2.8f * 2.8f)
                        return $"[E] Usar cañón naval (apuntado manual){grappleHint}";
            }
            return $"En cubierta  ·  Acércate al Timón o a un Cañón y pulsa [E]{grappleHint}";
        }
    }
}
