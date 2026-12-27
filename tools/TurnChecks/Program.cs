using System;
using Subcom.Turns;

if (args.Length > 0 && args[0] == "sim")
{
    VoyageSim.Run(args);
    return;
}
if (args.Length > 1 && args[0] == "state")
{
    BattleCases.WriteState(args[1]);
    return;
}
BattleCases.Run();
Console.WriteLine("BATTLE_CASES_OK");
ProgressCases.Run();
Console.WriteLine("PROGRESS_CASES_OK");
