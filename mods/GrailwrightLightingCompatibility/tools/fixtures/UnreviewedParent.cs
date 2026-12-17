using BepInEx;
using UnityEngine.SceneManagement;

namespace TGContactShadows
{
    [BepInPlugin("com.wessberg.tgcontactshadows", "Authored unknown fixture", "1.0.0")]
    public sealed class Plugin { }
    public sealed class ContactShadowManager
    {
        public int Last;
        public void Awake() { Scene scene = new Scene(); Last = scene.handle; }
        public void Update() { Scene scene = new Scene(); Last = scene.handle; }
    }
}
