namespace Payroll.Api;

// IRS Publication 15-T, 2027, Worksheet 1A annual percentage schedules.
public static class UsWithholdingTables2027
{
    public static (decimal[] Thresholds, decimal[] Bases) Schedule(FilingStatus status, bool multiple) => (status, multiple) switch
    {
        (FilingStatus.MarriedJointly, false) =>
            ([0,20300,45900,124350,238550,436950,549400,813950], [0,0,2560,11974,37098,84714,120698,213290.50m]),
        (FilingStatus.MarriedJointly, true) =>
            ([0,16600,29400,68625,125725,224925,281150,413425], [0,0,1280,5987,18549,42357,60349,106645.25m]),
        (FilingStatus.Single, false) =>
            ([0,8000,20800,60025,117125,216325,272550,669375], [0,0,1280,5987,18549,42357,60349,199237.75m]),
        (FilingStatus.Single, true) =>
            ([0,8300,14700,34313,62863,112463,140575,338988], [0,0,640,2993.50m,9274.50m,21178.50m,30174.50m,99618.88m]),
        (FilingStatus.HeadOfHousehold, false) =>
            ([0,16325,34575,85975,125425,224625,280875,677675], [0,0,1825,7993,16672,40480,58480,197360]),
        (FilingStatus.HeadOfHousehold, true) =>
            ([0,12463,21588,47288,67013,116613,144738,343138], [0,0,912.50m,3996.50m,8336,20240,29240,98680]),
        _ => throw new RuleViolation("Unknown W-4 filing status.")
    };
}
