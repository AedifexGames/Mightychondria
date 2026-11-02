using TMPro;
using UnityEngine;

public class FPSDisplay : MonoBehaviour
{
    [SerializeField] TextMeshProUGUI text;
    private void FixedUpdate()
    {
        text.text = "FPS: " + (int)(1f / Time.unscaledDeltaTime);
    }
}
