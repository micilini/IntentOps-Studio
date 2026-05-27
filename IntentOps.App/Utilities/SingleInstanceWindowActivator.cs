using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;

namespace IntentOps.App.Utilities;

internal static class SingleInstanceWindowActivator
{
    private const int MaxActivationAttempts = 8;
    private const int ActivationRetryDelayMilliseconds = 75;
    private const int ShowWindowRestore = 9;
    private const int ShowWindowShow = 5;

    public static bool TryActivateExistingInstance(string windowTitle)
    {
        for (int attempt = 0; attempt < MaxActivationAttempts; attempt++)
        {
            if (TryActivateExistingInstanceOnce(windowTitle))
            {
                return true;
            }

            Thread.Sleep(ActivationRetryDelayMilliseconds);
        }

        return false;
    }

    private static bool TryActivateExistingInstanceOnce(string windowTitle)
    {
        int currentProcessId = Environment.ProcessId;
        using Process currentProcess = Process.GetCurrentProcess();

        foreach (Process process in Process.GetProcessesByName(currentProcess.ProcessName))
        {
            try
            {
                if (process.Id == currentProcessId)
                {
                    continue;
                }

                if (TryActivateMainWindow(process))
                {
                    return true;
                }

                if (TryActivateVisibleWindow(process.Id, windowTitle))
                {
                    return true;
                }
            }
            catch (Exception)
            {
            }
            finally
            {
                process.Dispose();
            }
        }

        return false;
    }

    private static bool TryActivateMainWindow(Process process)
    {
        process.Refresh();
        IntPtr handle = process.MainWindowHandle;

        if (handle == IntPtr.Zero)
        {
            return false;
        }

        ActivateWindow(handle);
        return true;
    }

    private static bool TryActivateVisibleWindow(int processId, string windowTitle)
    {
        IntPtr foundHandle = IntPtr.Zero;

        EnumWindows((handle, parameter) =>
        {
            if (!IsWindowVisible(handle))
            {
                return true;
            }

            _ = GetWindowThreadProcessId(handle, out uint windowProcessId);
            if (windowProcessId != (uint)processId)
            {
                return true;
            }

            string title = GetWindowTitle(handle);
            if (!string.IsNullOrWhiteSpace(windowTitle)
                && !title.Contains(windowTitle, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            foundHandle = handle;
            return false;
        }, IntPtr.Zero);

        if (foundHandle == IntPtr.Zero)
        {
            return false;
        }

        ActivateWindow(foundHandle);
        return true;
    }

    private static void ActivateWindow(IntPtr handle)
    {
        if (IsIconic(handle))
        {
            _ = ShowWindow(handle, ShowWindowRestore);
        }
        else
        {
            _ = ShowWindow(handle, ShowWindowShow);
        }

        _ = BringWindowToTop(handle);
        _ = SetForegroundWindow(handle);
    }

    private static string GetWindowTitle(IntPtr handle)
    {
        int length = GetWindowTextLength(handle);
        if (length <= 0)
        {
            return string.Empty;
        }

        StringBuilder builder = new(length + 1);
        _ = GetWindowText(handle, builder, builder.Capacity);
        return builder.ToString();
    }

    private delegate bool EnumWindowsCallback(IntPtr handle, IntPtr parameter);

    [DllImport("user32.dll")]
    private static extern bool EnumWindows(EnumWindowsCallback callback, IntPtr parameter);

    [DllImport("user32.dll")]
    private static extern bool IsWindowVisible(IntPtr handle);

    [DllImport("user32.dll")]
    private static extern bool IsIconic(IntPtr handle);

    [DllImport("user32.dll")]
    private static extern bool ShowWindow(IntPtr handle, int command);

    [DllImport("user32.dll")]
    private static extern bool BringWindowToTop(IntPtr handle);

    [DllImport("user32.dll")]
    private static extern bool SetForegroundWindow(IntPtr handle);

    [DllImport("user32.dll")]
    private static extern uint GetWindowThreadProcessId(IntPtr handle, out uint processId);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetWindowTextLength(IntPtr handle);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetWindowText(IntPtr handle, StringBuilder text, int maxCount);
}
