using UnityEngine;
using UnityEngine.UI;

[RequireComponent (typeof(Slider))]
public class SliderUpdateVolume : MonoBehaviour
{
    private Slider slider;
    /// <summary>
    /// 0 = Master
    /// 1 = Music
    /// 2 = SFX
    /// </summary>
    [SerializeField] private int id;
    private void Start()
    {
        slider = GetComponent<Slider>();
        switch (id)
        {
            case 0:
                slider.value = SettingsManager.instance.settingsConfig.MasterVolume; break;
            case 1:
                slider.value = SettingsManager.instance.settingsConfig.MusicVolume; break;
            case 2:
                slider.value = SettingsManager.instance.settingsConfig.SFXVolume; break;
            default:
                slider.value = 0f; break;
        }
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
