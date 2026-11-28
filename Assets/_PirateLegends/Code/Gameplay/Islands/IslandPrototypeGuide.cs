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
            if (title == null)
            {
                title = new GUIStyle(GUI.skin.label) { fontSize = 21, fontStyle = FontStyle.Bold };
                title.normal.textColor = new Color(1f,.93f,.76f);
                controls = new GUIStyle(GUI.skin.label) { fontSize = 13 };
                controls.normal.textColor = new Color(.86f,.93f,.96f);
            }
            GUI.Box(new Rect(18,18,440,weather ? 137 : ship ? 114 : 91), GUIContent.none);
            GUI.Label(new Rect(32,25,410,29), CurrentZoneTitle(), title);
            bool steering = ship && ship.IsSteering;
            string movement = steering ? "W/S · Avance y reversa   A/D · Girar   Clic Der · Mirar   Espacio · Frenar"
                : motor.IsSwimming ? "WASD · Nadar"
                : "WASD · Mover   Shift · Correr   Espacio · Saltar";
            GUI.Label(new Rect(32,55,420,23), movement, controls);
            if (weather)
            {
                string state = weather.WeatherLabel;
                GUI.Label(new Rect(32,121,420,23), $"{state}   ·   F6 Cambiar clima", controls);
            }
            if (ship)
            {
                string prompt = steering ? $"E · Soltar timón   |   {Mathf.Abs(ship.Speed):0.0} m/s"
                    : ship.CanTakeHelm ? "E · Tomar el timón"
                    : ship.CanUseCabinDoors ? (ship.CabinDoorsOpen ? "E · Cerrar las puertas" : "E · Abrir las puertas")
                    : ship.CanBoard ? "E · Embarcar"
                    : ship.CanDisembark ? "E · Desembarcar"
                    : motor.RidingShip == ship ? "Acércate al timón o a las puertas de la cabina"
                    : "Ve al final del muelle para embarcar con E";
                GUI.Label(new Rect(32,99,420,23), prompt, controls);
            }
            GUI.Label(new Rect(32,77,420,23), $"Ratón · Cámara   {abilityControls}   Esc · Personaje", controls);
        }
    }
}
