using TMPro;
using UnityEngine;

[RequireComponent(typeof(TMP_Text))]
public class AppVersionDisplay : MonoBehaviour
{
    [SerializeField] private string prefix = "Phiên bản ";

    private void Awake()
    {
        GetComponent<TMP_Text>().text = prefix + Application.version;
    }
}
