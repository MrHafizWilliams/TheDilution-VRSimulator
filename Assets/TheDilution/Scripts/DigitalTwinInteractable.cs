using UnityEngine;

namespace TheDilution
{
    /// <summary>
    /// Marks a 3D machine component (Emergency Stop button, Tray Slot 1..6, Tower Light)
    /// as clickable inside the Digital Twin viewport.
    /// </summary>
    public class DigitalTwinInteractable : MonoBehaviour
    {
        [Tooltip("Action identifier dispatched to the Dashboard bridge, e.g. 'estop', 'slot:1', 'tower_cycle'.")]
        public string actionId;
    }
}
