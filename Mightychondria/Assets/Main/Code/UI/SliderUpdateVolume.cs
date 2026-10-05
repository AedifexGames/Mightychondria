using UnityEngine;
using UnityEngine.UI;

[RequireComponent (typeof(Slider))]
public class SliderUpdateVolume : MonoBehaviour
{
    private Slider slider;
    private void Start()
    {
        slider = GetComponent<Slider>();
    }

    public void UpdateMusicVolume()
    {
        SettingsManager.instance.settingsConfig.SetMusicVolume(slider.normalizedValue);
    }

    public void UpdateSFXVolume()
    {
        SettingsManager.instance.settingsConfig.SetSFXVolume(slider.normalizedValue);
    }

    public void UpdateMasterVolume()
    {
        SettingsManager.instance.settingsConfig.SetMasterVolume(slider.normalizedValue);
    }
}
