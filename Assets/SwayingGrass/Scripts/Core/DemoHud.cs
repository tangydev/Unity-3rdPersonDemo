using UnityEngine;

namespace SwayingGrass
{
    /// <summary>Tiny on-screen help. Delete this object when you make a real UI.</summary>
    public class DemoHud : MonoBehaviour
    {
        void OnGUI()
        {
            var cycle = DayNightCycle.Instance;
            string time = cycle != null ? cycle.ClockText : "--:--";
            GUI.Box(new Rect(10, 10, 330, 66), "");
            GUI.Label(new Rect(20, 14, 320, 20), "WASD move   Shift run   Space jump");
            GUI.Label(new Rect(20, 32, 320, 20), "Click to capture mouse, Esc to release, scroll zoom");
            GUI.Label(new Rect(20, 50, 320, 20), "Hold T to speed up time      " + time);
        }
    }
}
