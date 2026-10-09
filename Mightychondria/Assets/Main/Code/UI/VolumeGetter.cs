using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public class VolumeGetter : SingletonBehaviour<VolumeGetter>
{
    /// <summary>
    /// 0 = Music
    /// 1 = SFX
    /// </summary>
    public int volumeID;
    private AudioSource audioSource;
    private void Start()
    {
        audioSource = GetComponent<AudioSource>();
        UpdateVolume();
    }

    public void UpdateVolume()
    {
        SettingsSO _ = SettingsManager.instance.settingsConfig;
        if (volumeID == 0) audioSource.volume = _.MusicVolume * _.MasterVolume;
        else audioSource.volume = _.SFXVolume * _.MasterVolume;
    }
}
