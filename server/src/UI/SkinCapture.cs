using UnityEngine;

namespace KRPC.UI
{
    /// <summary>
    /// Reads the skin in its first <c>OnGUI</c>, the one place Unity gives it out.
    /// </summary>
    sealed class SkinCapture : MonoBehaviour
    {
        public void OnGUI ()
        {
            if (Skin.DefaultSkin != null)
                enabled = false;
        }
    }
}
