using UnityEngine;

[CreateAssetMenu(fileName = "Game Settings", menuName = "Scriptable Objects/Game Settings")]
public class SettingsSO : ScriptableObject
{
    [SerializeField, Range(0f, 1f)] private float _masterVolume = 1.0f; //0 to 1.0
    [SerializeField, Range(0f, 1f)] private float _musicVolume  = 1.0f; //0 to 1.0
    [SerializeField, Range(0f, 1f)] private float _sfxVolume    = 1.0f; //0 to 1.0

    public float MasterVolume { get { return _masterVolume; } }
    public float MusicVolume { get { return _musicVolume; } }
    public float SFXVolume { get { return _sfxVolume; } }

    public void SetMasterVolume(float v)
    {
        _masterVolume = v;
    }

    public void SetMusicVolume(float v)
    {
        _musicVolume = v;
    }

    public void SetSFXVolume(float v)
    {
        _sfxVolume = v;
    }
}
