using UnityEngine;

[CreateAssetMenu(fileName = "New Powerup", menuName = "Scriptable Objects/Powerup")]
public class PowerupSO : ScriptableObject
{
    [SerializeField] private string powerupScriptName;

    public System.Type powerupType => string.IsNullOrEmpty(powerupScriptName)
        ? null
        : System.Type.GetType(powerupScriptName);

    public Color color;
}