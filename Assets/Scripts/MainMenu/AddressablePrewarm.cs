#if UNITY_ADDRESSABLES || ADDRESSABLES
using UnityEngine;
using UnityEngine.AddressableAssets;

public class AddressablePrewarm : MonoBehaviour
{
    private static bool _initialized;

    private void Awake()
    {
        if (_initialized) return;
        _initialized = true;

        // Khởi tạo Addressables catalog ngay khi ở MainMenu
        // Để khi chuyển sang Quiz/NhapTen không phải chờ init catalog
        Addressables.InitializeAsync();
    }
}
#endif
