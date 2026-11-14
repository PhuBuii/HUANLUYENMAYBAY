using UnityEngine;

public static class GameDifficulty
{
    public enum Level { None, Easy, Medium, Hard }

    public static Level Current { get; set; } = Level.None;

    /// <summary>
    /// Chế độ Luyện tập: không tính giờ, được xoay/zoom tự do, trả lời sai thì dừng lại để xem đáp án.
    /// Đặt từ MainMenu; các nút Dễ/Vừa/Khó đặt lại về false.
    /// </summary>
    public static bool Practice { get; set; }

    // Khoảng cách thực tế (mét) từ người quan sát đến tâm máy bay
    public static float CameraDistanceMeters => Current switch
    {
        Level.Easy   => 25f,
        Level.Medium => 50f,
        Level.Hard   => 100f,
        _            => 50f
    };

    public static bool IsActive => Current != Level.None;

    /// <summary>Một góc nhìn: yaw (độ, quanh trục đứng) và pitch (độ; âm = đứng dưới nhìn lên).</summary>
    public struct View
    {
        public float Yaw;
        public float Pitch;
        public View(float yaw, float pitch) { Yaw = yaw; Pitch = pitch; }
    }

    // Góc nhìn theo cách mô tả "Đặc điểm nhận dạng" trong tài liệu: nhìn trước, nhìn ngang, nhìn chếch,
    // và nhìn ngửa (người quan sát dưới mặt đất nhìn lên bụng máy bay).
    private static readonly View[] Views =
    {
        new View(0f, 0f),     // nhìn trước
        new View(90f, 0f),    // nhìn ngang
        new View(45f, 0f),    // chếch phải
        new View(-45f, 0f),   // chếch trái
        new View(20f, -65f),  // nhìn ngửa
    };

    public static View RandomView() => Views[Random.Range(0, Views.Length)];

    // Giữ cho code cũ còn gọi được.
    public static float RandomViewYaw() => RandomView().Yaw;
}
