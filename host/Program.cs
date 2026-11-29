using System.Collections.Concurrent;
using System.Text.Json;

namespace LightsOut.Host;

internal static class Program
{
    private sealed class Cmd
    {
        public string Name = "";
        public readonly ManualResetEventSlim Done = new(false);
        public string Reply = "";
    }

    private static readonly ConcurrentQueue<Cmd> Queue = new();
    private static nint _ctl;

    [STAThread]
    private static void Main()
    {
        var ready = new ManualResetEventSlim(false);
        var ui = new Thread(() => UiThread(ready)) { IsBackground = true, Name = "ui" };
        ui.Start();
        ready.Wait();

        while (true)
        {
            string? msg = NativeMessaging.Read();
            if (msg is null) break;
            NativeMessaging.Write(Handle(msg));
        }

        // stdin closed: never leave a monitor black.
        Submit("off");
        Environment.Exit(0);
    }

    private static string Handle(string msg)
    {
        string name;
        try
        {
            using var doc = JsonDocument.Parse(msg);
            if (doc.RootElement.ValueKind != JsonValueKind.Object ||
                !doc.RootElement.TryGetProperty("cmd", out var c) ||
                c.ValueKind != JsonValueKind.String)
                return Error("missing cmd");
            name = c.GetString() ?? "";
        }
        catch (JsonException) { return Error("malformed json"); }

        if (name is "on" or "off" or "toggle" or "status") return Submit(name);
        return Error("unknown cmd");
    }

    private static string Error(string e) =>
        "{\"ok\":false,\"error\":" + JsonEncodedText.Encode(e).ToString().Insert(0, "\"") + "\"}";

    private static string Submit(string name)
    {
        var cmd = new Cmd { Name = name };
        Queue.Enqueue(cmd);
        if (!Overlay.Post(_ctl)) return Error("ui unavailable");
        if (!cmd.Done.Wait(5000)) return Error("timeout");
        return cmd.Reply;
    }

    private static void UiThread(ManualResetEventSlim ready)
    {
        _ctl = Overlay.Init(OnCommand);
        ready.Set();
        Overlay.Pump();
    }

    private static void OnCommand()
    {
        while (Queue.TryDequeue(out var cmd))
        {
            try
            {
                switch (cmd.Name)
                {
                    case "on": Overlay.Apply(true); break;
                    case "off": Overlay.Apply(false); break;
                    case "toggle": Overlay.Apply(!Overlay.IsOn); break;
                }
                cmd.Reply = "{\"ok\":true,\"state\":\"" + (Overlay.IsOn ? "on" : "off") +
                            "\",\"covered\":" + Overlay.Covered + "}";
            }
            catch (Exception ex) { cmd.Reply = Error(ex.Message); }
            cmd.Done.Set();
        }
    }
}
