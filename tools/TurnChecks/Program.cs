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
BoardCases.Run();
Console.WriteLine("BOARD_CASES_OK");
ChartCases.Run();
Console.WriteLine("CHART_CASES_OK");
BattleCases.Run();
Console.WriteLine("BATTLE_CASES_OK");
EnemyCases.Run();
Console.WriteLine("ENEMY_CASES_OK");
ProgressCases.Run();
Console.WriteLine("PROGRESS_CASES_OK");
RuneCases.Run();
Console.WriteLine("RUNE_CASES_OK");
