using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows.Interop;

namespace WpfApp4
{
    public partial class MainWindow
    {
        protected override void OnSourceInitialized(EventArgs e)
        {
            base.OnSourceInitialized(e);
            const int transitionsForceDisabled = 3;
            int disabled = 0;
            int result = NativeWindowTransitions.DwmSetWindowAttribute(new WindowInteropHelper(this).Handle,
                transitionsForceDisabled, ref disabled, sizeof(int));
            if (result < 0) Debug.WriteLine($"Не удалось включить переходы окна DWM: 0x{result:X8}");
        }

        private static class NativeWindowTransitions
        {
            [DllImport("dwmapi.dll")]
            internal static extern int DwmSetWindowAttribute(IntPtr window, int attribute,
                ref int value, int size);
        }
    }
}
