using UnityEngine;
using PirateLegends.Player;
using PirateLegends.Ships;
namespace PirateLegends.World
{
    public sealed class IslandPrototypeGuide : MonoBehaviour
    {
        [SerializeField] private Vector3 safePosition;
        [SerializeField] private Terrain island;
        [SerializeField] private Terrain[] islands;
        [SerializeField] private PirateShipHelm ship;
        [SerializeField] private OceanWeather weather;
        private PlayerLocomotion motor;
        private GUIStyle title, controls;
        private string abilityControls = "1 · Fuego";
        public void Configure(Vector3 spawn, Terrain terrain, PirateShipHelm helm, OceanWeather climate, string abilityKeys)
        {
            safePosition = spawn; island = terrain; ship = helm; weather = climate; abilityControls = abilityKeys;
            if (islands == null || islands.Length == 0) islands = FindObjectsByType<Terrain>();
            motor = GetComponent<PlayerLocomotion>(); motor.Water = weather;
        }
        private void Awake()
        {
            motor = GetComponent<PlayerLocomotion>();
            motor.Water = weather;
            if (islands == null || islands.Length == 0) islands = FindObjectsByType<Terrain>();
        }
        private string CurrentZoneTitle()
        {
            Vector3 p = transform.position;
            Terrain nearest = island;
            float bestDist = float.PositiveInfinity;
            if (islands != null)
            {
                for (int i = 0; i < islands.Length; i++)
                {
                    var t = islands[i];
                    if (!t || !t.terrainData) continue;
                    Vector3 center = t.transform.position + new Vector3(t.terrainData.size.x * .5f, 0f, t.terrainData.size.z * .5f);
                    float d = Vector2.Distance(new Vector2(p.x, p.z), new Vector2(center.x, center.z));
                    if (d < bestDist) { bestDist = d; nearest = t; }
                }
            }
            float maxRadius = nearest && nearest.terrainData ? Mathf.Max(220f, nearest.terrainData.size.x * .56f) : 220f;
            if (!nearest || bestDist > maxRadius) return "MAR DEL ARCHIPIÉLAGO";
            string n = nearest.name;
            if (n.Contains("Forjafuego")) return "ISLA FORJAFUEGO";
            if (n.Contains("Tormentaria")) return "ISLA TORMENTARIA";
            if (n.Contains("Escarcha")) return "ISLA ESCARCHA";
            if (n.Contains("CoronaNegra")) return "ISLA DE LA CORONA NEGRA";
            return "ISLA DEL NÁUFRAGO · BAHÍA DEL ALBA";
        }
private void Update()
        {
            Vector3 p = transform.position;
            if (weather)
            {
                if (p.y < -5f && !weather.TryGetSurface(p, out _)) motor.TransferTo(safePosition);
                return;
            }

            bool belowShore = p.y < .15f && (island == null || island.SampleHeight(p) + island.transform.position.y < -.35f);
            if (belowShore || p.y < -5f) motor.TransferTo(safePosition);
        }
        private void OnGUI()
        {
            // Removed old bulky prototype help box — show ONLY a clean contextual [E] prompt when near an interactable!
            if (!ship) return;
            bool steering = ship.IsSteering;
            string prompt = null;
            if (steering)
                prompt = $"[E] Soltar timón  ·  {Mathf.Abs(ship.Speed):0.0} m/s  ·  [W/S] Velas  [A/D] Timón  [ESPACIO] Ancla";
            else if (ship.IsNearWheel && ship.IsHelmBlockedByRemote)
                prompt = $"Timón ocupado por {(string.IsNullOrEmpty(ship.RemoteDriverName) ? "otro pirata" : ship.RemoteDriverName)}";
            else if (ship.CanTakeHelm)
                prompt = "[E] Tomar el timón de La Desobediente";
            else if (ship.CanUseCabinDoors)
                prompt = ship.CabinDoorsOpen ? "[E] Cerrar puertas de la cabina" : "[E] Abrir puertas de la cabina";
            else if (ship.CanBoard)
                prompt = "[E] Abordar La Desobediente";
            else if (ship.CanDisembark)
                prompt = "[E] Desembarcar al muelle";

            if (string.IsNullOrEmpty(prompt)) return;

            if (controls == null)
            {
                controls = new GUIStyle(GUI.skin.label) { fontSize = 14, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
                controls.normal.textColor = new Color(1f, 0.94f, 0.76f);
            }
            float w = 480f, h = 36f;
            float x = (Screen.width - w) * 0.5f;
            float y = Screen.height - 152f;
            var prev = GUI.color;
            GUI.color = new Color(0.05f, 0.08f, 0.13f, 0.84f);
            GUI.DrawTexture(new Rect(x, y, w, h), Texture2D.whiteTexture);
            GUI.color = new Color(0.88f, 0.72f, 0.36f, 0.85f);
            GUI.DrawTexture(new Rect(x, y + h - 2f, w, 2f), Texture2D.whiteTexture);
            GUI.color = Color.white;
            GUI.Label(new Rect(x + 10f, y + 2f, w - 20f, h - 4f), prompt, controls);
            GUI.color = prev;
        }
    }
}
