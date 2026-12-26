static class Program {
    [STAThread]
    static void Main(string[] args) {
        ApplicationConfiguration.Initialize();
#if LAB
        if (Environment.GetEnvironmentVariable("GUNK_LAB_ROOT") is string lab) Recovery.Root = lab;
#endif
        if (args.Length == 2 && args[0] == "--watch" && int.TryParse(args[1], out int pid)) { Recovery.Watch(pid); return; }
#if LAB
        Environment.ExitCode = Lab.Run(args);
#else
        using var mutex = new Mutex(true, @"Local\Gunk.Taskbar.Gremlin", out bool first);
        if (!first) return;
        Recovery.Repair();
        using var pet = new Pet();
        Application.ThreadException += (_, _) => pet.Quit();
        pet.Run();
#endif
    }
}
