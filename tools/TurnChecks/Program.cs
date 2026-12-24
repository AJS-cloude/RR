using System;
using Subcom.Turns;

if (args.Length > 0 && args[0] == "sim")
{
    VoyageSim.Run(args);
    return;
}
BattleCases.Run();
Console.WriteLine("BATTLE_CASES_OK");
ProgressCases.Run();
Console.WriteLine("PROGRESS_CASES_OK");
