using System.Diagnostics;
using System.Reflection;
using System.Text.Json;
using System.Text.RegularExpressions;
using курсач_2._0.StartPopulation;

namespace курсач_2._0;

internal static class IslandExperiment
{
    internal const int IslandCount = 3;
    internal const int Interval = 25;
    internal const int GenerationLimit = 500;

    private record EpochCommand(int[][] Incoming, bool Export);
    private record Result(string Task, string Mode, int Seed, int Generations, int Population,
        int Cost, int[] Best, int Exchanges, int Sent, int Accepted, int[] Pids);

    internal static async Task<int> Command(string[] args)
    {
        try
        {
            bool json = args.Length == 4 && args[3] == "--json";
            if ((args.Length != 3 && !json) || !int.TryParse(args[2], out var seed) ||
                !Regex.IsMatch(args[1], @"\A[A-Za-z0-9]+\z") ||
                args[0] is not ("ordinary" or "islands" or "island-worker"))
                throw new ArgumentException("Формат: ordinary|islands <задача, например 16a> <seed> [--json]");
            string task = args[1];
            var data = new KZN_Data(task);
            if (data.Size < 2) throw new InvalidDataException($"Ошибка загрузки task{task}.txt.");
            if (args[0] == "island-worker")
            {
                await Work(data, seed);
                return 0;
            }

            // Сначала генерируем один и тот же общий старт для обоих вариантов.
            int count = Math.Max(2 * IslandCount, data.Size / 2);
            var initial = new RandomPopulations(new Random(seed)).GetBasePopulation(data.Size, count);
            Result result;
            if (args[0] == "ordinary")
            {
                var solver = new IslandEpoch(data, initial, WorkerSeed(seed, 0));
                var end = solver.Run([], GenerationLimit, false);
                result = new(task, args[0], seed, GenerationLimit, count, end.Cost, end.Best,
                    0, 0, 0, [end.Pid]);
            }
            else result = await RunIslands(task, seed, initial);
            if (json)
                Console.WriteLine(JsonSerializer.Serialize(result));
            else
            {
                string mode = result.Mode == "islands" ? "островной" : "обычный";
                Console.WriteLine($"Задача {task}, режим {mode}, поколений {result.Generations}.");
                Console.WriteLine($"Лучшая найденная стоимость: {result.Cost}");
                Console.WriteLine($"Размещение объектов по местам: {string.Join(" ", result.Best)}");
                if (result.Exchanges > 0)
                {
                    Console.WriteLine($"Процессы островов: {string.Join(", ", result.Pids)}");
                    Console.WriteLine($"Обменов: {result.Exchanges}. Отправлено особей: {result.Sent}. Принято: {result.Accepted}.");
                }
            }
            return 0;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine(ex.Message);
            return 1;
        }
    }

    private static int WorkerSeed(int seed, int index) => unchecked(seed * 1009 + 7919 * (index + 1));

    private static async Task Work(KZN_Data data, int seed)
    {
        string start = await Console.In.ReadLineAsync() ?? throw new EndOfStreamException();
        var solver = new IslandEpoch(data, JsonSerializer.Deserialize<List<int[]>>(start)!, seed);
        while (await Console.In.ReadLineAsync() is string line)
        {
            var command = JsonSerializer.Deserialize<EpochCommand>(line)!;
            var epoch = solver.Run(command.Incoming, Interval, command.Export);
            await Console.Out.WriteLineAsync(JsonSerializer.Serialize(epoch));
            await Console.Out.FlushAsync();
        }
    }

    private static async Task<Result> RunIslands(string task, int seed, List<int[]> initial)
    {
        var workers = new List<Process>();
        try
        {
            for (int i = 0; i < IslandCount; i++)
            {
                var start = new ProcessStartInfo(Environment.ProcessPath!)
                {
                    UseShellExecute = false, RedirectStandardInput = true, RedirectStandardOutput = true,
                    CreateNoWindow = true, WorkingDirectory = AppContext.BaseDirectory
                };
                if (string.Equals(Path.GetFileNameWithoutExtension(start.FileName), "dotnet",
                        StringComparison.OrdinalIgnoreCase))
                    start.ArgumentList.Add(Assembly.GetExecutingAssembly().Location);
                start.ArgumentList.Add("island-worker");
                start.ArgumentList.Add(task);
                start.ArgumentList.Add(WorkerSeed(seed, i).ToString());
                var worker = Process.Start(start) ?? throw new IOException("Остров не запустился.");
                workers.Add(worker);
                var group = initial.Where((_, position) => position % IslandCount == i);
                await worker.StandardInput.WriteLineAsync(JsonSerializer.Serialize(group));
            }

            int sent = 0, accepted = 0, exchanges = 0;
            var incoming = workers.Select(_ => Array.Empty<int[]>()).ToArray();
            EpochResult[] reports = [];
            for (int generation = 0; generation < GenerationLimit; generation += Interval)
            {
                bool exchange = generation + Interval < GenerationLimit;
                reports = await Task.WhenAll(workers.Select((worker, i) =>
                    Advance(worker, new EpochCommand(incoming[i], exchange))));
                accepted += reports.Sum(r => r.Accepted);
                if (exchange)
                {
                    exchanges++;
                    for (int i = 0; i < workers.Count; i++)
                    {
                        incoming[(i + 1) % workers.Count] = reports[i].Migrants;
                        sent += reports[i].Migrants.Length;
                    }
                }
            }

            foreach (var worker in workers) worker.StandardInput.Close();
            await Task.WhenAll(workers.Select(worker => worker.WaitForExitAsync()));
            if (workers.Any(worker => worker.ExitCode != 0)) throw new IOException("Ошибка процесса острова.");
            var best = reports.MinBy(r => r.Cost)!;
            return new(task, "islands", seed, GenerationLimit, initial.Count, best.Cost, best.Best,
                exchanges, sent, accepted, reports.Select(r => r.Pid).ToArray());
        }
        finally
        {
            foreach (var worker in workers)
            {
                if (!worker.HasExited) { worker.Kill(entireProcessTree: true); worker.WaitForExit(); }
                worker.Dispose();
            }
        }
    }

    private static async Task<EpochResult> Advance(Process worker, EpochCommand command)
    {
        await worker.StandardInput.WriteLineAsync(JsonSerializer.Serialize(command));
        string? reply = await worker.StandardOutput.ReadLineAsync();
        if (reply is null) throw new IOException($"Остров {worker.Id} завершился до конца эпохи.");
        return JsonSerializer.Deserialize<EpochResult>(reply)!;
    }
}
