using UnityEngine;
using UnityEngine.SceneManagement;

public class ColorPlayerByNumber : MonoBehaviour
{
    [SerializeField] ColorByNumberSO color;
    [SerializeField] PlayerManager source;

    public void UpdateColor(Scene s, LoadSceneMode l)
    {
        UpdateColor();
    }

    public void UpdateColor()
    {
        print("Updating Color");
        if (source == null) return;
        if (source.GetPlayerGameObject() == null) return;
        Renderer target = source.GetPlayerGameObject().GetComponent<Renderer>();
        if (target == null) return;
        target.material.color = color.GetColor(source.GetCellNumber());
    }

    public void SetSource(PlayerManager s)
    {
        source = s;
    }
}
