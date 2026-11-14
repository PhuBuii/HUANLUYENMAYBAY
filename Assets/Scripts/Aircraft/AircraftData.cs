using UnityEngine;

[CreateAssetMenu(menuName = "Aircraft/Aircraft Data", fileName = "AircraftData")]
public class AircraftData : ScriptableObject
{
    [Header("Tên và Prefabs")]
    public string aircraftName;

    [Header("Phân loại")]
    public string category;

    [Tooltip("Tên gọi khác được chấp nhận ở chế độ Nhập tên (vd: 'Su-30MK2', 'Flanker-C'). Để trống nếu không có.")]
    public string[] aliases;

    [Tooltip("Addressables address cua prefab/model. Dung field nay de load model theo yeu cau ma khong can giu reference prefab truc tiep trong scene.")]
    public string address;

#if UNITY_EDITOR
    public GameObject prefab;
#else
    [System.NonSerialized] public GameObject prefab;
#endif

    [Header("Spawn Transform")]
    public Vector3 spawnEuler = new Vector3(-90f, 0f, 0f);

    [Header("Mô tả")]
    [TextArea(10, 100)] // 6 dòng tối thiểu, kéo giãn tối đa ~25 dòng trong Inspector
    public string description;
}
