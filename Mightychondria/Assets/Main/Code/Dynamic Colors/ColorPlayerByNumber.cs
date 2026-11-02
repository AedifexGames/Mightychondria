using Agents.Input;
using UnityEngine;
using UnityEngine.SceneManagement;
using static UnityEngine.GraphicsBuffer;

public class ColorPlayerByNumber : MonoBehaviour
{
    [SerializeField] ColorByNumberSO color;
    [SerializeField] PlayerInputProvider source;
    
    private void Start()
    {
        UpdateColor();
    }

    public void UpdateColor(Scene s, LoadSceneMode l)
    {
        UpdateColor();
    }

    public void UpdateColor()
    {
        print("Updating Color");
        if (source == null) return;
        if (source.GetReceipient(1) == null) return;
        Renderer target = source.GetReceipient(1).GetComponent<Renderer>();
        if (target == null) return;
        target.material.color = color.GetColor(source.playerIndex);
    }
}
