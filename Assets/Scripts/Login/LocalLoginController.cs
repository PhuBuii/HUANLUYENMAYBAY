using System.Collections;
using System.Reflection;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class LocalLoginController : MonoBehaviour
{
    #region Inspector - UI
    [Header("UI Inputs")]
    [SerializeField] private TMP_InputField usernameInput;
    [SerializeField] private TMP_InputField passwordInput;
    [SerializeField] private Toggle rememberToggle;
    #endregion

    #region Inspector - Credentials
    [Header("Local Credentials")]
    [SerializeField] private string fixedUsername = "admin";
    [SerializeField] private string fixedPassword = "123456";
    #endregion

    #region Inspector - Next Scene
    [Header("Next Scene")]
    [SerializeField] private string nextSceneName = "MainMenu";

    [Tooltip("Đợi để người dùng đọc thông báo trước khi chuyển scene.")]
    [SerializeField] private float delayBeforeLoadScene = 2.5f;

    [Tooltip("Prefab loading screen trong Resources/Loading Screens.")]
    [SerializeField] private string loadingScreenPrefab = SceneTransitionLoader.DefaultLoadingScreenPrefab;

    #endregion

    #region Inspector - Notification (Modern UI Pack - like QuizUIController)
    [Header("Notification Manager (Modern UI Pack)")]
    [SerializeField] private Component notificationManagerComponent;

    [SerializeField] private GameObject optionalNotificationObject;

    [Header("Notification UI References (kéo từ notification prefab/instance)")]
    [SerializeField] private TMP_Text notificationTitleTMP;
    [SerializeField] private TMP_Text notificationDescriptionTMP;
    [SerializeField] private Image notificationIconImage;
    [SerializeField] private Image notificationBackgroundImage;

    [Header("Noti Visuals")]
    [SerializeField] private Color colorCorrect = new Color(0.20f, 0.80f, 0.20f, 1f);
    [SerializeField] private Color colorWrong = new Color(0.90f, 0.20f, 0.20f, 1f);
    [SerializeField] private Sprite iconCorrect;
    [SerializeField] private Sprite iconWrong;
    #endregion

    #region PlayerPrefs Keys
    private const string PP_REMEMBER = "REMEMBER_LOGIN";
    private const string PP_USER = "REMEMBER_USER";
    private const string PP_PASS = "REMEMBER_PASS";
    #endregion

    private bool _isLoggingIn;
    private Coroutine _loginRoutine;

    private enum NotiKind { Success, Error }

    #region Unity
    private void Awake()
    {
        if (usernameInput != null)
        {
            usernameInput.contentType = TMP_InputField.ContentType.Standard;
            usernameInput.lineType = TMP_InputField.LineType.SingleLine;
            usernameInput.ForceLabelUpdate();
        }

        if (passwordInput != null)
        {
            passwordInput.contentType = TMP_InputField.ContentType.Password;
            passwordInput.lineType = TMP_InputField.LineType.SingleLine;
            passwordInput.ForceLabelUpdate();
        }
    }

    private void Start()
    {
        // Mật khẩu không bao giờ được lưu; xóa bản cũ nếu phiên bản trước đã lưu.
        PlayerPrefs.DeleteKey(PP_PASS);

        if (passwordInput != null) passwordInput.text = "";
        LoadRememberedLogin();
    }

    private void Update()
    {
        if (_isLoggingIn) return;

        if (Input.GetKeyDown(KeyCode.Return))
            OnClickLoginButton();
    }
    #endregion

    #region UI Buttons
    public void OnClickLoginButton()
    {
        if (_isLoggingIn) return;

        if (usernameInput == null || passwordInput == null)
        {
            ShowNotification(NotiKind.Error, "SAI", "Thiếu input đăng nhập");
            return;
        }

        string u = usernameInput.text.Trim();
        string p = passwordInput.text;

        if (string.IsNullOrEmpty(u) || string.IsNullOrEmpty(p))
        {
            ShowNotification(NotiKind.Error, "SAI", "Vui lòng nhập tài khoản và mật khẩu");
            return;
        }

        // chạy coroutine login để canh delay
        if (_loginRoutine != null) StopCoroutine(_loginRoutine);
        _loginRoutine = StartCoroutine(LoginFlow(u, p));
    }

    public void OnClickQuit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
    #endregion

    #region Login Flow
    private IEnumerator LoginFlow(string u, string p)
    {
        _isLoggingIn = true;

        // 1) Kiểm tra ngay, không báo "thành công" trước khi biết kết quả
        yield return null;

        // 2) Check - phân biệt hoa/thường cả username lẫn password
        bool ok = (u == fixedUsername && p == fixedPassword);

        if (ok)
        {
            SaveRememberLogin(u, p);

            // 3) Thông báo thành công và đợi để người dùng đọc
            ShowNotification(NotiKind.Success, "THÀNH CÔNG", "Đăng nhập thành công");
            yield return new WaitForSeconds(delayBeforeLoadScene);

            // 4) Login -> MainMenu qua loading screen de tranh khoang den khi scene moi khoi tao.
            SceneTransitionLoader.Load(nextSceneName, loadingScreenPrefab);
            yield break;
        }

        // Sai
        ShowNotification(NotiKind.Error, "SAI", "Sai tài khoản hoặc mật khẩu");

        if (passwordInput != null)
        {
            passwordInput.text = "";
            passwordInput.ActivateInputField();
        }

        _isLoggingIn = false;
        _loginRoutine = null;
    }
    #endregion

    #region Remember Login
    private void LoadRememberedLogin()
    {
        bool remember = PlayerPrefs.GetInt(PP_REMEMBER, 0) == 1;

        if (rememberToggle != null)
            rememberToggle.isOn = remember;

        if (!remember)
        {
            if (usernameInput != null) usernameInput.text = "";
            return;
        }

        if (usernameInput != null)
            usernameInput.text = PlayerPrefs.GetString(PP_USER, "");
    }

    private void SaveRememberLogin(string u, string p)
    {
        bool remember = rememberToggle != null && rememberToggle.isOn;

        PlayerPrefs.SetInt(PP_REMEMBER, remember ? 1 : 0);

        // Chỉ ghi nhớ tên đăng nhập, không lưu mật khẩu.
        if (remember)
            PlayerPrefs.SetString(PP_USER, u);
        else
            PlayerPrefs.DeleteKey(PP_USER);
        PlayerPrefs.DeleteKey(PP_PASS);

        PlayerPrefs.Save();
    }
    #endregion

    #region Notification (MUIP) - set Title/Description + Open like QuizUIController
    private void ShowNotification(NotiKind kind, string title, string description)
    {
        if (notificationTitleTMP != null)
            notificationTitleTMP.text = title;

        if (notificationDescriptionTMP != null)
            notificationDescriptionTMP.text = description;

        if (notificationBackgroundImage != null)
            notificationBackgroundImage.color = (kind == NotiKind.Success) ? colorCorrect : colorWrong;

        if (notificationIconImage != null)
        {
            notificationIconImage.sprite = (kind == NotiKind.Success) ? iconCorrect : iconWrong;
            notificationIconImage.enabled = (notificationIconImage.sprite != null);
        }

        if (optionalNotificationObject != null && !optionalNotificationObject.activeSelf)
            optionalNotificationObject.SetActive(true);

        OpenNotificationManager_Strong();
    }

    private void OpenNotificationManager_Strong()
    {
        // Gọi thẳng Modern UI Pack một lần (trước đây gọi reflection + SendMessage nên thông báo mở 2 lần).
        var manager = notificationManagerComponent as Michsky.MUIP.NotificationManager;
        if (manager == null && optionalNotificationObject != null)
            manager = optionalNotificationObject.GetComponent<Michsky.MUIP.NotificationManager>();

        if (manager != null) { manager.OpenNotification(); return; }

        if (notificationManagerComponent != null && !TryInvokeMethod(notificationManagerComponent, "OpenNotification"))
            Debug.LogWarning("[LocalLoginController] Không tìm thấy NotificationManager để mở thông báo.", this);
    }

    private static bool TryInvokeMethod(Component target, string methodName, params object[] args)
    {
        if (target == null) return false;

        var t = target.GetType();
        const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

        try
        {
            MethodInfo best = null;
            var methods = t.GetMethods(flags);
            int want = (args == null) ? 0 : args.Length;

            for (int i = 0; i < methods.Length; i++)
            {
                var m = methods[i];
                if (m.Name != methodName) continue;

                var ps = m.GetParameters();
                if (ps.Length != want) continue;

                bool ok = true;
                for (int k = 0; k < ps.Length; k++)
                {
                    if (args[k] == null) continue;
                    if (!ps[k].ParameterType.IsAssignableFrom(args[k].GetType()))
                    {
                        ok = false;
                        break;
                    }
                }

                if (ok) { best = m; break; }
            }

            if (best == null) return false;
            best.Invoke(target, args);
            return true;
        }
        catch { return false; }
    }
    #endregion
}
