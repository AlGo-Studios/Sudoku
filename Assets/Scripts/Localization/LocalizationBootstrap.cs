using UnityEngine;

public class LocalizationBootstrap : MonoBehaviour
{
    void Awake() => LocalizationManager.EnsureExists();
}
