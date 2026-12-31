using static CococreamDock.Interop.Native;

namespace CococreamDock.Interop;

/// <summary>
/// Đăng ký dock là một "appbar" ở cạnh dưới màn hình chính để Windows thu vùng làm việc lại,
/// cửa sổ phóng to sẽ dừng phía trên dock. Windows báo lại qua <see cref="CallbackMessage"/>.
/// </summary>
internal sealed class AppBar(IntPtr hwnd) : IDisposable
{
    public uint CallbackMessage { get; } = RegisterWindowMessage("CococreamDock.AppBar");
    private bool _registered;
    private int _height;

    public void Reserve(int heightPx)
    {
        _height = heightPx;
        var d = APPBARDATA.Create(hwnd);
        if (!_registered)
        {
            d.uCallbackMessage = CallbackMessage;
            if (SHAppBarMessage(ABM_NEW, ref d) == 0) return;
            _registered = true;
        }
        int w = GetSystemMetrics(SM_CXSCREEN), h = GetSystemMetrics(SM_CYSCREEN);
        d.uEdge = ABE_BOTTOM;
        d.rc = new RECT { Left = 0, Right = w, Top = h - heightPx, Bottom = h };
        SHAppBarMessage(ABM_QUERYPOS, ref d);
        d.rc.Top = d.rc.Bottom - heightPx;
        SHAppBarMessage(ABM_SETPOS, ref d);
    }

    /// <summary>Gọi khi nhận <see cref="CallbackMessage"/>. Trả về true nếu có app toàn màn hình vừa mở.</summary>
    public bool? HandleCallback(IntPtr wParam, IntPtr lParam)
    {
        switch (wParam.ToInt32())
        {
            case ABN_POSCHANGED:
                if (_registered) Reserve(_height);
                return null;
            case ABN_FULLSCREENAPP:
                return lParam != IntPtr.Zero;
            default:
                return null;
        }
    }

    /// <summary>Explorer khởi động lại thì mọi appbar bị xoá: quên trạng thái cũ để đăng ký lại.</summary>
    public void Forget() => _registered = false;

    public void Release()
    {
        if (!_registered) return;
        var d = APPBARDATA.Create(hwnd);
        SHAppBarMessage(ABM_REMOVE, ref d);
        _registered = false;
    }

    public void Dispose() => Release();
}
