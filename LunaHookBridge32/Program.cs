using System;
using System.IO;
using System.Text;
using System.Text.Json;
using LunaHookCore;

namespace LunaHookBridge32
{
    class Program
    {
        static void Main()
        {
            var utf8 = new UTF8Encoding(false);
            Console.InputEncoding = utf8;
            Console.OutputEncoding = utf8;

            string hookDll = Path.Combine(AppContext.BaseDirectory, "LunaHook", "LunaHook32.dll");
            string line;
            while ((line = Console.In.ReadLine()) != null)
            {
                if (string.IsNullOrWhiteSpace(line)) continue;
                try
                {
                    using var doc = JsonDocument.Parse(line);
                    var r = doc.RootElement;
                    string cmd = r.GetProperty("cmd").GetString();
                    if (cmd == "inject")
                    {
                        uint pid = r.GetProperty("pid").GetUInt32();
                        var (ok, msg) = NativeInjector.InjectDll(pid, hookDll);
                        Console.Out.WriteLine(JsonSerializer.Serialize(new { ok, msg }));
                        Console.Out.Flush();
                    }
                    else if (cmd == "quit")
                    {
                        return;
                    }
                }
                catch (Exception ex)
                {
                    Console.Out.WriteLine(JsonSerializer.Serialize(new { ok = false, msg = ex.Message }));
                    Console.Out.Flush();
                }
            }
        }
    }
}