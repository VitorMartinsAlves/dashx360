using System.Diagnostics;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text.Json;
using DashX360.Linux.Core;

namespace DashX360.Linux.Services;

internal sealed record AvatarEditorOptions(string Manifest, bool Fullscreen, bool Controller);
internal sealed record AvatarEditorResult(string Manifest, string? Portrait, string? Gamerpic);

/// <summary>Isolated WebKitGTK window for the documented, keyless 360sona Runtime.</summary>
internal static class AvatarEditorHost
{
    private const string Gtk = "libgtk-3.so.0";
    private const string WebKit = "libwebkit2gtk-4.1.so.0";
    private const string GObject = "libgobject-2.0.so.0";
    private const string GLib = "libglib-2.0.so.0";
    private const string JavaScriptCore = "libjavascriptcoregtk-4.1.so.0";
    private const int MaxResultLength = 6_000_000;

    internal static async Task<AvatarEditorResult?> OpenAsync(AvatarEditorOptions options, CancellationToken cancellation)
    {
        var executable = Environment.ProcessPath ?? throw new InvalidOperationException("DashX360 executable not found.");
        var start = new ProcessStartInfo(executable) { RedirectStandardInput = true, RedirectStandardOutput = true };
        if (Path.GetFileNameWithoutExtension(executable) == "dotnet")
            start.ArgumentList.Add(Assembly.GetExecutingAssembly().Location);
        start.ArgumentList.Add("--avatar-editor-host");
        start.ArgumentList.Add("--userdata");
        start.ArgumentList.Add(AppPaths.UserDataFolder);
        using var process = Process.Start(start) ?? throw new InvalidOperationException("Avatar Editor could not start.");
        using var registration = cancellation.Register(() =>
        {
            try { if (!process.HasExited) process.Kill(); }
            catch (InvalidOperationException) { }
        });
        await process.StandardInput.WriteLineAsync(JsonSerializer.Serialize(options));
        process.StandardInput.Close();
        string output = await process.StandardOutput.ReadToEndAsync(cancellation);
        await process.WaitForExitAsync(cancellation);
        if (process.ExitCode == 2) throw new InvalidOperationException("Install webkit2gtk-4.1 to open the Avatar Editor.");
        if (process.ExitCode != 0) throw new InvalidOperationException("Avatar Editor could not open a display.");
        if (string.IsNullOrWhiteSpace(output)) return null;
        if (output.Length > MaxResultLength) throw new InvalidDataException("The avatar result is too large.");
        return JsonSerializer.Deserialize<AvatarEditorResult>(output) ?? throw new InvalidDataException("Invalid avatar result.");
    }

    internal static int Run()
    {
        try
        {
            var options = JsonSerializer.Deserialize<AvatarEditorOptions>(Console.ReadLine() ?? "") ??
                throw new InvalidDataException("Missing Avatar Editor options.");
            if (gtk_init_check(IntPtr.Zero, IntPtr.Zero) == 0) return 1;
            var context = webkit_web_context_new_ephemeral();
            var view = webkit_web_view_new_with_context(context);
            var manager = webkit_web_view_get_user_content_manager(view);
            var window = gtk_window_new(0);
            gtk_window_set_title(window, "DashX360 — Avatar Editor");
            gtk_window_set_default_size(window, 1280, 720);
            gtk_window_set_position(window, 1);
            gtk_container_add(window, view);
            var nonce = RandomNumberGenerator.GetHexString(32);
            AvatarEditorResult? result = null;
            DestroyCallback closed = (_, _) => gtk_main_quit();
            MessageCallback message = (_, value, _) =>
            {
                var text = jsc_value_to_string(webkit_javascript_result_get_js_value(value));
                try
                {
                    var json = Marshal.PtrToStringUTF8(text);
                    if (json == null || json.Length > MaxResultLength) return;
                    using var doc = JsonDocument.Parse(json);
                    var data = doc.RootElement;
                    if (!data.TryGetProperty("nonce", out var secret) || secret.GetString() != nonce) return;
                    switch (data.GetProperty("action").GetString())
                    {
                        case "save":
                            var candidate = data.GetProperty("result").Deserialize<AvatarEditorResult>();
                            if (candidate == null || !IsManifest(candidate.Manifest)) return;
                            result = candidate;
                            gtk_main_quit();
                            break;
                        case "cancel": gtk_main_quit(); break;
                        case "credit": LinuxShell.OpenUrl("https://360sona.com/"); break;
                    }
                }
                catch (Exception ex) { AppLog.Error("Avatar bridge message", ex); }
                finally { g_free(text); }
            };
            ConnectDestroy(window, "destroy", closed, IntPtr.Zero, IntPtr.Zero, 0);
            ConnectMessage(manager, "script-message-received::avatar", message, IntPtr.Zero, IntPtr.Zero, 0);
            webkit_user_content_manager_register_script_message_handler(manager, "avatar");
            string Read(string name)
            {
                using var stream = typeof(AvatarEditorHost).Assembly.GetManifestResourceStream("DashX360.Linux.AvatarEditor." + name)
                    ?? throw new InvalidOperationException("Missing Avatar Editor resource: " + name);
                using var reader = new StreamReader(stream);
                return reader.ReadToEnd();
            }
            var html = Read("index.html")
                .Replace("/*EDITOR_CSS*/", Read("editor.css"), StringComparison.Ordinal)
                .Replace("/*EDITOR_JS*/", Read("editor.js"), StringComparison.Ordinal)
                .Replace("/*EDITOR_OPTIONS*/", JsonSerializer.Serialize(new
                {
                    nonce,
                    manifest = IsManifest(options.Manifest) ? options.Manifest : ""
                }), StringComparison.Ordinal);
            webkit_web_view_load_html(view, html, "https://dashx360.invalid/");
            gtk_widget_show_all(window);
            if (options.Fullscreen) gtk_window_fullscreen(window);
            using var controller = options.Controller ? new ControllerService(action =>
            {
                if (gtk_window_is_active(window) == 0) return;
                webkit_web_view_evaluate_javascript(view, $"window.avatarPad?.('{action}')",
                    -1, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero);
            }, () => gtk_window_is_active(window) != 0) : null;
            TimerCallback tick = _ => { controller?.Tick(); return 1; };
            uint timer = controller?.SdlReady == true ? g_timeout_add(25, tick, IntPtr.Zero) : 0;
            gtk_main();
            if (timer != 0) g_source_remove(timer);
            GC.KeepAlive(tick);
            GC.KeepAlive(message);
            GC.KeepAlive(closed);
            if (result != null) Console.WriteLine(JsonSerializer.Serialize(result));
            return 0;
        }
        catch (DllNotFoundException) { return 2; }
        catch (Exception ex)
        {
            AppLog.Error("Avatar Editor", ex);
            return 1;
        }
    }

    internal static bool IsManifest(string? manifest)
    {
        if (manifest?.Length != 1336) return false;
        Span<byte> bytes = stackalloc byte[1000];
        return Convert.TryFromBase64String(manifest, bytes, out int length) && length == bytes.Length;
    }

    internal static byte[]? DecodePng(string? data)
    {
        const string prefix = "data:image/png;base64,";
        if (data == null || data.Length > 1_400_000 || !data.StartsWith(prefix, StringComparison.Ordinal))
            return null;
        ReadOnlySpan<char> encoded = data.AsSpan(prefix.Length);
        var bytes = new byte[encoded.Length / 4 * 3];
        if (!Convert.TryFromBase64Chars(encoded, bytes, out int count) || count < 33 ||
            !bytes.AsSpan(0, 8).SequenceEqual(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }))
            return null;
        var width = System.Buffers.Binary.BinaryPrimitives.ReadUInt32BigEndian(bytes.AsSpan(16));
        var height = System.Buffers.Binary.BinaryPrimitives.ReadUInt32BigEndian(bytes.AsSpan(20));
        return width is > 0 and <= 512 && height is > 0 and <= 512 ? bytes[..count] : null;
    }

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate void DestroyCallback(IntPtr widget, IntPtr data);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate void MessageCallback(IntPtr manager, IntPtr result, IntPtr data);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate int TimerCallback(IntPtr data);

    [DllImport(Gtk)] private static extern int gtk_init_check(IntPtr argc, IntPtr argv);
    [DllImport(Gtk)] private static extern IntPtr gtk_window_new(int type);
    [DllImport(Gtk)] private static extern void gtk_window_set_title(IntPtr window, string title);
    [DllImport(Gtk)] private static extern void gtk_window_set_default_size(IntPtr window, int width, int height);
    [DllImport(Gtk)] private static extern void gtk_window_set_position(IntPtr window, int position);
    [DllImport(Gtk)] private static extern void gtk_window_fullscreen(IntPtr window);
    [DllImport(Gtk)] private static extern int gtk_window_is_active(IntPtr window);
    [DllImport(Gtk)] private static extern void gtk_container_add(IntPtr container, IntPtr widget);
    [DllImport(Gtk)] private static extern void gtk_widget_show_all(IntPtr widget);
    [DllImport(Gtk)] private static extern void gtk_main();
    [DllImport(Gtk)] private static extern void gtk_main_quit();
    [DllImport(GObject, EntryPoint = "g_signal_connect_data")]
    private static extern UIntPtr ConnectDestroy(IntPtr instance, string signal, DestroyCallback callback, IntPtr data, IntPtr destroy, int flags);
    [DllImport(GObject, EntryPoint = "g_signal_connect_data")]
    private static extern UIntPtr ConnectMessage(IntPtr instance, string signal, MessageCallback callback, IntPtr data, IntPtr destroy, int flags);
    [DllImport(GLib)] private static extern uint g_timeout_add(uint interval, TimerCallback callback, IntPtr data);
    [DllImport(GLib)] private static extern int g_source_remove(uint source);
    [DllImport(GLib)] private static extern void g_free(IntPtr allocation);
    [DllImport(WebKit)] private static extern IntPtr webkit_web_context_new_ephemeral();
    [DllImport(WebKit)] private static extern IntPtr webkit_web_view_new_with_context(IntPtr context);
    [DllImport(WebKit)] private static extern IntPtr webkit_web_view_get_user_content_manager(IntPtr view);
    [DllImport(WebKit)] private static extern int webkit_user_content_manager_register_script_message_handler(IntPtr manager, string name);
    [DllImport(WebKit)] private static extern IntPtr webkit_javascript_result_get_js_value(IntPtr result);
    [DllImport(WebKit)] private static extern void webkit_web_view_load_html(IntPtr view, [MarshalAs(UnmanagedType.LPUTF8Str)] string html, string baseUri);
    [DllImport(WebKit)] private static extern void webkit_web_view_evaluate_javascript(IntPtr view, string script,
        nint length, IntPtr world, IntPtr source, IntPtr cancellable, IntPtr callback, IntPtr data);
    [DllImport(JavaScriptCore)] private static extern IntPtr jsc_value_to_string(IntPtr value);
}
