using SecsGemLab.Core.Definitions;
using SecsGemLab.Simulator;

return await Cli.RunAsync(args).ConfigureAwait(false);

/// <summary>Command line for the lab tools. Currently one command: <c>equipment</c>.</summary>
internal static class Cli
{
    private const string Usage = """
        Usage:
          equipment --definition <file> [--address 127.0.0.1] [--port 5000] [--scenario <file>] [--allow-non-loopback]

        Starts an equipment simulator that listens for a host over HSMS/TCP.
        Press Ctrl+C to stop.
        """;

    public static async Task<int> RunAsync(string[] args)
    {
        if (args.Length == 0 || args[0] != "equipment")
        {
            await Console.Error.WriteLineAsync(Usage).ConfigureAwait(false);
            return 2;
        }

        var options = Parse(args.Skip(1).ToArray());
        if (options is null || !options.TryGetValue("--definition", out var definitionPath) || definitionPath is null)
        {
            await Console.Error.WriteLineAsync(Usage).ConfigureAwait(false);
            return 2;
        }

        var loaded = await DriverDefinitionLoader.LoadFileAsync(definitionPath, CancellationToken.None).ConfigureAwait(false);
        if (!loaded.Succeeded)
        {
            foreach (var issue in loaded.Issues)
            {
                await Console.Error.WriteLineAsync($"{issue.Path}: {issue.Code} {issue.Message}").ConfigureAwait(false);
            }

            return 1;
        }

        var definition = loaded.Definition!;
        var address = options.GetValueOrDefault("--address") ?? definition.Communication.Address;
        var port = options.TryGetValue("--port", out var portText) && int.TryParse(portText, out var parsed) ? parsed : definition.Communication.Port;

        ScenarioScript? script = null;
        if (options.TryGetValue("--scenario", out var scenarioPath) && scenarioPath is not null)
        {
            var result = ScenarioLoader.Parse(await File.ReadAllTextAsync(scenarioPath).ConfigureAwait(false), definition);
            if (!result.Succeeded)
            {
                foreach (var issue in result.Issues)
                {
                    await Console.Error.WriteLineAsync($"{issue.Path}: {issue.Code} {issue.Message}").ConfigureAwait(false);
                }

                return 1;
            }

            script = result.Script;
        }

        using var stop = new CancellationTokenSource();
        Console.CancelKeyPress += (_, e) =>
        {
            e.Cancel = true;
            stop.Cancel();
        };

        EquipmentSimulator simulator;
        try
        {
            simulator = EquipmentSimulator.ListenTcp(definition, address, port, options.ContainsKey("--allow-non-loopback"));
        }
        catch (ArgumentException ex)
        {
            await Console.Error.WriteLineAsync(ex.Message).ConfigureAwait(false);
            return 1;
        }

        await using (simulator.ConfigureAwait(false))
        {
            simulator.MessageTraced += (_, e) => Console.WriteLine($"{e.Time:HH:mm:ss.fff} {e.Direction,-8} {e.Sml}");
            await simulator.StartAsync().ConfigureAwait(false);
            Console.WriteLine($"{definition.Name} listening on {address}:{simulator.Port}");

            try
            {
                if (script is not null)
                {
                    await ScenarioRunner.RunAsync(simulator, definition, script, null, stop.Token).ConfigureAwait(false);
                    Console.WriteLine($"Scenario '{script.Name}' finished. Still listening.");
                }

                await Task.Delay(Timeout.Infinite, stop.Token).ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                // Ctrl+C.
            }
        }

        return 0;
    }

    private static Dictionary<string, string?>? Parse(string[] args)
    {
        var result = new Dictionary<string, string?>();
        var pending = new Queue<string>(args);
        while (pending.TryDequeue(out var name))
        {
            if (!name.StartsWith("--", StringComparison.Ordinal))
            {
                return null;
            }

            if (name == "--allow-non-loopback")
            {
                result[name] = null;
            }
            else if (pending.TryDequeue(out var value))
            {
                result[name] = value;
            }
            else
            {
                return null;
            }
        }

        return result;
    }
}
